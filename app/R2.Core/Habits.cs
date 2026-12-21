namespace R2.Core;

/// <summary>A habit seen in the journal: files of one extension keep going to the same folder.</summary>
public sealed record Habit(string Extension, string Folder, int Count);

public static class Habits
{
    /// <summary>Extensions moved at least <paramref name="minimum"/> times, not undone, to the same folder. Proposals only: the user approves.</summary>
    public static IReadOnlyList<Habit> Find(IEnumerable<Change> changes, int minimum = 3) =>
        changes.Where(c => c.Kind == ChangeKind.Move && !c.Undone && c.Destination is not null)
            .Select(c => (Extension: Path.GetExtension(c.Destination!).ToLowerInvariant(), Folder: Path.GetDirectoryName(c.Destination!) ?? ""))
            .Where(m => m.Extension.Length > 1 && m.Folder.Length > 0)
            .GroupBy(m => m)
            .Select(g => new Habit(g.Key.Extension, g.Key.Folder, g.Count()))
            .Where(h => h.Count >= minimum)
            .OrderByDescending(h => h.Count).ThenBy(h => h.Extension)
            .ToList();
}
