using System.ComponentModel;
using System.Runtime.InteropServices;
using Microsoft.VisualBasic.FileIO;

namespace R2.Core;

public sealed record Entry(string Path, bool IsFolder, long Size);

/// <summary>
/// Every file operation of R2. Nothing is ever overwritten, deletion goes to the Recycle Bin
/// after <paramref name="confirm"/> accepted it, and every change is journaled.
/// </summary>
public sealed partial class FileEngine(PathGuard guard, Journal journal, IRecycleBin bin, Func<string, bool> confirm)
{
    private static readonly HashSet<string> Skipped = new(StringComparer.OrdinalIgnoreCase)
        { "Windows", "AppData", "node_modules", ".git", "$Recycle.Bin", "System Volume Information" };

    /// <summary>Told of every copy, and move to another drive, as it starts. Called on the working thread.</summary>
    public Action<Operation>? Started { get; set; }

    /// <summary>How many files are copied at once between two paths.</summary>
    public Func<string, string, int> Workers { get; init; } = (from, to) => TransferPlan.Workers(DiskProbe.Of(from), DiskProbe.Of(to));

    /// <summary>True when moving from one path to the other has to copy the data.</summary>
    public Func<string, string, bool> Crosses { get; init; } = (from, to) => !string.Equals(Path.GetPathRoot(from), Path.GetPathRoot(to), StringComparison.OrdinalIgnoreCase);

    public IReadOnlyList<Entry> List(string folder)
    {
        var dir = new DirectoryInfo(PathGuard.Full(folder));
        if (!dir.Exists) throw new FileRefusedException("Dossier introuvable : " + folder);
        return dir.EnumerateFileSystemInfos().Select(ToEntry).OrderByDescending(e => e.IsFolder).ThenBy(e => e.Path, StringComparer.OrdinalIgnoreCase).ToList();
    }

    /// <summary>Breadth-first by name, so that shallow folders are seen before deep trees use up the budget.</summary>
    public IReadOnlyList<Entry> Search(string folder, string name, int limit = 50, int maxDepth = 6, TimeSpan? budget = null)
    {
        if (string.IsNullOrWhiteSpace(name)) throw new FileRefusedException("Nom à chercher manquant.");
        var until = DateTime.UtcNow + (budget ?? TimeSpan.FromSeconds(8));
        var found = new List<Entry>();
        var queue = new Queue<(DirectoryInfo Dir, int Depth)>();
        queue.Enqueue((new DirectoryInfo(PathGuard.Full(folder)), 0));
        var options = new EnumerationOptions { IgnoreInaccessible = true, AttributesToSkip = 0 };
        while (queue.Count > 0 && found.Count < limit && DateTime.UtcNow < until)
        {
            var (dir, depth) = queue.Dequeue();
            if (!dir.Exists) continue;
            foreach (var item in dir.EnumerateFileSystemInfos("*", options))
            {
                if (Skipped.Contains(item.Name)) continue;
                if (found.Count < limit && item.Name.Contains(name, StringComparison.OrdinalIgnoreCase)) found.Add(ToEntry(item));
                if (item is DirectoryInfo sub && sub.LinkTarget is null && depth < maxDepth) queue.Enqueue((sub, depth + 1));
            }
        }
        return Order(found, name);
    }

    /// <summary>The exact name (with or without its extension) first, then names that start with the text, then the others; the shallow ones keep their order.</summary>
    public static List<Entry> Order(IEnumerable<Entry> entries, string name)
    {
        int Rank(Entry e) => Path.GetFileName(e.Path) is var file && (file.Equals(name, StringComparison.OrdinalIgnoreCase) || Path.GetFileNameWithoutExtension(file).Equals(name, StringComparison.OrdinalIgnoreCase)) ? 0
            : file.StartsWith(name, StringComparison.OrdinalIgnoreCase) ? 1 : 2;
        return entries.OrderBy(Rank).ToList();
    }

    public string CreateFolder(string path)
    {
        var target = guard.Writable(path);
        if (Path.Exists(target)) throw new FileRefusedException("Existe déjà : " + path);
        Directory.CreateDirectory(target);
        journal.Add(ChangeKind.CreateFolder, target);
        return target;
    }

