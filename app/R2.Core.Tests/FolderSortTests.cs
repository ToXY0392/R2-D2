using R2.Core;
using Xunit;

namespace R2.Core.Tests;

public sealed class FolderSortTests : IDisposable
{
    private readonly string _zone = Directory.CreateTempSubdirectory("r2sort-").FullName;
    private readonly Dictionary<SearchKind, string> _places;

    public FolderSortTests()
    {
        _places = new()
        {
            [SearchKind.Images] = Directory.CreateDirectory(Path.Combine(_zone, "Images")).FullName,
            [SearchKind.Documents] = Directory.CreateDirectory(Path.Combine(_zone, "Docs")).FullName
        };
        Directory.CreateDirectory(Path.Combine(_zone, "in"));
    }

    public void Dispose() => Directory.Delete(_zone, recursive: true);

    private string Make(string name)
    {
        var path = Path.Combine(_zone, "in", name);
        File.WriteAllText(path, "x");
        return path;
    }

    private IReadOnlyList<SortProposal> Propose(DateTime? since = null) => FolderSort.Propose(Path.Combine(_zone, "in"), _places, since);

    [Fact]
    public void Each_known_file_gets_the_place_of_its_kind_and_nothing_moves()
    {
        var photo = Make("a.JPG");
        var facture = Make("facture.pdf");
        Make("setup.exe");
        var found = Propose();
        Assert.Equal([photo, facture], found.Select(p => p.Source));
        Assert.Equal([Path.Combine(_places[SearchKind.Images], "a.JPG"), Path.Combine(_places[SearchKind.Documents], "facture.pdf")], found.Select(p => p.Destination));
        Assert.True(File.Exists(photo) && File.Exists(facture));
        Assert.Empty(Directory.GetFiles(_places[SearchKind.Images]));
    }

    [Fact]
    public void Unfinished_downloads_hidden_files_and_folders_are_left_alone()
    {
        Make("film.crdownload");
        Make(".secret.txt");
        File.SetAttributes(Make("cache.txt"), FileAttributes.Hidden);
        Directory.CreateDirectory(Path.Combine(_zone, "in", "dossier.pdf"));
        Assert.Empty(Propose());
    }

    [Fact]
    public void A_taken_name_is_flagged_and_old_files_are_skipped_by_date()
    {
        File.WriteAllText(Path.Combine(_places[SearchKind.Documents], "note.txt"), "déjà là");
        Make("note.txt");
        var old = Make("vieux.pdf");
        File.SetLastWriteTime(old, DateTime.Now.AddDays(-30));
        Assert.Equal([true, false], Propose().Select(p => p.Conflict));
        var recent = Propose(DateTime.Now.AddDays(-1));
        var only = Assert.Single(recent);
        Assert.True(only.Conflict);
        Assert.EndsWith("note.txt", only.Source);
    }

    [Fact]
    public void The_watch_is_off_by_default()
    {
        Assert.False(new Settings().WatchDownloads);
        Assert.False(Settings.Load(Path.Combine(_zone, "absent.json")) is { WatchDownloads: true });
    }
}
