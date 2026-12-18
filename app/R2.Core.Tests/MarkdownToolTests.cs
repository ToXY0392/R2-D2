using R2.Core;
using Xunit;

namespace R2.Core.Tests;

public sealed class MarkdownToolTests
{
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

        Assert.StartsWith("ERREUR", result);
        Assert.False(called);
    }
}
