using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

namespace R2.Core;

/// <summary>One file to copy.</summary>
public sealed record TransferFile(string From, string To, long Size);

/// <summary>
/// Everything a folder copy will do, worked out before the first byte moves:
/// the folders to create and the files, big ones first, small ones alternating between folders.
/// Nothing exists at the destination beforehand, so no name can clash inside the tree.
/// </summary>
public sealed class TransferPlan
{
    public const long BigFile = 8L * 1024 * 1024;

    public IReadOnlyList<string> Folders { get; init; } = [];
    public IReadOnlyList<TransferFile> Files { get; init; } = [];

    /// <summary>Lists a folder (links are not followed) and orders its files.</summary>
    public static TransferPlan Build(DirectoryInfo from, string to)
    {
        var folders = new List<string> { to };
        var files = new List<TransferFile>();
        Walk(from, to, folders, files);
        return new TransferPlan { Folders = folders, Files = Order(files) };
    }

    private static void Walk(DirectoryInfo from, string to, List<string> folders, List<TransferFile> files)
    {
        foreach (var item in from.EnumerateFileSystemInfos("*", new EnumerationOptions { AttributesToSkip = 0, IgnoreInaccessible = false }))
        {
            if (item.LinkTarget is not null) continue;
            var target = Path.Combine(to, item.Name);
            if (item is DirectoryInfo sub)
            {
                folders.Add(target);
                Walk(sub, target, folders, files);
            }
            else files.Add(new TransferFile(item.FullName, target, ((FileInfo)item).Length));
        }
    }

    /// <summary>Files over 8 MB first, biggest first; then the small ones, one per folder in turn.</summary>
    public static List<TransferFile> Order(IEnumerable<TransferFile> files)
    {
        var all = files.ToList();
        var ordered = all.Where(f => f.Size > BigFile).OrderByDescending(f => f.Size).ToList();
        var queues = all.Where(f => f.Size <= BigFile)
            .GroupBy(f => Path.GetDirectoryName(f.From), StringComparer.OrdinalIgnoreCase)
            .Select(g => new Queue<TransferFile>(g.OrderBy(f => f.From, StringComparer.OrdinalIgnoreCase)))
            .ToList();
        while (queues.Count > 0)
        {
            foreach (var queue in queues) ordered.Add(queue.Dequeue());
            queues.RemoveAll(q => q.Count == 0);
        }
        return ordered;
    }

    /// <summary>How many copies at once: the lower of what the source and the destination can take.</summary>
    public static int Workers(DiskKind source, DiskKind destination) => (int)Math.Min((int)source, (int)destination);

    /// <summary>One copy at once on a hard disk or a stick, two on a network, up to sixteen on NVMe.</summary>
    public enum DiskKind { Slow = 1, Network = 2, Sata = 6, Nvme = 16 }
}

/// <summary>Asks Windows what kind of disk holds a path. Any doubt means <see cref="TransferPlan.DiskKind.Slow"/>.</summary>
public static partial class DiskProbe
{
    private const int BusUsb = 7, BusNvme = 17;

    public static TransferPlan.DiskKind Of(string path)
    {
        try
        {
            var root = Path.GetPathRoot(path);
            if (string.IsNullOrEmpty(root)) return TransferPlan.DiskKind.Slow;
            if (root.StartsWith(@"\\", StringComparison.Ordinal) || new DriveInfo(root).DriveType == DriveType.Network) return TransferPlan.DiskKind.Network;
            using var disk = CreateFile(@"\\.\" + root.TrimEnd('\\'), 0, 3, IntPtr.Zero, 3, 0, IntPtr.Zero);
            if (disk.IsInvalid) return TransferPlan.DiskKind.Slow;
            var bus = Query(disk, 0, 28) ?? -1;
            if (bus == BusUsb) return TransferPlan.DiskKind.Slow;
            // DeviceSeekPenaltyDescriptor: Version, Size, then the flag.
            if ((Query(disk, 7, 8) & 0xFF) is not 0) return TransferPlan.DiskKind.Slow;
            return bus == BusNvme ? TransferPlan.DiskKind.Nvme : TransferPlan.DiskKind.Sata;
        }
        catch (Exception error) when (error is IOException or ArgumentException or UnauthorizedAccessException) { return TransferPlan.DiskKind.Slow; }
    }

    // STORAGE_PROPERTY_QUERY: property id, query type 0 (standard), then one byte of mask.
    private static int? Query(SafeFileHandle disk, int property, int offset)
    {
        var query = new byte[12];
        BitConverter.GetBytes(property).CopyTo(query, 0);
        var buffer = new byte[1024];
        const int IoctlStorageQueryProperty = 0x2D1400;
        if (!DeviceIoControl(disk, IoctlStorageQueryProperty, query, query.Length, buffer, buffer.Length, out var returned, IntPtr.Zero) || returned < offset + 4) return null;
        return BitConverter.ToInt32(buffer, offset);
    }

    [LibraryImport("kernel32.dll", EntryPoint = "CreateFileW", SetLastError = true, StringMarshalling = StringMarshalling.Utf16)]
    private static partial SafeFileHandle CreateFile(string name, int access, int share, IntPtr security, int disposition, int flags, IntPtr template);

    [LibraryImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool DeviceIoControl(SafeFileHandle device, int code, byte[] input, int inputSize, byte[] output, int outputSize, out int returned, IntPtr overlapped);
}
