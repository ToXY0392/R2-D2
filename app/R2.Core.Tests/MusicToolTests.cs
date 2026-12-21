using System.Text.Json.Nodes;
using R2.Core;
using Xunit;

namespace R2.Core.Tests;

public sealed class MusicToolTests : IDisposable
{
    private readonly string _zone = Directory.CreateTempSubdirectory("r2music-").FullName;
    private readonly FakeMusic _music = new();

    public void Dispose() => Directory.Delete(_zone, recursive: true);

    private sealed class FakeMusic : IMusic
    {
        public bool Open = true;
        public readonly List<string> Done = [];
        public string? NowPlaying() => Open ? "Titre — Artiste" : null;
        public bool Send(MusicCommand command) { if (Open) Done.Add(command.ToString()); return Open; }
        public bool Search(string text) { Done.Add("cherche " + text); return true; }
    }

    private FileTools Tools(bool music = true) =>
        new(new FileEngine(new PathGuard([_zone]), new Journal(Path.Combine(_zone, "journal.json")), null!, _ => false), [_zone])
        { Permissions = new(Music: music), Music = _music };

    private static string[] Names(JsonArray defs) => defs.Select(d => d!["function"]!["name"]!.GetValue<string>()).ToArray();

    [Fact]
    public void Music_is_off_by_default()
    {
        Assert.False(new Settings().Music);
        var tools = Tools(music: false);
        Assert.DoesNotContain(Names(tools.Definitions()), n => n.StartsWith("musique_"));
        Assert.StartsWith("REFUS", tools.Run("musique_commande", """{"action":"pause"}""", "pause"));
        Assert.Empty(_music.Done);
    }

    [Theory]
    [InlineData("pause", "Pause")]
    [InlineData("lecture", "Play")]
    [InlineData("suivant", "Next")]
    [InlineData("precedent", "Previous")]
    public void A_command_reaches_the_player(string action, string sent)
    {
        var result = Tools().Run("musique_commande", "{\"action\":\"" + action + "\"}", action);
        Assert.False(result.StartsWith("ERREUR"));
        Assert.Equal([sent], _music.Done);
    }

    [Fact]
    public void Without_a_player_nothing_is_claimed()
    {
        _music.Open = false;
        Assert.StartsWith("ERREUR", Tools().Run("musique_commande", """{"action":"pause"}""", "pause"));
        Assert.StartsWith("ERREUR", Tools().Run("musique_en_cours", "{}", "c'est quoi"));
    }

    [Fact]
    public void A_search_is_opened_and_the_user_picks()
    {
        var result = Tools().Run("musique_chercher", """{"recherche":"Cantina Band"}""", "joue Cantina Band");
        Assert.Equal(["cherche Cantina Band"], _music.Done);
        Assert.Contains("clique", result);
    }

    [Fact]
    public void The_music_tools_are_their_own_group()
    {
        Assert.Equal(ToolGroup.Music, FileTools.GroupOf("musique_commande"));
        Assert.False(FileTools.Writes("musique_commande"));
    }
}
