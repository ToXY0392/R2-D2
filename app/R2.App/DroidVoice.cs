using System.IO;
using System.Media;
using System.Text;

namespace R2.App;

/// <summary>Loudness, pitch, spread and syllable length of a mood, with the colour of the wave.</summary>
public sealed record Mood(string Name, double Volume, double Base, double Spread, double Syllable, double Swing, string Colour);

/// <summary>
/// R2's language, synthesized: resonant chirps and whistles, no recorded sound.
/// Same recipe as the draft (index.html): each letter picks a note, so a sentence always sounds the same.
/// </summary>
public sealed class DroidVoice
{
    public const int Rate = 44100;

    private static readonly Mood[] Moods =
    [
        new("cri", .6, 1900, 2.4, .05, 2.2, "#ff3b30"),
        new("colere", .5, 520, 2.2, .07, 1.7, "#ff6a3d"),
        new("peur", .45, 2000, 1.8, .06, 1.5, "#ff9a3d"),
        new("joie", .3, 1300, 1.5, .09, 1, "#6fd8ff"),
        new("fier", .3, 1100, 1.3, .1, 1, "#5aa8ff"),
        new("moqueur", .25, 1500, 1.6, .08, .8, "#ffd23f"),
        new("curieux", .22, 1200, 1.4, .1, .7, "#5fe8b8"),
        new("triste", .12, 700, .6, .16, .4, "#7b8cff"),
        new("chuchote", .05, 1600, .8, .12, .18, "#c8e6ff")
    ];

    private enum Wave { Sine, Square, Saw }

    private readonly List<float> _mix = [];
    private SoundPlayer? _player;

    public bool Muted { get; set; }

    public static Mood Of(string name) => Array.Find(Moods, m => m.Name == name) ?? Array.Find(Moods, m => m.Name == "curieux")!;

    /// <summary>Plays the beeps for one sentence and returns the samples, for the wave and the subtitle timing.</summary>
    public float[] Speak(Mood mood, string text, bool opening)
    {
        var samples = Compose(mood, text, opening);
        _player?.Stop();
        if (!Muted)
        {
            _player = new SoundPlayer(ToWav(samples));
            _player.Play();
        }
        return samples;
    }

    public void Stop() => _player?.Stop();

    private float[] Compose(Mood mood, string text, bool opening)
    {
        _mix.Clear();
        var letters = text.ToLowerInvariant().Normalize(NormalizationForm.FormD).Where(c => c is >= 'a' and <= 'z').ToArray();
        if (letters.Length == 0) letters = ['r'];
        var words = text.Split(' ', StringSplitOptions.RemoveEmptyEntries).Length;
        var syllables = Math.Max(3, Math.Min(12, (int)Math.Round(words * .8)));
        var step = Math.Max(1, (int)Math.Round(letters.Length / (double)syllables));
        var notes = new List<int>();
        for (var i = 0; i < letters.Length && notes.Count < syllables; i += step) notes.Add(letters[i] - 'a');
        while (notes.Count < 4) notes.Add(notes.Count * 7 % 26);

        // The signature gesture of the mood: at the start of the first sentence, or at the end.
        var (before, after) = mood.Name switch
        {
            "cri" => ("cri", "cri"),
            "colere" => ("razz", "razz"),
            "peur" => ("tremble", "tremble"),
            "joie" => (null, "trille"),
            "fier" => (null, "sifflet"),
            "moqueur" => (null, "razz"),
            "curieux" => (null, "question"),
            "triste" => ("gemit", null),
            _ => ((string?)null, (string?)null)
        };

        var t = .03;
        if (before is not null && opening) t = Gesture(before, t) + .06;
        for (var i = 0; i < notes.Count; i++)
        {
            var c = notes[i];
            var d = mood.Syllable * (.6 + Random(c + i) * .9);
            var pitch = mood.Base * Math.Pow(2, (c - 12) / 12.0 * mood.Spread);
            var up = c % 3 == 0 ? 1.7 : c % 3 == 1 ? .55 : 1.15;
            var note = i;
            Syllable(t, d, pitch, Math.Max(60, pitch * up), mood.Name == "colere" ? Wave.Saw : Wave.Square,
                14 + Random(c) * 16, k => pitch * (.6 + Random(c * 31 + k + note) * 1.4));
            t += d + (Random(c + i * 7) < .25 ? mood.Syllable * .9 : .012);
            if (i == notes.Count / 2 && Random(c * 13 + i) < .3) t = Gesture(Random(c) < .5 ? "trille" : "sifflet", t + .04) + .04;
        }
        if (after is not null) Gesture(after, t + .05);
        return _mix.Select(s => (float)Math.Clamp(s * mood.Volume, -1, 1)).ToArray();
    }

