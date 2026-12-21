using R2.Core;
using Xunit;

namespace R2.Core.Tests;

public sealed class FileToolsSearchTests : IDisposable
{
    private sealed class NoBin : IRecycleBin
    {
        public void Send(string path) => throw new InvalidOperationException("nothing may be recycled here");
    }

    private readonly string _tmp = Directory.CreateTempSubdirectory("r2tools-").FullName;
    private readonly string _mine, _elsewhere;
    private readonly FileTools _tools;

    public FileToolsSearchTests()
    {
        _mine = Directory.CreateDirectory(Path.Combine(_tmp, "mine")).FullName;
        _elsewhere = Directory.CreateDirectory(Path.Combine(_tmp, "elsewhere")).FullName;
        File.WriteAllText(Path.Combine(_mine, "recette.txt"), "farine");
        File.WriteAllText(Path.Combine(_elsewhere, "iba_recettes.csv"), "x");
        var engine = new FileEngine(new PathGuard([_mine]), new Journal(Path.Combine(_tmp, "journal.json")), new NoBin(), _ => false);
        _tools = new FileTools(engine, [_mine]);
    }

    public void Dispose() => Directory.Delete(_tmp, recursive: true);

    private string Search(string folder, string text) => _tools.Run("chercher", $"{{\"dossier\":{System.Text.Json.JsonSerializer.Serialize(folder)},\"texte\":\"{text}\"}}", "où est " + text);

    [Fact]
    public void A_search_in_a_folder_the_model_made_up_looks_in_the_users_folders_instead()
    {
        var found = Search(_elsewhere, "recette");
        Assert.Contains(Path.Combine(_mine, "recette.txt"), found);
        Assert.DoesNotContain("iba_recettes", found);
    }

    [Fact]
    public void A_search_in_one_of_the_users_folders_stays_there()
    {
        Assert.Contains("recette.txt", Search(_mine, "recette"));
    }
}
