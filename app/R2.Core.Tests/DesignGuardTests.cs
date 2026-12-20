using System.Text.RegularExpressions;
using Xunit;

namespace R2.Core.Tests;

// Guard rails for the design: they read the source files, they draw nothing.
public class DesignGuardTests
{
    private static string Root()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "AGENTS.md"))) dir = dir.Parent;
        return dir?.FullName ?? throw new InvalidOperationException("Repository root not found.");
    }

    private static IEnumerable<string> AppSources() =>
        Directory.EnumerateFiles(Path.Combine(Root(), "app", "R2.App"), "*.*", SearchOption.AllDirectories)
            .Where(f => (f.EndsWith(".xaml") || f.EndsWith(".cs")) && !f.Contains(@"\obj\") && !f.Contains(@"\bin\"));

    [Fact]
    public void Every_colour_in_the_app_belongs_to_the_palette()
    {
        var palette = File.ReadAllLines(Path.Combine(Root(), "docs", "design", "palette.txt"))
            .Where(l => l.Length > 0 && !l.StartsWith('#')).Select(l => l.Split(' ')[0].ToUpperInvariant()).ToHashSet();
        var strangers = new SortedSet<string>();
        foreach (var file in AppSources())
            foreach (Match m in Regex.Matches(File.ReadAllText(file), @"#([0-9A-Fa-f]{8}|[0-9A-Fa-f]{6})\b"))
            {
                var rgb = m.Groups[1].Value[^6..].ToUpperInvariant();
                if (!palette.Contains(rgb)) strangers.Add($"#{rgb} in {Path.GetFileName(file)}");
            }
        Assert.True(strangers.Count == 0, "Colours outside docs/design/palette.txt (ask the owner): " + string.Join(", ", strangers));
    }

    [Fact]
    public void The_divider_and_the_storybook_stay_in_the_repository()
    {
        Assert.True(File.Exists(Path.Combine(Root(), "docs", "assets", "divider.svg")));
        Assert.True(File.Exists(Path.Combine(Root(), "docs", "design", "storybook.html")));
    }
}
