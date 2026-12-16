using System.Text.Json;

namespace R2.Core;

public enum ChangeKind { CreateFolder, Copy, Move, Recycle, CreateFile }

public sealed record Change(Guid Id, DateTimeOffset At, ChangeKind Kind, string Source, string? Destination, bool Undone = false);

/// <summary>Every change R2 made, kept in a JSON file across restarts.</summary>
public sealed class Journal
{
    private readonly string _file;
    private readonly List<Change> _changes;

    public Journal(string file)
    {
        _file = file;
        _changes = File.Exists(file) ? JsonSerializer.Deserialize<List<Change>>(File.ReadAllText(file)) ?? [] : [];
    }

    public IReadOnlyList<Change> Changes => _changes;

    public Change Add(ChangeKind kind, string source, string? destination = null)
    {
        var change = new Change(Guid.NewGuid(), DateTimeOffset.Now, kind, source, destination);
        _changes.Add(change);
        Save();
        return change;
    }

    public void MarkUndone(Guid id)
    {
        var i = _changes.FindIndex(c => c.Id == id);
        _changes[i] = _changes[i] with { Undone = true };
        Save();
    }

    // Written to a temporary file first: a crash never leaves a half-written journal.
    private void Save()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(_file))!);
        File.WriteAllText(_file + ".tmp", JsonSerializer.Serialize(_changes));
        File.Move(_file + ".tmp", _file, overwrite: true);
    }
}
