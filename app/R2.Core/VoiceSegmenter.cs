namespace R2.Core;

/// <summary>Cuts a continuous 16 kHz mono stream into utterances, on silence.</summary>
public sealed class VoiceSegmenter
{
    public const int Rate = 16000;
    private const int Block = Rate / 20; // 50 ms
    private const int SilenceBlocks = 30; // 1.5 s ends an utterance
    private const int MinVoiceBlocks = 6; // shorter noises (a click, a cough) are dropped
    private const int MaxSamples = Rate * 30;
    private const int LeadBlocks = 6; // kept before the first loud block, so the first syllable is whole

    private readonly List<float> _pending = [];
    private readonly Queue<float[]> _lead = new();
    private readonly List<float> _utterance = [];
    private double _noise = .005;
    private int _voiced, _quiet;

    /// <summary>Returns the utterances completed by these samples.</summary>
    public IReadOnlyList<float[]> Feed(ReadOnlySpan<short> samples)
    {
        var done = new List<float[]>();
        foreach (var s in samples)
        {
            _pending.Add(s / 32768f);
            if (_pending.Count < Block) continue;
            if (Take([.. _pending]) is { } utterance) done.Add(utterance);
            _pending.Clear();
        }
        return done;
    }

    /// <summary>Forgets what was being heard.</summary>
    public void Reset()
    {
        _pending.Clear();
        _lead.Clear();
        _utterance.Clear();
        _voiced = _quiet = 0;
    }

    private float[]? Take(float[] block)
    {
        var level = Math.Sqrt(block.Average(v => (double)v * v));
        var loud = level > Math.Max(.012, _noise * 3);
        // The noise floor follows the room, only while nobody speaks.
        if (!loud && _voiced == 0) _noise = _noise * .95 + level * .05;
        if (_voiced == 0 && !loud)
        {
            _lead.Enqueue(block);
            if (_lead.Count > LeadBlocks) _lead.Dequeue();
            return null;
        }
        if (_voiced == 0) foreach (var before in _lead) _utterance.AddRange(before);
        _lead.Clear();
        _utterance.AddRange(block);
        if (loud) { _voiced++; _quiet = 0; } else _quiet++;
        if (_quiet < SilenceBlocks && _utterance.Count < MaxSamples) return null;
        var result = _voiced >= MinVoiceBlocks ? _utterance.ToArray() : null;
        Reset();
        return result;
    }
}
