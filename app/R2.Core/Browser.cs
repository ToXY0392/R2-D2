namespace R2.Core;

public sealed record BrowserItem(string Path, string Name, bool IsFolder, long Size, DateTime Modified)
{
    public string Type => IsFolder ? "Dossier" : System.IO.Path.GetExtension(Name) is { Length: > 1 } e ? "Fichier " + e[1..].ToUpperInvariant() : "Fichier";

    public string SizeText => IsFolder ? "" : Size switch
    {
        < 1024 => Size + " o",
        < 1024 * 1024 => $"{Size / 1024.0:0.#} Ko",
        < 1024L * 1024 * 1024 => $"{Size / (1024.0 * 1024):0.#} Mo",
        _ => $"{Size / (1024.0 * 1024 * 1024):0.#} Go"
    };
}

public enum SortBy { Name, Modified, Size, Type }

/// <summary>Where the file explorer is: the current folder, its history and its content. Reads only.</summary>
public sealed class Browser
{
    private readonly Stack<string> _back = new(), _forward = new();

    public Browser(string start) => Current = Folder(start);

    public string Current { get; private set; }
    public bool CanGoBack => _back.Count > 0;
    public bool CanGoForward => _forward.Count > 0;
    public bool CanGoUp => Path.GetDirectoryName(Current) is not null;

    /// <summary>Ready drives and USB sticks. Network drives stay out until studied.</summary>
    /// <remarks>Slow while a stick is being mounted: never call it on the interface thread.</remarks>
    public static IReadOnlyList<(string Path, string Name)> Drives()
    {
        var drives = new List<(string, string)>();
        foreach (var d in DriveInfo.GetDrives())
        {
            try
            {
                if (d.DriveType == DriveType.Network || !d.IsReady) continue;
                var label = d.VolumeLabel.Length > 0 ? d.VolumeLabel : d.DriveType == DriveType.Removable ? "Clé USB" : "Disque";
                drives.Add((d.Name, label + " (" + d.Name.TrimEnd('\\') + ")"));
            }
            // Pulled out while being read.
            catch (Exception error) when (error is IOException or UnauthorizedAccessException) { }
        }
        return drives;
    }

    /// <summary>The full path of an existing local folder, or a refusal in French.</summary>
    public static string Folder(string path)
    {
        var text = path.Trim().Trim('"');
        // "C:" alone would mean the current folder of that drive.
        if (text.Length == 2 && text[1] == ':') text += @"\";
        var full = PathGuard.Full(text);
        var root = Path.GetPathRoot(full)!;
        // "C:\" loses its separator in Full.
        if (full.Length == 2 && full[1] == ':') full = root = full + @"\";
        if (new DriveInfo(root).DriveType == DriveType.Network) throw new FileRefusedException("Chemin réseau ou spécial refusé.");
        if (!Directory.Exists(full)) throw new FileRefusedException("Dossier introuvable : " + full);
        return full;
    }

    public void Go(string path)
    {
        var target = Folder(path);
        if (target.Equals(Current, StringComparison.OrdinalIgnoreCase)) return;
        _back.Push(Current);
        _forward.Clear();
        Current = target;
    }

    public void Back() => Step(_back, _forward);

    public void Forward() => Step(_forward, _back);

    public void Up()
    {
        if (Path.GetDirectoryName(Current) is { } parent) Go(parent);
    }

    // A folder that disappeared since it was visited is dropped from the history.
    private void Step(Stack<string> from, Stack<string> to)
    {
        while (from.Count > 0)
        {
            var target = from.Pop();
            if (!Directory.Exists(target)) continue;
            to.Push(Current);
            Current = target;
            return;
        }
    }

    /// <summary>Content of a folder, without hidden, system and dot items unless asked. Folders always come first.</summary>
    public static IReadOnlyList<BrowserItem> Read(string folder, SortBy by = SortBy.Name, bool descending = false, bool showHidden = false)
    {
        var items = new List<BrowserItem>();
        try
        {
            var options = new EnumerationOptions { AttributesToSkip = showHidden ? 0 : FileAttributes.Hidden | FileAttributes.System, IgnoreInaccessible = false };
            foreach (var item in new DirectoryInfo(folder).EnumerateFileSystemInfos("*", options))
                if (showHidden || !item.Name.StartsWith('.')) items.Add(new BrowserItem(item.FullName, item.Name, item is DirectoryInfo, item is FileInfo file ? file.Length : 0, item.LastWriteTime));
        }
        catch (UnauthorizedAccessException) { throw new FileRefusedException("Accès refusé par Windows : " + folder); }
        catch (IOException) { throw new FileRefusedException("Dossier illisible : " + folder); }
        return Sort(items, by, descending);
    }

    public static IReadOnlyList<BrowserItem> Sort(IEnumerable<BrowserItem> items, SortBy by, bool descending = false)
    {
        Comparison<BrowserItem> key = by switch
        {
            SortBy.Modified => (a, b) => a.Modified.CompareTo(b.Modified),
            SortBy.Size => (a, b) => a.Size.CompareTo(b.Size),
            SortBy.Type => (a, b) => string.Compare(a.Type, b.Type, StringComparison.CurrentCultureIgnoreCase),
            _ => (_, _) => 0
        };
        var sorted = items.ToList();
        sorted.Sort((a, b) =>
        {
            if (a.IsFolder != b.IsFolder) return a.IsFolder ? -1 : 1;
            var order = key(a, b);
            if (order == 0) order = string.Compare(a.Name, b.Name, StringComparison.CurrentCultureIgnoreCase);
            return descending ? -order : order;
        });
        return sorted;
    }
}
