namespace R2.Core;

public enum SearchKind { All, Folders, Images, Documents, Media, Archives }

/// <summary>Search by name, type and date under a folder. Reads only; hidden, system and dot items are left out like in the explorer.</summary>
public static class FileSearch
{
    public const int Limit = 500;

    private static readonly Dictionary<SearchKind, string[]> Extensions = new()
    {
        [SearchKind.Images] = [".png", ".jpg", ".jpeg", ".gif", ".bmp", ".webp", ".svg", ".ico", ".tif", ".tiff"],
        [SearchKind.Documents] = [".pdf", ".doc", ".docx", ".xls", ".xlsx", ".ppt", ".pptx", ".txt", ".md", ".rtf", ".odt", ".csv"],
        [SearchKind.Media] = [".mp3", ".wav", ".flac", ".ogg", ".m4a", ".mp4", ".mkv", ".avi", ".mov", ".webm"],
        [SearchKind.Archives] = [".zip", ".7z", ".rar", ".tar", ".gz"]
    };

    /// <summary>Items whose name holds every word of <paramref name="query"/> (accents and case ignored), newest first.</summary>
    /// <param name="since">Only items modified from this date on.</param>
    /// <param name="truncated">True when <see cref="Limit"/> was reached.</param>
    public static IReadOnlyList<BrowserItem> Find(string folder, string query, SearchKind kind, DateTime? since, CancellationToken cancel, out bool truncated)
    {
        var words = NameResolver.Flat(query).Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var found = new List<BrowserItem>();
        truncated = false;
        var options = new EnumerationOptions { AttributesToSkip = FileAttributes.Hidden | FileAttributes.System, IgnoreInaccessible = true };
        var pending = new Stack<string>();
        pending.Push(folder);
        while (pending.Count > 0)
        {
            cancel.ThrowIfCancellationRequested();
            IEnumerable<FileSystemInfo> entries;
            try { entries = new DirectoryInfo(pending.Pop()).EnumerateFileSystemInfos("*", options).ToList(); }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException) { continue; }
            foreach (var entry in entries)
            {
                if (entry.Name.StartsWith('.')) continue;
                var isFolder = entry is DirectoryInfo;
                // Links are not followed: a loop would never end.
                if (isFolder && !entry.Attributes.HasFlag(FileAttributes.ReparsePoint)) pending.Push(entry.FullName);
                if (!Matches(entry, isFolder, words, kind, since)) continue;
                if (found.Count == Limit)
                {
                    truncated = true;
                    return Newest(found);
                }
                found.Add(new BrowserItem(entry.FullName, entry.Name, isFolder, entry is FileInfo file ? file.Length : 0, entry.LastWriteTime));
            }
        }
        return Newest(found);
    }

    /// <summary>The kind of a file by its extension: Images, Documents, Media, Archives, or All when unknown.</summary>
    public static SearchKind KindOf(string path) =>
        Extensions.FirstOrDefault(e => e.Value.Contains(Path.GetExtension(path), StringComparer.OrdinalIgnoreCase)).Key is var k && k != default ? k : SearchKind.All;

    private static List<BrowserItem> Newest(List<BrowserItem> items) => items.OrderByDescending(i => i.Modified).ToList();

    private static bool Matches(FileSystemInfo entry, bool isFolder, string[] words, SearchKind kind, DateTime? since)
    {
        if (since is { } from && entry.LastWriteTime < from) return false;
        var kindOk = kind switch
        {
            SearchKind.All => true,
            SearchKind.Folders => isFolder,
            _ => !isFolder && Extensions[kind].Contains(entry.Extension, StringComparer.OrdinalIgnoreCase)
        };
        if (!kindOk) return false;
        var name = NameResolver.Flat(entry.Name);
        return words.All(name.Contains);
    }
}
