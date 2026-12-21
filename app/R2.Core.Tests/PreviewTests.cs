using R2.Core;
using Xunit;

namespace R2.Core.Tests;

public sealed class PreviewTests : IDisposable
{
    private readonly string _zone = Directory.CreateTempSubdirectory("r2preview-").FullName;

    public void Dispose() => Directory.Delete(_zone, recursive: true);

    private string Make(string name, byte[] content)
    {
        var path = Path.Combine(_zone, name);
        File.WriteAllBytes(path, content);
        return path;
    }

    [Fact]
    public void A_text_file_is_shown_and_a_long_one_is_cut()
    {
        Assert.Equal("bonjour", Preview.Text(Make("a.txt", "bonjour"u8.ToArray())));
        var cut = Preview.Text(Make("b.txt", new string('x', Preview.Limit + 10).Select(c => (byte)c).ToArray()))!;
        Assert.EndsWith("…(tronqué)", cut);
    }

    [Fact]
    public void Accents_survive_and_an_empty_file_gives_an_empty_text()
    {
        Assert.Equal("été à Noël", Preview.Text(Make("c.txt", System.Text.Encoding.UTF8.GetBytes("été à Noël"))));
        Assert.Equal("", Preview.Text(Make("d.txt", [])));
    }

    [Fact]
    public void A_binary_or_missing_file_has_no_text()
    {
        Assert.Null(Preview.Text(Make("c.bin", [1, 0, 2, 0])));
        Assert.Null(Preview.Text(Path.Combine(_zone, "absent.txt")));
    }

    [Fact]
    public void A_zip_shows_what_it_holds_without_extracting()
    {
        var path = Path.Combine(_zone, "d.zip");
        using (var zip = System.IO.Compression.ZipFile.Open(path, System.IO.Compression.ZipArchiveMode.Create))
            using (var writer = new StreamWriter(zip.CreateEntry("dossier/note.txt").Open())) writer.Write("abc");
        Assert.Contains("dossier/note.txt  (3 o)", Preview.Text(path));
        Assert.Null(Preview.Text(Make("e.zip", "pas un zip"u8.ToArray())));
    }

    [Fact]
    public void Images_are_told_by_extension()
    {
        Assert.True(Preview.IsImage("x.PNG"));
        Assert.False(Preview.IsImage("x.txt"));
    }
}
