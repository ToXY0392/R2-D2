using System.Runtime.InteropServices;
using NAudio.Wave;
using R2.Core;

namespace R2.App;

/// <summary>Continuous listening: raises <see cref="Heard"/> for each utterance, on an audio thread.</summary>
public sealed class Microphone : IDisposable
{
    private readonly VoiceSegmenter _segmenter;
    private readonly WaveIn _input;

    public event Action<float[]>? Heard;

    /// <summary>Loudness of the latest 50 ms, from 0 to 1.</summary>
    public event Action<double>? Level;

    /// <summary>Raised when a voice starts or stops being picked up.</summary>
    public event Action<bool>? Hearing;

    /// <summary>True while R2 must not listen: it is working or speaking.</summary>
    public volatile bool Deaf;

    /// <summary>Names of the inputs, in the order of their numbers.</summary>
    public static IReadOnlyList<string> Devices() =>
        Enumerable.Range(0, WaveIn.DeviceCount).Select(i => WaveIn.GetCapabilities(i).ProductName).ToList();

    public Microphone(int device, double threshold)
    {
        _segmenter = new VoiceSegmenter(threshold);
        _input = new WaveIn { DeviceNumber = device, WaveFormat = new WaveFormat(VoiceSegmenter.Rate, 16, 1), BufferMilliseconds = 50 };
        _input.DataAvailable += (_, e) =>
        {
            if (Deaf) { _segmenter.Reset(); return; }
            var samples = MemoryMarshal.Cast<byte, short>(e.Buffer.AsSpan(0, e.BytesRecorded));
            double sum = 0;
            foreach (var sample in samples) sum += sample / 32768.0 * (sample / 32768.0);
            Level?.Invoke(Math.Sqrt(sum / Math.Max(1, samples.Length)));
            var before = _segmenter.Hearing;
            foreach (var utterance in _segmenter.Feed(samples)) Heard?.Invoke(utterance);
            if (_segmenter.Hearing != before) Hearing?.Invoke(_segmenter.Hearing);
        };
    }

    public void Start() => _input.StartRecording();

    public void Dispose()
    {
        _input.StopRecording();
        _input.Dispose();
    }
}