    /// <summary>Writes a new text file. An existing file is never replaced.</summary>
    public string CreateFile(string path, string content)
    {
        var target = guard.Writable(path);
        if (Path.Exists(target)) throw new FileRefusedException("Existe déjà : " + path);
        Directory.CreateDirectory(Path.GetDirectoryName(target)!);
        using (var writer = new StreamWriter(new FileStream(target, FileMode.CreateNew))) writer.Write(content);
        journal.Add(ChangeKind.CreateFile, target, target);
        return target;
    }

    /// <summary>Copies a file or folder. An existing folder as destination receives it under its own name.</summary>
    /// <param name="copied">Told how many more bytes were written.</param>
    /// <param name="cancel">Stops the copy; what was already written of it is removed.</param>
    public string Copy(string source, string destination, Action<long>? copied = null, CancellationToken cancel = default)
    {
        var from = PathGuard.Full(source);
        RequireExisting(from);
        var to = Destination(from, destination);
        Track("Copie", from, to, copied, cancel, (count, stop) => CopyTree(from, to, count, stop, null));
        journal.Add(ChangeKind.Copy, from, to);
        return to;
    }

    /// <summary>Moves or renames a file or folder. To another drive, it is copied first and then removed.</summary>
    public string Move(string source, string destination, Action<long>? copied = null, CancellationToken cancel = default)
    {
        var from = guard.Movable(source);
        RequireExisting(from);
        var to = Destination(from, destination);
        // A link inside a folder cannot be copied faithfully: Windows moves such a folder itself.
        if (Crosses(from, to) && !HasLinks(from)) MoveAcross(from, to, copied, cancel);
        else MoveItem(from, to);
        journal.Add(ChangeKind.Move, from, to);
        return to;
    }

    private static bool HasLinks(string path) =>
        Directory.Exists(path) && new DirectoryInfo(path)
            .EnumerateFileSystemInfos("*", new EnumerationOptions { RecurseSubdirectories = true, AttributesToSkip = 0 })
            .Any(i => i.LinkTarget is not null);

    // The original is removed only once all of it was written, and only what was copied.
    private void MoveAcross(string from, string to, Action<long>? copied, CancellationToken cancel)
    {
        var done = new List<(string Path, bool IsFolder)>();
        Track("Déplacement", from, to, copied, cancel, (count, stop) => CopyTree(from, to, count, stop, done));
        var left = 0;
        // Files first, then the folders from the deepest up.
        foreach (var (path, isFolder) in done.OrderBy(d => d.IsFolder).ThenByDescending(d => d.Path.Length))
        {
            try
            {
                if (isFolder) Directory.Delete(path);
                else
                {
                    File.SetAttributes(path, FileAttributes.Normal);
                    File.Delete(path);
                }
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException) { left++; }
        }
        if (left == 0) return;
        journal.Add(ChangeKind.Copy, from, to);
        throw new FileRefusedException("Copié vers " + to + ", mais l’original n’a pas pu être entièrement supprimé : " + from);
    }

    private void Track(string verb, string from, string to, Action<long>? copied, CancellationToken cancel, Action<Action<long>, CancellationToken> work)
    {
        var operation = new Operation(verb, Path.GetFileName(from), Path.GetDirectoryName(to)!, cancel);
        Started?.Invoke(operation);
        try
        {
            if (Started is not null) operation.Total = SizeOf(from);
            work(bytes =>
            {
                operation.Add(bytes);
                copied?.Invoke(bytes);
            }, operation.Token);
            operation.End("Terminé.");
        }
        catch (OperationCanceledException)
        {
            operation.End("Arrêté, rien n’a été changé.");
            throw;
        }
        catch (Exception error)
        {
            operation.End("Échec : " + error.Message);
            throw;
        }
    }

    // Copies a file or a folder. `to` does not exist beforehand: whatever fails, what was written is ours to remove.
    private void CopyTree(string from, string to, Action<long> copied, CancellationToken cancel, List<(string, bool)>? done)
    {
        if (File.Exists(from))
        {
            Directory.CreateDirectory(Path.GetDirectoryName(to)!);
            CopyOne(from, to, copied, cancel);
            done?.Add((from, false));
            return;
        }
        try { CopyFolder(new DirectoryInfo(from), to, copied, cancel, done); }
        catch
        {
            if (Directory.Exists(to)) RemovePartial(to);
            throw;
        }
    }

