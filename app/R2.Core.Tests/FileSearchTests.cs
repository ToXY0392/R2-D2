using R2.Core;
using Xunit;

namespace R2.Core.Tests;

public sealed class FileSearchTests : IDisposable
{
    private readonly string _zone = Directory.CreateTempSubdirectory("r2search-").FullName;

    public FileSearchTests()
    {
        var deep = Directory.CreateDirectory(Path.Combine(_zone, "Factures", "2025")).FullName;
        File.WriteAllText(Path.Combine(deep, "Facture EDF.pdf"), "a");
        File.WriteAllText(Path.Combine(_zone, "photo.PNG"), "b");
        File.WriteAllText(Path.Combine(_zone, "notes.txt"), "c");
        File.SetLastWriteTime(Path.Combine(_zone, "notes.txt"), DateTime.Now.AddDays(-40));
        Directory.CreateDirectory(Path.Combine(_zone, ".git"));
        File.WriteAllText(Path.Combine(_zone, ".git", "facture secrete.txt"), "d");
    }

    public void Dispose() => Directory.Delete(_zone, recursive: true);

    private string[] Names(string query, SearchKind kind = SearchKind.All, DateTime? since = null) =>
        FileSearch.Find(_zone, query, kind, since, CancellationToken.None, out _).Select(i => i.Name).Order().ToArray();

    [Fact]
    public void Name_words_are_found_in_subfolders_without_case_or_accents()
    {
        Assert.Equal(["Facture EDF.pdf", "Factures"], Names("FACTURE"));
        Assert.Equal(["Facture EDF.pdf"], Names("edf facture"));
    }

    [Fact]
    public void Dot_folders_are_not_entered()
    {
        Assert.DoesNotContain("facture secrete.txt", Names("secrete"));
    }

    [Fact]
    public void Kind_and_date_narrow_the_result()
    {
        Assert.Equal(["Factures"], Names("fact", SearchKind.Folders));
        Assert.Equal(["photo.PNG"], Names("", SearchKind.Images));
        Assert.DoesNotContain("notes.txt", Names("", SearchKind.Documents, DateTime.Now.AddDays(-7)));
        Assert.Contains("notes.txt", Names("", SearchKind.Documents));
    }

    [Fact]
    public void A_cancelled_search_stops()
    {
        using var stop = new CancellationTokenSource();
        stop.Cancel();
        Assert.Throws<OperationCanceledException>(() => FileSearch.Find(_zone, "", SearchKind.All, null, stop.Token, out _));
    }
}