    // Scream, happy trill, rising question, mocking raspberry, moan, tremble, whistle.
    private double Gesture(string name, double t)
    {
        switch (name)
        {
            case "cri": Glide(t, Wave.Sine, 2900, 850, 1.05, .9, 22, 120); Glide(t, Wave.Square, 1450, 420, 1.05, .25, 22, 60, 1800); return t + 1.1;
            case "trille": for (var i = 0; i < 7; i++) Glide(t + i * .055, Wave.Sine, 1500 + i * 120, 2500 + i * 120, .05, .7); return t + .42;
            case "question": Glide(t, Wave.Sine, 950, 900, .14, .7); Glide(t + .14, Wave.Sine, 900, 2300, .26, .8); return t + .42;
            case "razz": Glide(t, Wave.Saw, 170, 120, .5, .6, 32, 70, 700); return t + .52;
            case "gemit": Glide(t, Wave.Sine, 1250, 380, .95, .6, 5, 40); return t + .97;
            case "tremble": Glide(t, Wave.Sine, 1500, 1150, .7, .6, 15, 260); return t + .72;
            default: Glide(t, Wave.Sine, 1100, 2400, .22, .7); Glide(t + .26, Wave.Sine, 1600, 900, .35, .7); return t + .63;
        }
    }

    // A gliding tone with vibrato and a soft envelope, optionally filtered.
    private void Glide(double start, Wave wave, double from, double to, double length, double amplitude, double vibrato = 0, double depth = 0, double filter = 0)
    {
        var band = new BandPass();
        if (filter > 0) band.Tune(filter, 3);
        double phase = 0;
        for (var i = 0; i < length * Rate; i++)
        {
            var x = i / (double)Rate;
            var frequency = from * Math.Pow(Math.Max(40, to) / from, x / length) + depth * Math.Sin(2 * Math.PI * vibrato * x);
            phase += frequency / Rate;
            var gain = x < .02 ? amplitude * x / .02 : x < length * .7 ? amplitude : amplitude * Math.Pow(.001 / amplitude, (x - length * .7) / (length * .3));
            var sample = Shape(wave, phase);
            Add(start, i, (filter > 0 ? band.Next(sample) : sample) * gain);
        }
    }

    // One syllable: a buzzy tone through a resonant filter that jumps five times, plus a pure whistle.
    private void Syllable(double start, double length, double from, double to, Wave wave, double q, Func<int, double> resonance)
    {
        var band = new BandPass();
        double phase = 0;
        var part = -1;
        for (var i = 0; i < length * Rate; i++)
        {
            var x = i / (double)Rate;
            var k = Math.Min(4, (int)(x / (length / 5)));
            if (k != part) band.Tune(resonance(part = k), q);
            phase += from * Math.Pow(to / from, x / length) / Rate;
            var fade = x < .008 ? x / .008 : Math.Pow(.001, (x - .008) / Math.Max(.001, length - .008));
            Add(start, i, band.Next(Shape(wave, phase)) * .9 * fade + Math.Sin(2 * Math.PI * phase) * .35 * fade);
        }
    }

    private void Add(double start, int offset, double value)
    {
        var at = (int)(start * Rate) + offset;
        while (_mix.Count <= at) _mix.Add(0);
        _mix[at] += (float)value;
    }

    private static double Shape(Wave wave, double phase) => wave switch
    {
        Wave.Square => phase % 1 < .5 ? 1 : -1,
        Wave.Saw => 2 * (phase % 1) - 1,
        _ => Math.Sin(2 * Math.PI * phase)
    };

    private static double Random(double x)
    {
        var s = Math.Sin(x * 12.9898) * 43758.5453;
        return s - Math.Floor(s);
    }

    // Second-order band-pass filter with a 0 dB peak.
    private struct BandPass
    {
        private double _b0, _a1, _a2, _x1, _x2, _y1, _y2;

        public void Tune(double frequency, double q)
        {
            var w = 2 * Math.PI * Math.Clamp(frequency, 20, Rate * .45) / Rate;
            var alpha = Math.Sin(w) / (2 * q);
            _b0 = alpha / (1 + alpha);
            _a1 = -2 * Math.Cos(w) / (1 + alpha);
            _a2 = (1 - alpha) / (1 + alpha);
        }

        public double Next(double x)
        {
            var y = _b0 * (x - _x2) - _a1 * _y1 - _a2 * _y2;
            (_x2, _x1, _y2, _y1) = (_x1, x, _y1, y);
            return y;
        }
    }

    private static MemoryStream ToWav(float[] samples)
    {
        var stream = new MemoryStream();
        using (var w = new BinaryWriter(stream, Encoding.ASCII, leaveOpen: true))
        {
            var bytes = samples.Length * 2;
            w.Write("RIFF"u8); w.Write(36 + bytes); w.Write("WAVE"u8);
            w.Write("fmt "u8); w.Write(16); w.Write((short)1); w.Write((short)1); w.Write(Rate); w.Write(Rate * 2); w.Write((short)2); w.Write((short)16);
            w.Write("data"u8); w.Write(bytes);
            foreach (var s in samples) w.Write((short)(s * short.MaxValue));
        }
        stream.Position = 0;
        return stream;
    }
}
