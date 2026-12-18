namespace R2.Core;

/// <summary>Text shown in the explorer's preview. Reads only; nothing in a document is run.</summary>
public static class Preview
{
    public const int Limit = 8000;

    public static readonly string[] ImageExtensions = [".png", ".jpg", ".jpeg", ".gif", ".bmp", ".ico", ".tif", ".tiff"];

    public static bool IsImage(string path) => ImageExtensions.Contains(Path.GetExtension(path), StringComparer.OrdinalIgnoreCase);

    /// <summary>The start of a text file, PDF, DOCX or XLSX; null when the file is binary or cannot be read.</summary>
    public static string? Text(string path)
    {
        try
        {
            if (Path.GetExtension(path).ToLowerInvariant() is ".pdf" or ".docx" or ".xlsx") return DocumentReader.Read(path, Limit);
            if (Path.GetExtension(path).Equals(".zip", StringComparison.OrdinalIgnoreCase)) return ZipContent(path);
            using var reader = new StreamReader(path);
            var buffer = new char[Limit];
            var read = reader.ReadBlock(buffer, 0, Limit);
            // A zero character means a binary file.
            if (Array.IndexOf(buffer, '\0', 0, read) >= 0) return null;
            return new string(buffer, 0, read) + (reader.Peek() >= 0 ? "\n…(tronqué)" : "");
        }
        catch (Exception error) when (error is FileRefusedException or IOException or UnauthorizedAccessException or InvalidDataException)
        {
            return null;
        }
    }

    // The names and sizes inside a ZIP, without extracting anything.
    private static string ZipContent(string path)
    {
        using var zip = System.IO.Compression.ZipFile.OpenRead(path);
        var lines = zip.Entries.Take(200).Select(e => e.FullName.EndsWith('/') ? e.FullName : e.FullName + "  (" + new BrowserItem(e.FullName, e.Name, false, e.Length, default).SizeText + ")");
        return string.Join("\n", lines) + (zip.Entries.Count > 200 ? "\n…(" + (zip.Entries.Count - 200) + " autres)" : "");
    }
}
