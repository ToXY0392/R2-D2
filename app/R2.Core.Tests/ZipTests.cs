using System.IO.Compression;
using R2.Core;
using Xunit;

namespace R2.Core.Tests;

public sealed class ZipTests : IDisposable
{
    private sealed class FakeBin : IRecycleBin
    {
        public void Send(string path)
        {
            if (Directory.Exists(path)) Directory.Delete(path, recursive: true); else File.Delete(path);
        }
    }

    private readonly string _tmp = Directory.CreateTempSubdirectory("r2zip-").FullName;
    private readonly string _zone;
    private readonly FileEngine _engine;

    public ZipTests()
    {
        _zone = Directory.CreateDirectory(Path.Combine(_tmp, "zone")).FullName;
        var guard = new PathGuard([_zone], [Path.Combine(_zone, "Documents")], _zone);
        _engine = new FileEngine(guard, new Journal(Path.Combine(_tmp, "journal.json")), new FakeBin(), _ => true);
    }

    public void Dispose() => Directory.Delete(_tmp, recursive: true);

    [Fact]
    public void Compress_then_extract_gives_back_the_files()
    {
        var folder = Directory.CreateDirectory(Path.Combine(_zone, "Projet")).FullName;
        File.WriteAllText(Path.Combine(folder, "a.txt"), "un");
        File.WriteAllText(Path.Combine(_zone, "b.txt"), "deux");
        var zip = _engine.Compress([folder, Path.Combine(_zone, "b.txt")], Path.Combine(_zone, "lot.zip"));
        Directory.Delete(folder, recursive: true);
        var extracted = _engine.Extract(zip);
        Assert.Equal(Path.Combine(_zone, "lot"), extracted);
        Assert.Equal("un", File.ReadAllText(Path.Combine(extracted, "Projet", "a.txt")));
        Assert.Equal("deux", File.ReadAllText(Path.Combine(extracted, "b.txt")));
    }

    [Fact]
    public void An_existing_zip_is_never_replaced()
    {
        File.WriteAllText(Path.Combine(_zone, "x.txt"), "1");
        File.WriteAllText(Path.Combine(_zone, "x.zip"), "autre");
        Assert.Throws<FileRefusedException>(() => _engine.Compress([Path.Combine(_zone, "x.txt")], Path.Combine(_zone, "x.zip")));
        Assert.Equal("autre", File.ReadAllText(Path.Combine(_zone, "x.zip")));
    }

    [Fact]
    public void An_entry_that_leaves_the_folder_refuses_the_whole_archive()
    {
        var zipPath = Path.Combine(_zone, "piege.zip");
        using (var zip = ZipFile.Open(zipPath, ZipArchiveMode.Create))
        {
            using (var writer = new StreamWriter(zip.CreateEntry("ok.txt").Open())) writer.Write("ok");
            using (var evil = new StreamWriter(zip.CreateEntry("../../dehors.txt").Open())) evil.Write("non");
        }
        Assert.Throws<FileRefusedException>(() => _engine.Extract(zipPath));
        Assert.False(Directory.Exists(Path.Combine(_zone, "piege")));
        Assert.False(File.Exists(Path.Combine(_tmp, "dehors.txt")));
    }

    [Fact]
    public void A_taken_folder_name_gets_a_number_and_a_damaged_zip_leaves_nothing()
    {
        File.WriteAllText(Path.Combine(_zone, "x.txt"), "1");
        var zip = _engine.Compress([Path.Combine(_zone, "x.txt")], Path.Combine(_zone, "x.zip"));
        Directory.CreateDirectory(Path.Combine(_zone, "x"));
        Assert.Equal(Path.Combine(_zone, "x (2)"), _engine.Extract(zip));
        var broken = Path.Combine(_zone, "casse.zip");
        File.WriteAllText(broken, "pas un zip");
        Assert.Throws<FileRefusedException>(() => _engine.Extract(broken));
        Assert.False(Directory.Exists(Path.Combine(_zone, "casse")));
    }
}
