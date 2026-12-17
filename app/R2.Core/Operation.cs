namespace R2.Core;

/// <summary>A copy, or a move to another drive, while it runs: how far it is, how to stop it, how it ended.</summary>
public sealed class Operation(string verb, string name, string folder, CancellationToken outside = default)
{
    private readonly CancellationTokenSource _stop = CancellationTokenSource.CreateLinkedTokenSource(outside);
    private long _done;
    private volatile string? _outcome;

    public string Verb { get; } = verb;
    /// <summary>What is written, and where, short enough to be read at a glance.</summary>
    public string Name { get; } = name.Length > 40 ? name[..28] + "…" + name[^10..] : name;
    public string Folder { get; } = Path.GetFileName(folder) is { Length: > 0 } last ? last : folder;
    /// <summary>Bytes to write; zero until measured.</summary>
    public long Total { get; set; }
    public double Fraction => Total > 0 ? Math.Min(1, (double)Interlocked.Read(ref _done) / Total) : 0;
    public CancellationToken Token => _stop.Token;
    /// <summary>Null while it runs.</summary>
    public string? Outcome => _outcome;

    public void Add(long bytes) => Interlocked.Add(ref _done, bytes);
    public void Stop() => _stop.Cancel();
    public void End(string outcome) => _outcome = outcome;
}
