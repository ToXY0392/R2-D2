namespace R2.Core;

/// <summary>Cuts a continuous 16 kHz mono stream into utterances, on silence.</summary>
public sealed class VoiceSegmenter(double threshold = .006)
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
    private double _noise = .001;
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

    /// <summary>True while an utterance is being heard.</summary>
    public bool Hearing => _voiced > 0;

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
        // The threshold is set in the microphone settings; the room noise raises it when needed.
        var loud = level > Math.Max(threshold, _noise * 3.5);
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
        var result = _voiced >= MinVoiceBlocks ? Louder([.. _utterance]) : null;
        Reset();
        return result;
    }

    /// <summary>Without the silence before and after the voice, which makes Whisper loop. Empty when nobody spoke.</summary>
    public static float[] Spoken(float[] samples, double threshold)
    {
        int first = -1, last = -1;
        for (var at = 0; at + Block <= samples.Length; at += Block)
        {
            if (Math.Sqrt(samples.Skip(at).Take(Block).Average(v => (double)v * v)) <= threshold) continue;
            if (first < 0) first = at;
            last = at + Block;
        }
        if (first < 0) return [];
        first = Math.Max(0, first - LeadBlocks * Block);
        return samples[first..Math.Min(samples.Length, last + LeadBlocks * Block)];
    }

    // A quiet microphone is amplified before transcription, at most 20 times.
    public static float[] Louder(float[] samples)
    {
        var gain = Math.Min(20, .9f / Math.Max(samples.Max(Math.Abs), .001f));
        return gain <= 1 ? samples : [.. samples.Select(s => s * gain)];
    }
}