    /// <summary>Gives an item a new name in its folder. Unlike <see cref="Move"/>, the extension may change.</summary>
    public string Rename(string path, string name)
    {
        var from = guard.Movable(path);
        RequireExisting(from);
        name = name.Trim();
        if (name.Length == 0 || name is "." or ".." || name.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
            throw new FileRefusedException("Nom impossible : " + name);
        var to = guard.Writable(Path.Combine(Path.GetDirectoryName(from)!, name));
        if (to.Equals(from, StringComparison.Ordinal)) return from;
        if (Path.Exists(to) && !to.Equals(from, StringComparison.OrdinalIgnoreCase)) throw new FileRefusedException("Ce nom existe déjà : " + name);
        MoveItem(from, to);
        journal.Add(ChangeKind.Move, from, to);
        return to;
    }

    /// <summary>A path in <paramref name="folder"/> that nothing uses: "name", then "name (2)"…</summary>
    public static string FreeName(string folder, string name, bool isFolder)
    {
        var extension = isFolder ? "" : Path.GetExtension(name);
        var stem = name[..^extension.Length];
        var path = Path.Combine(folder, name);
        for (var n = 2; Path.Exists(path); n++) path = Path.Combine(folder, $"{stem} ({n}){extension}");
        return path;
    }

    /// <summary>Sends to the Recycle Bin. Returns false when the user refused.</summary>
    public bool Recycle(string path)
    {
        var target = guard.Movable(path);
        RequireExisting(target);
        if (!confirm(target)) return false;
        bin.Send(target);
        journal.Add(ChangeKind.Recycle, target);
        return true;
    }

    /// <summary>Reverts the latest change that can be reverted. Recycled items are restored from Windows' Recycle Bin.</summary>
    public string Undo()
    {
        var last = journal.Changes.LastOrDefault(c => !c.Undone && c.Kind != ChangeKind.Recycle)
            ?? throw new FileRefusedException("Rien à annuler.");
        string done;
        switch (last.Kind)
        {
            case ChangeKind.Move:
                var from = guard.Movable(last.Destination!);
                var back = guard.Writable(last.Source);
                RequireExisting(from);
                if (Path.Exists(back) && !from.Equals(back, StringComparison.OrdinalIgnoreCase)) throw new FileRefusedException("Annulation impossible, l’emplacement d’origine est occupé : " + back);
                MoveItem(from, back);
                done = "Remis à sa place : " + back;
                break;
            case ChangeKind.Copy:
            case ChangeKind.CreateFile:
                var copy = guard.Movable(last.Destination!);
                RequireExisting(copy);
                if (!confirm(copy)) return "Annulation refusée.";
                bin.Send(copy);
                done = "Mis à la Corbeille : " + copy;
                break;
            default:
                var folder = guard.Movable(last.Source);
                if (!Directory.Exists(folder) || Directory.EnumerateFileSystemEntries(folder).Any()) throw new FileRefusedException("Annulation impossible, le dossier n’est plus vide : " + folder);
                Directory.Delete(folder);
                done = "Dossier vide retiré : " + folder;
                break;
        }
        journal.MarkUndone(last.Id);
        return done;
    }

    // Resolves the destination and refuses anything that would overwrite, recurse or rename by mistake.
    private string Destination(string from, string destination)
    {
        var to = guard.Writable(destination);
        if (Directory.Exists(to) && !to.Equals(from, StringComparison.OrdinalIgnoreCase)) to = guard.Writable(Path.Combine(to, Path.GetFileName(from)));
        if (Path.Exists(to) && !to.Equals(from, StringComparison.OrdinalIgnoreCase)) throw new FileRefusedException("La destination existe déjà : " + to);
        if (to.Equals(from, StringComparison.Ordinal)) throw new FileRefusedException("La source et la destination sont identiques.");
        // "Into Archive" when Archive does not exist would turn the file into an extension-less file named Archive.
        if (File.Exists(from) && Path.HasExtension(from) && !Path.HasExtension(to)) throw new FileRefusedException("Le dossier de destination n’existe pas : " + to);
        if (Directory.Exists(from) && !to.Equals(from, StringComparison.OrdinalIgnoreCase) && PathGuard.IsInside(to, from)) throw new FileRefusedException("Impossible de placer un dossier dans lui-même.");
        return to;
    }

    private static void MoveItem(string from, string to)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(to)!);
        if (from.Equals(to, StringComparison.OrdinalIgnoreCase))
        {
            // Change of letter case only.
            if (Directory.Exists(from)) Directory.Move(from, to); else File.Move(from, to);
        }
        else if (Directory.Exists(from)) FileSystem.MoveDirectory(from, to, overwrite: false);
        else FileSystem.MoveFile(from, to, overwrite: false);
    }

    // Planned first, then copied several files at once. Links inside the folder are not followed: they could lead anywhere.
    private void CopyFolder(DirectoryInfo from, string to, Action<long> copied, CancellationToken cancel, List<(string, bool)>? done)
    {
        cancel.ThrowIfCancellationRequested();
        var plan = TransferPlan.Build(from, to);
        foreach (var folder in plan.Folders) Directory.CreateDirectory(folder);
        var gate = new object();
        void Count(long bytes) { lock (gate) copied(bytes); }
        try
        {
            Parallel.ForEach(plan.Files, new ParallelOptions { MaxDegreeOfParallelism = Math.Max(1, Workers(from.FullName, to)), CancellationToken = cancel }, file =>
            {
                CopyOne(file.From, file.To, Count, cancel);
                if (done is not null) lock (gate) done.Add((file.From, false));
            });
        }
        catch (AggregateException error)
        {
            // Report the real failure rather than the cancellations it caused in the other workers.
            System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(error.Flatten().InnerExceptions.OrderBy(e => e is OperationCanceledException).First()).Throw();
        }
        if (done is null) return;
        foreach (var folder in plan.Folders) done.Add((from.FullName + folder[to.Length..], true));
    }

    private static void RemovePartial(string folder)
    {
        // A read-only file that was copied would stop the removal.
        foreach (var file in new DirectoryInfo(folder).EnumerateFiles("*", new EnumerationOptions { RecurseSubdirectories = true, AttributesToSkip = FileAttributes.ReparsePoint }))
            file.Attributes = FileAttributes.Normal;
        Directory.Delete(folder, recursive: true);
    }

    private delegate int CopyProgress(long total, long done, long streamSize, long streamDone, int stream, int reason, IntPtr source, IntPtr destination, IntPtr data);

    [LibraryImport("kernel32.dll", EntryPoint = "CopyFileExW", SetLastError = true, StringMarshalling = StringMarshalling.Utf16)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool CopyFileEx(string from, string to, CopyProgress progress, IntPtr data, IntPtr cancel, int flags);

    // Windows' own copy: it keeps what a stream copy would lose (dates, "downloaded from the Internet" mark),
    // never replaces a file, and removes the unfinished one when cancelled.
    private static void CopyOne(string from, string to, Action<long>? copied, CancellationToken cancel)
    {
        cancel.ThrowIfCancellationRequested();
        var last = 0L;
        CopyProgress progress = (_, done, _, _, _, _, _, _, _) =>
        {
            copied?.Invoke(done - last);
            last = done;
            return cancel.IsCancellationRequested ? 1 : 0;
        };
        const int FailIfExists = 1, Aborted = 1235;
        var ok = CopyFileEx(Long(from), Long(to), progress, IntPtr.Zero, IntPtr.Zero, FailIfExists);
        var error = Marshal.GetLastPInvokeError();
        GC.KeepAlive(progress);
        if (ok) return;
        if (error == Aborted) throw new OperationCanceledException("Copie arrêtée.", cancel);
        throw new IOException(new Win32Exception(error).Message + " : " + to);
    }

    // Windows' short path limit does not apply to this form.
    private static string Long(string path) => path.Length < 260 ? path : @"\\?\" + path;

    /// <summary>Size of a file, or of everything in a folder (links are not followed).</summary>
    public static long SizeOf(string path) =>
        File.Exists(path) ? new FileInfo(path).Length
        : Directory.Exists(path) ? new DirectoryInfo(path).EnumerateFiles("*", new EnumerationOptions { RecurseSubdirectories = true, AttributesToSkip = FileAttributes.ReparsePoint }).Sum(f => f.Length)
        : 0;

    private static void RequireExisting(string path)
    {
        if (!Path.Exists(path)) throw new FileRefusedException("Introuvable : " + path);
    }

    private static Entry ToEntry(FileSystemInfo item) => new(item.FullName, item is DirectoryInfo, item is FileInfo f ? f.Length : 0);
}
