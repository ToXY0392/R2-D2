using R2.Core;
using Xunit;

namespace R2.Core.Tests;

public sealed class BrowserTests : IDisposable
{
    private readonly string _zone = Directory.CreateTempSubdirectory("r2browse-").FullName;
    private readonly string _sub;

    public BrowserTests()
    {
        _sub = Directory.CreateDirectory(Path.Combine(_zone, "zeta")).FullName;
        File.WriteAllText(Path.Combine(_zone, "beta.txt"), "12345");
        File.WriteAllText(Path.Combine(_zone, "alpha.md"), "1");
        Directory.CreateDirectory(Path.Combine(_zone, ".config"));
        File.WriteAllText(Path.Combine(_zone, "cache.txt"), "h");
        File.SetAttributes(Path.Combine(_zone, "cache.txt"), FileAttributes.Hidden);
    }

    public void Dispose() => Directory.Delete(_zone, recursive: true);

    private string[] Names(SortBy by, bool descending = false) => Browser.Read(_zone, by, descending).Select(i => i.Name).ToArray();

    [Fact]
    public void Folders_come_first_and_hidden_items_are_left_out()
    {
        Assert.Equal(["zeta", "alpha.md", "beta.txt"], Names(SortBy.Name));
        Assert.Equal(["zeta", "beta.txt", "alpha.md"], Names(SortBy.Size, descending: true));
        Assert.Equal(["zeta", "alpha.md", "beta.txt"], Names(SortBy.Type));
    }

    [Fact]
    public void Sorting_by_date_and_by_name_can_be_reversed_and_keeps_folders_first()
    {
        File.SetLastWriteTime(Path.Combine(_zone, "beta.txt"), new DateTime(2020, 1, 1));
        File.SetLastWriteTime(Path.Combine(_zone, "alpha.md"), new DateTime(2024, 1, 1));
        Assert.Equal(["zeta", "beta.txt", "alpha.md"], Names(SortBy.Modified));
        Assert.Equal(["zeta", "alpha.md", "beta.txt"], Names(SortBy.Modified, descending: true));
        Assert.Equal(["zeta", "beta.txt", "alpha.md"], Names(SortBy.Name, descending: true));
    }

    [Fact]
    public void Hidden_and_dot_items_appear_on_demand()
    {
        var names = Browser.Read(_zone, showHidden: true).Select(i => i.Name).ToArray();
        Assert.Contains(".config", names);
        Assert.Contains("cache.txt", names);
    }

    [Fact]
    public void Back_forward_and_up_follow_the_visits()
    {
        var browser = new Browser(_zone);
        Assert.False(browser.CanGoBack);
        browser.Go(_sub);
        browser.Back();
        Assert.Equal(_zone, browser.Current);
        browser.Forward();
        Assert.Equal(_sub, browser.Current);
        browser.Up();
        Assert.Equal(_zone, browser.Current);
        Assert.False(browser.CanGoForward);
    }

    [Fact]
    public void A_folder_deleted_since_the_visit_is_skipped_by_back()
    {
        var browser = new Browser(_zone);
        var gone = Directory.CreateDirectory(Path.Combine(_zone, "gone")).FullName;
        browser.Go(gone);
        browser.Go(_sub);
        Directory.Delete(gone);
        browser.Back();
        Assert.Equal(_zone, browser.Current);
    }

    [Theory]
    [InlineData(@"\\serveur\partage")]
    [InlineData("relatif")]
    public void Network_and_relative_paths_are_refused(string path) => Assert.Throws<FileRefusedException>(() => Browser.Folder(path));

    [Fact]
    public void A_drive_letter_alone_is_the_root_of_the_drive()
    {
        var root = Path.GetPathRoot(_zone)!;
        Assert.Equal(root, Browser.Folder(root.TrimEnd('\\')));
        Assert.Equal(root, Browser.Folder(root));
    }
}
