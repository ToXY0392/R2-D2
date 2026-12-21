using R2.Core;
using Xunit;

namespace R2.Core.Tests;

public sealed class BenchKitTests : IDisposable
{
    private readonly string _zone = Directory.CreateTempSubdirectory("r2benchkit-").FullName;

    public void Dispose() => Directory.Delete(_zone, recursive: true);

    [Fact]
    public void A_diff_tells_what_a_sentence_added_removed_and_modified()
    {
        File.WriteAllText(Path.Combine(_zone, "a.txt"), "1");
        File.WriteAllText(Path.Combine(_zone, "b.txt"), "2");
        var before = BenchKit.Snapshot(_zone);
        File.WriteAllText(Path.Combine(_zone, "a.txt"), "changed");
        File.Delete(Path.Combine(_zone, "b.txt"));
        Directory.CreateDirectory(Path.Combine(_zone, "Archive"));
        var (added, removed, modified) = BenchKit.Diff(before, BenchKit.Snapshot(_zone));
        Assert.Equal(["Archive"], added);
        Assert.Equal(["b.txt"], removed);
        Assert.Equal(["a.txt"], modified);
    }

    [Fact]
    public void Nothing_changed_gives_an_empty_diff()
    {
        File.WriteAllText(Path.Combine(_zone, "a.txt"), "1");
        var snapshot = BenchKit.Snapshot(_zone);
        var (added, removed, modified) = BenchKit.Diff(snapshot, BenchKit.Snapshot(_zone));
        Assert.Empty(added.Concat(removed).Concat(modified));
    }

    [Fact]
    public void The_interval_is_wide_for_few_sentences_and_narrows_with_more()
    {
        var (low, high) = BenchKit.Wilson(34, 40);
        Assert.InRange(low, .70, .74);
        Assert.InRange(high, .92, .94);
        var (low2, high2) = BenchKit.Wilson(340, 400);
        Assert.True(high2 - low2 < high - low);
        Assert.Equal((0d, 1d), BenchKit.Wilson(0, 0));
    }

    [Fact]
    public void Two_runs_are_compared_sentence_by_sentence()
    {
        var before = new Dictionary<string, bool> { ["a"] = true, ["b"] = false, ["c"] = true };
        var now = new Dictionary<string, bool> { ["a"] = false, ["b"] = true, ["c"] = true, ["d"] = false };
        var (regressed, fixedNow) = BenchKit.Compare(before, now);
        Assert.Equal(["a"], regressed);
        Assert.Equal(["b"], fixedNow);
    }

    [Fact]
    public void A_sentence_is_stable_only_if_every_run_passes()
    {
        Assert.True(BenchKit.Stable([true, true, true]));
        Assert.False(BenchKit.Stable([true, false, true]));
        Assert.False(BenchKit.Stable([]));
    }
}
