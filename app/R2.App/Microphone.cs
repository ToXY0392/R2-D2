using System.Runtime.InteropServices;
using NAudio.Wave;
using R2.Core;

namespace R2.App;

/// <summary>Continuous listening: raises <see cref="Heard"/> for each utterance, on an audio thread.</summary>
public sealed class Microphone : IDisposable
{
    private readonly VoiceSegmenter _segmenter = new();
    private readonly WaveIn _input = new() { WaveFormat = new WaveFormat(VoiceSegmenter.Rate, 16, 1), BufferMilliseconds = 50 };

    public event Action<float[]>? Heard;

    /// <summary>True while R2 must not listen: it is working or speaking.</summary>
    public volatile bool Deaf;

    public Microphone()
    {
        _input.DataAvailable += (_, e) =>
        {
            if (Deaf) { _segmenter.Reset(); return; }
            var samples = MemoryMarshal.Cast<byte, short>(e.Buffer.AsSpan(0, e.BytesRecorded));
            foreach (var utterance in _segmenter.Feed(samples)) Heard?.Invoke(utterance);
        };
    }

    public void Start() => _input.StartRecording();

    public void Dispose()
    {
        _input.StopRecording();
        _input.Dispose();
    }
}
