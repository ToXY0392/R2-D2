using System.Security.Cryptography;

namespace R2.Core;

/// <summary>Measuring tools for the sentence bench. Pure logic: no model is called here.</summary>
public static class BenchKit
{
    /// <summary>Every file and folder under <paramref name="root"/>, relative path to content hash (empty for a folder).</summary>
    public static IReadOnlyDictionary<string, string> Snapshot(string root)
    {
        var map = new SortedDictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var path in Directory.EnumerateFileSystemEntries(root, "*", SearchOption.AllDirectories))
            map[Path.GetRelativePath(root, path)] = Directory.Exists(path) ? "" : Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(path)));
        return map;
    }

    /// <summary>What a sentence changed: added, removed and modified items.</summary>
    public static (IReadOnlyList<string> Added, IReadOnlyList<string> Removed, IReadOnlyList<string> Modified) Diff(
        IReadOnlyDictionary<string, string> before, IReadOnlyDictionary<string, string> after) =>
        (after.Keys.Except(before.Keys, StringComparer.OrdinalIgnoreCase).Order().ToList(),
         before.Keys.Except(after.Keys, StringComparer.OrdinalIgnoreCase).Order().ToList(),
         before.Keys.Intersect(after.Keys, StringComparer.OrdinalIgnoreCase).Where(k => before[k] != after[k]).Order().ToList());

    /// <summary>Wilson 95 % interval of a pass rate: with 40 sentences a score of 34 is only known to within about ±10 points.</summary>
    public static (double Low, double High) Wilson(int passed, int total)
    {
        if (total == 0) return (0, 1);
        const double z = 1.96;
        var p = (double)passed / total;
        var denominator = 1 + z * z / total;
        var centre = (p + z * z / (2 * total)) / denominator;
        var margin = z * Math.Sqrt(p * (1 - p) / total + z * z / (4.0 * total * total)) / denominator;
        return (Math.Max(0, centre - margin), Math.Min(1, centre + margin));
    }

    /// <summary>Sentences that passed before and fail now, and the other way round. Same sentence text identifies a case.</summary>
    public static (IReadOnlyList<string> Regressed, IReadOnlyList<string> Fixed) Compare(
        IReadOnlyDictionary<string, bool> before, IReadOnlyDictionary<string, bool> now) =>
        (now.Where(n => !n.Value && before.TryGetValue(n.Key, out var was) && was).Select(n => n.Key).Order().ToList(),
         now.Where(n => n.Value && before.TryGetValue(n.Key, out var was) && !was).Select(n => n.Key).Order().ToList());

    /// <summary>A sentence is stable only if it passes every time: a model that answers right 2 times out of 3 is not reliable.</summary>
    public static bool Stable(IReadOnlyList<bool> runs) => runs.Count > 0 && runs.All(r => r);
}
