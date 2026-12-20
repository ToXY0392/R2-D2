using System.IO.Compression;
using R2.Core;
using Xunit;

namespace R2.Core.Tests;

public sealed class BackupTests : IDisposable
{
    private sealed class FakeBin : IRecycleBin
    {
        public void Send(string path) { }
    }

    private readonly string _tmp = Directory.CreateTempSubdirectory("r2backup-").FullName;
    private readonly string _src, _dest;
    private readonly FileEngine _engine;
    private static readonly DateTime Now = new(2026, 12, 20, 3, 30, 0);

    public BackupTests()
    {
        _src = Directory.CreateDirectory(Path.Combine(_tmp, "Projet")).FullName;
        _dest = Path.Combine(_tmp, "usb");
        File.WriteAllText(Path.Combine(_src, "a.txt"), "123");
        _engine = new FileEngine(new PathGuard([_tmp], [], _tmp), new Journal(Path.Combine(_tmp, "journal.json")), new FakeBin(), _ => true);
    }

    public void Dispose() => Directory.Delete(_tmp, recursive: true);

    [Fact]
    public void The_folder_is_zipped_to_the_destination_and_the_original_stays()
    {
        var zip = Backup.Run(_engine, _src, _dest, Now);
        Assert.Equal(Path.Combine(_dest, "Projet_2026-12-20_03-30.zip"), zip);
        using (var archive = ZipFile.OpenRead(zip)) Assert.Contains(archive.Entries, e => e.FullName.EndsWith("a.txt"));
        Assert.True(File.Exists(Path.Combine(_src, "a.txt")));
    }

    [Fact]
    public void A_second_backup_in_the_same_minute_never_replaces_the_first()
    {
        var first = Backup.Run(_engine, _src, _dest, Now);
        var before = File.ReadAllBytes(first);
        var second = Backup.Run(_engine, _src, _dest, Now);
        Assert.NotEqual(first, second);
        Assert.EndsWith("_2.zip", second);
        Assert.Equal(before, File.ReadAllBytes(first));
    }

    [Fact]
    public void A_destination_inside_the_folder_or_a_missing_folder_is_refused()
    {
        Assert.Throws<FileRefusedException>(() => Backup.Run(_engine, _src, Path.Combine(_src, "copies"), Now));
        Assert.Throws<FileRefusedException>(() => Backup.Run(_engine, _src, _src, Now));
        Assert.Throws<FileRefusedException>(() => Backup.Run(_engine, Path.Combine(_tmp, "absent"), _dest, Now));
    }

    [Fact]
    public void A_destination_outside_the_allowed_folders_is_refused_and_nothing_is_created()
    {
        var outside = Path.Combine(Directory.CreateTempSubdirectory("r2out-").FullName, "usb");
        try
        {
            Assert.ThrowsAny<Exception>(() => Backup.Run(_engine, _src, outside, Now));
            Assert.False(Directory.Exists(outside));
        }
        finally { Directory.Delete(Path.GetDirectoryName(outside)!, recursive: true); }
    }

    [Fact]
    public void Only_ready_removable_drives_are_listed()
    {
        Assert.Equal([@"E:\"], Backup.Removable([(@"C:\", DriveType.Fixed, true), (@"D:\", DriveType.Removable, false), (@"E:\", DriveType.Removable, true), (@"Z:\", DriveType.Network, true)]));
    }
}
