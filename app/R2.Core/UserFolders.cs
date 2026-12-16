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

    public static IReadOnlyList<string> SearchRoots { get; } = Places.Values.Where(p => p != Home).Append(Home).Append(@"C:\Dev").ToList();
}
