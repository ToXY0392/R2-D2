using System.IO.Compression;

namespace R2.Core;

public sealed partial class FileEngine
{
    /// <summary>Largest archive content that is extracted: a small file can hold far more.</summary>
    public const long MaxExtractBytes = 4L * 1024 * 1024 * 1024;

    /// <summary>Puts files and folders in a new ZIP. An existing file is never replaced; undo sends the ZIP to the Recycle Bin.</summary>
    public string Compress(IReadOnlyList<string> sources, string zipPath, CancellationToken cancel = default)
    {
        if (sources.Count == 0) throw new FileRefusedException("Rien à compresser.");
        var target = guard.Writable(zipPath);
        if (Path.Exists(target)) throw new FileRefusedException("Existe déjà : " + zipPath);
        var items = sources.Select(s => guard.Movable(s)).ToList();
        foreach (var item in items) RequireExisting(item);
        try
        {
            using (var zip = ZipFile.Open(target, ZipArchiveMode.Create))
                foreach (var item in items) AddToZip(zip, item, Path.GetFileName(item), target, cancel);
        }
        catch
        {
            // A cancelled or failed archive is not left half written.
            File.Delete(target);
            throw;
        }
        journal.Add(ChangeKind.CreateFile, target, target);
        return target;
    }

    private static void AddToZip(ZipArchive zip, string path, string name, string zipFile, CancellationToken cancel)
    {
        cancel.ThrowIfCancellationRequested();
        if (path.Equals(zipFile, StringComparison.OrdinalIgnoreCase)) return;
        if (File.Exists(path))
        {
            zip.CreateEntryFromFile(path, name, CompressionLevel.Optimal);
            return;
        }
        zip.CreateEntry(name + "/");
        foreach (var child in Directory.EnumerateFileSystemEntries(path))
            if (!File.GetAttributes(child).HasFlag(FileAttributes.ReparsePoint)) AddToZip(zip, child, name + "/" + Path.GetFileName(child), zipFile, cancel);
    }

    /// <summary>Extracts a ZIP into a new folder next to it, named like the ZIP. Nothing is overwritten; undo sends the folder to the Recycle Bin.</summary>
    public string Extract(string zipPath, CancellationToken cancel = default)
    {
        var source = guard.Movable(zipPath);
        RequireExisting(source);
        var folder = guard.Writable(FreeName(Path.GetDirectoryName(source)!, Path.GetFileNameWithoutExtension(source), isFolder: true));
        try
        {
            using var zip = ZipFile.OpenRead(source);
            if (zip.Entries.Sum(e => e.Length) > MaxExtractBytes) throw new FileRefusedException("Archive trop volumineuse : limite de 4 Go.");
            Directory.CreateDirectory(folder);
            foreach (var entry in zip.Entries)
            {
                cancel.ThrowIfCancellationRequested();
                var path = Path.GetFullPath(Path.Combine(folder, entry.FullName));
                // An entry named "..\..\x" would write outside the folder.
                if (!PathGuard.IsInside(path, folder)) throw new FileRefusedException("Archive refusée : un élément sort du dossier (" + entry.FullName + ").");
                if (entry.FullName.EndsWith('/') || entry.FullName.EndsWith('\\')) Directory.CreateDirectory(path);
                else
                {
                    Directory.CreateDirectory(Path.GetDirectoryName(path)!);
                    entry.ExtractToFile(path);
                }
            }
        }
        catch (Exception error) when (error is InvalidDataException or FileRefusedException or OperationCanceledException or IOException)
        {
            // A refused, cancelled or damaged archive leaves nothing behind.
            if (Directory.Exists(folder)) Directory.Delete(folder, recursive: true);
            throw error is InvalidDataException ? new FileRefusedException("Archive illisible ou abîmée.") : error;
        }
        journal.Add(ChangeKind.Copy, source, folder);
        return folder;
    }
}
