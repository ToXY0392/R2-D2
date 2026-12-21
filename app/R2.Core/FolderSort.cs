namespace R2.Core;

/// <summary>Where a file of a watched folder would go. Nothing is moved: this is the dry run.</summary>
/// <param name="Conflict">The destination already holds a file of that name.</param>
public sealed record SortProposal(string Source, string Destination, bool Conflict);

public static class FolderSort
{
    private static readonly string[] Unfinished = [".crdownload", ".part", ".tmp", ".download", ".partial"];

    /// <summary>Proposes a destination for each loose file of <paramref name="folder"/> (not its sub-folders).</summary>
    /// <param name="places">Destination folder by kind; a kind without place, and unknown files, stay where they are.</param>
    /// <param name="since">Only files modified from this date on; null for all.</param>
    public static IReadOnlyList<SortProposal> Propose(string folder, IReadOnlyDictionary<SearchKind, string> places, DateTime? since = null)
    {
        var result = new List<SortProposal>();
        var options = new EnumerationOptions { AttributesToSkip = FileAttributes.Hidden | FileAttributes.System | FileAttributes.Directory | FileAttributes.ReparsePoint };
        foreach (var file in new DirectoryInfo(folder).EnumerateFiles("*", options).OrderBy(f => f.Name, StringComparer.CurrentCultureIgnoreCase))
        {
            if (file.Name.StartsWith('.') || Unfinished.Contains(file.Extension, StringComparer.OrdinalIgnoreCase)) continue;
            if (since is { } from && file.LastWriteTime < from) continue;
            if (!places.TryGetValue(FileSearch.KindOf(file.Name), out var place)) continue;
            var destination = Path.Combine(place, file.Name);
            result.Add(new SortProposal(file.FullName, destination, Path.Exists(destination)));
        }
        return result;
    }

    /// <summary>The usual places: Images, Documents, Music and Videos folders of the user.</summary>
    public static IReadOnlyDictionary<SearchKind, string> DefaultPlaces { get; } = new Dictionary<SearchKind, string>
    {
        [SearchKind.Images] = UserFolders.Places["Images"],
        [SearchKind.Documents] = UserFolders.Places["Documents"],
        [SearchKind.Media] = UserFolders.Places["Vidéos"]
    };
}
