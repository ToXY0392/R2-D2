using System.Text.Json.Nodes;
using R2.Core;
using Xunit;

namespace R2.Core.Tests;

public sealed class ToolGroupTests : IDisposable
{
    private readonly string _zone = Directory.CreateTempSubdirectory("r2groups-").FullName;

    public void Dispose() => Directory.Delete(_zone, recursive: true);

    private FileTools Tools() =>
        new(new FileEngine(new PathGuard([_zone]), new Journal(Path.Combine(_zone, "journal.json")), null!, _ => false), [_zone]) { Permissions = new(Write: true, Recycle: true) };

    private static string[] Names(JsonArray defs) => defs.Select(d => d!["function"]!["name"]!.GetValue<string>()).Order().ToArray();

    [Fact]
    public void Without_a_filter_every_allowed_tool_is_offered_as_before()
    {
        var all = Names(Tools().Definitions());
        Assert.Equal(10, all.Length);
        Assert.Contains("afficher_markdown", all);
    }

    [Fact]
    public void The_files_group_leaves_out_the_display_tool_and_each_tool_has_a_group()
    {
        var files = Names(Tools().Definitions(groups: new HashSet<ToolGroup> { ToolGroup.Files }));
        Assert.Equal(9, files.Length);
        Assert.DoesNotContain("afficher_markdown", files);
        Assert.All(Names(Tools().Definitions()), n => Assert.NotNull(FileTools.GroupOf(n)));
        Assert.Null(FileTools.GroupOf("inconnu"));
    }

    [Fact]
    public void A_group_never_gives_a_power_the_user_did_not_tick()
    {
        var tools = Tools();
        tools.Permissions = new();
        var files = Names(tools.Definitions(groups: new HashSet<ToolGroup> { ToolGroup.Files }));
        Assert.Equal(["chercher", "lire_fichier", "lister_dossier"], files);
    }
}
