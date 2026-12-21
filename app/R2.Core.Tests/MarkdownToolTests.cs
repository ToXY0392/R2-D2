using R2.Core;
using Xunit;

namespace R2.Core.Tests;

public sealed class MarkdownToolTests : IDisposable
{
    private readonly string _zone = Directory.CreateTempSubdirectory("r2md-").FullName;

    public void Dispose() => Directory.Delete(_zone, recursive: true);

    [Fact]
    public void A_markdown_note_is_written_with_its_extension_shown_and_never_overwritten()
    {
        var engine = new FileEngine(new PathGuard([_zone]), new Journal(Path.Combine(_zone, "journal.json")), null!, _ => false);
        string? shown = null;
        var tools = new FileTools(engine, [_zone]) { Permissions = new(Write: true), Display = (name, _) => shown = name };
        var args = "{\"chemin\":\"" + Path.Combine(_zone, "courses").Replace("\\", "\\\\") + "\",\"contenu\":\"# Courses\"}";

        Assert.StartsWith("Fichier markdown créé", tools.Run("creer_markdown", args, ""));
        Assert.Equal("# Courses", File.ReadAllText(Path.Combine(_zone, "courses.md")));
        Assert.Equal("courses.md", shown);
        Assert.StartsWith("ERREUR", tools.Run("creer_markdown", args, ""));
    }

    private static FileTools Tools(Action<string, string>? display) =>
        new(null!, []) { Permissions = new(Read: false), Display = display };

    [Fact]
    public void The_markdown_window_is_offered_and_shown_even_without_any_file_permission()
    {
        (string, string)? shown = null;
        var tools = Tools((name, text) => shown = (name, text));

        Assert.Contains("afficher_markdown", tools.Definitions().ToJsonString());
        Assert.StartsWith("Affiché", tools.Run("afficher_markdown", "{\"nom\":\"plan.md\",\"contenu\":\"# Plan\"}", ""));
        Assert.Equal(("plan.md", "# Plan"), shown);
    }

    [Fact]
    public void An_empty_text_shows_nothing()
    {
        var called = false;
        var result = Tools((_, _) => called = true).Run("afficher_markdown", "{\"nom\":\"a.md\",\"contenu\":\"  \"}", "");

        Assert.StartsWith("Rien à afficher", result);
        Assert.False(called);
    }
}
