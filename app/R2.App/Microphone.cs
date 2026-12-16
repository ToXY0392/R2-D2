using System.Runtime.InteropServices;
using NAudio.Wave;
using R2.Core;

namespace R2.App;

/// <summary>
/// The microphone, on an audio thread. By default it cuts what it hears into sentences and raises <see cref="Heard"/>;
/// in manual mode it keeps everything until <see cref="Take"/> is called.
/// </summary>
public sealed class Microphone : IDisposable
{
    private const int MaxTake = VoiceSegmenter.Rate * 300; // a forgotten microphone stops filling after 5 minutes

    private readonly VoiceSegmenter _segmenter;
    private readonly WaveIn _input;
    private readonly List<float> _take = [];
    private readonly double _threshold;
    private int _buffers;

    public event Action<float[]>? Heard;

    /// <summary>Manual mode, twice a second: everything said so far, to show it being written.</summary>
    public event Action<float[]>? Partial;

    /// <summary>Loudness of the latest 50 ms, from 0 to 1.</summary>
    public event Action<double>? Level;

    /// <summary>True while R2 must not listen: it is working or speaking.</summary>
    public volatile bool Deaf;

    /// <summary>Names of the inputs, in the order of their numbers.</summary>
    public static IReadOnlyList<string> Devices() =>
        Enumerable.Range(0, WaveIn.DeviceCount).Select(i => WaveIn.GetCapabilities(i).ProductName).ToList();

    public Microphone(int device, double threshold, bool manual = false)
    {
        _threshold = threshold;
        _segmenter = new VoiceSegmenter(threshold);
        _input = new WaveIn { DeviceNumber = device, WaveFormat = new WaveFormat(VoiceSegmenter.Rate, 16, 1), BufferMilliseconds = 50 };
        _input.DataAvailable += (_, e) =>
        {
            if (Deaf) { _segmenter.Reset(); return; }
            var samples = MemoryMarshal.Cast<byte, short>(e.Buffer.AsSpan(0, e.BytesRecorded));
            double sum = 0;
            foreach (var sample in samples) sum += sample / 32768.0 * (sample / 32768.0);
            Level?.Invoke(Math.Sqrt(sum / Math.Max(1, samples.Length)));
            if (!manual)
            {
                foreach (var utterance in _segmenter.Feed(samples)) Heard?.Invoke(utterance);
                return;
            }
            float[]? soFar = null;
            lock (_take)
            {
                if (_take.Count >= MaxTake) return;
                foreach (var sample in samples) _take.Add(sample / 32768f);
                // Buffers last 50 ms.
                if (++_buffers % 10 == 0) soFar = VoiceSegmenter.Louder([.. _take]);
            }
            if (soFar is not null) Partial?.Invoke(soFar);
        };
    }

    public void Start() => _input.StartRecording();

    /// <summary>Everything said in manual mode, ready to transcribe.</summary>
    public float[] Take()
    {
        float[] spoken;
        lock (_take) spoken = VoiceSegmenter.Spoken([.. _take], _threshold);
        return spoken.Length == 0 ? [] : VoiceSegmenter.Louder(spoken);
    }

    public void Dispose()
    {
        _input.StopRecording();
        _input.Dispose();
    }
}
