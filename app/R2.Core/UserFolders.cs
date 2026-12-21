namespace R2.Core;

/// <summary>The folders of the current user, as told to the model and searched for names.</summary>
public static class UserFolders
{
    private static readonly string Home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);

    public static IReadOnlyDictionary<string, string> Places { get; } = new Dictionary<string, string>
    {
        ["Profil"] = Home,
        ["Bureau"] = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),
        ["Documents"] = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
        ["Téléchargements"] = Path.Combine(Home, "Downloads"),
        ["Images"] = Environment.GetFolderPath(Environment.SpecialFolder.MyPictures),
        ["Musique"] = Environment.GetFolderPath(Environment.SpecialFolder.MyMusic),
        ["Vidéos"] = Environment.GetFolderPath(Environment.SpecialFolder.MyVideos)
    };

    private static readonly string[] SystemFolders =
        ["Windows", "Program Files", "Program Files (x86)", "ProgramData", "Users", "PerfLogs", "Recovery", "$Recycle.Bin", "System Volume Information", "Documents and Settings"];

    /// <summary>The folders at the root of a drive that are the user's own (such as a Dev or Projects folder): not Windows, Program Files, ProgramData, other profiles, nor anything hidden or system.</summary>
    public static IReadOnlyList<string> OpenFolders(string driveRoot)
    {
        try
        {
            return new DirectoryInfo(driveRoot).EnumerateDirectories()
                .Where(d => !SystemFolders.Contains(d.Name, StringComparer.OrdinalIgnoreCase) && !d.Attributes.HasFlag(FileAttributes.Hidden) && !d.Attributes.HasFlag(FileAttributes.System) && d.LinkTarget is null)
                .Select(d => d.FullName).ToList();
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException) { return []; }
    }

    public static IReadOnlyList<string> SearchRoots { get; } = Places.Values.Where(p => p != Home).Append(Home).Concat(OpenFolders(Path.GetPathRoot(Environment.SystemDirectory)!)).ToList();
}
