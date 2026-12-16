using System.Diagnostics;
using System.Windows;
using System.Windows.Media;

namespace R2.App;

/// <summary>Deep stars and the holographic wave that follows R2's voice.</summary>
public sealed class HoloView : FrameworkElement
{
    private static readonly Color Rest = Color.FromRgb(0x6f, 0xd8, 0xff);

    private readonly Stopwatch _clock = Stopwatch.StartNew();
    private readonly Random _random = new();
    private readonly double[][] _stars;
    private float[] _voice = [];
    private double _voiceStart, _volume = 1, _swing = .05, _scale;
    private Color _target = Rest, _shown = Rest;

    public HoloView()
    {
        _stars = Enumerable.Range(0, 220).Select(_ => new[] { _random.NextDouble() * 2 - 1, _random.NextDouble() * 2 - 1, _random.NextDouble() }).ToArray();
        IsHitTestVisible = false;
        CompositionTarget.Rendering += (_, _) => InvalidateVisual();
    }

    /// <summary>False when only the wave is drawn.</summary>
    public bool Stars { get; set; } = true;

    /// <summary>False when only the stars are drawn.</summary>
    public bool Wave { get; set; } = true;

    /// <summary>Height of the middle of the wave, from the top.</summary>
    public double WaveY { get; set; } = 120;

    public void Play(float[] voice, Mood mood)
    {
        _voice = voice;
        _voiceStart = _clock.Elapsed.TotalSeconds;
        _volume = mood.Volume;
        _swing = mood.Swing;
        _target = (Color)ColorConverter.ConvertFromString(mood.Colour);
    }

    protected override void OnRender(DrawingContext dc)
    {
        double w = ActualWidth, h = ActualHeight, now = _clock.Elapsed.TotalSeconds;
        var still = !SystemParameters.ClientAreaAnimation;

        foreach (var s in Stars ? _stars : [])
        {
            if (!still && (s[2] -= .0012) <= .02) (s[2], s[0], s[1]) = (1, _random.NextDouble() * 2 - 1, _random.NextDouble() * 2 - 1);
            var k = .5 / s[2];
            double x = w / 2 + s[0] * w * k * .5, y = h / 2 + s[1] * h * k * .5;
            if (x < 0 || x > w || y < 0 || y > h) continue;
            var size = (1 - s[2]) * 2.2;
            dc.DrawRectangle(new SolidColorBrush(Color.FromArgb((byte)(Math.Min(1, (1 - s[2]) * 1.3) * 255), 200, 230, 255)), null, new Rect(x, y, size, size));
        }

        if (!Wave) return;
        var at = (int)((now - _voiceStart) * DroidVoice.Rate);
        var talking = at >= 0 && at < _voice.Length;
        _scale += ((talking ? _swing : .05) - _scale) * .09;
        var goal = talking ? _target : Rest;
        var mix = still ? 1 : .08;
        _shown = Color.FromRgb((byte)(_shown.R + (goal.R - _shown.R) * mix), (byte)(_shown.G + (goal.G - _shown.G) * mix), (byte)(_shown.B + (goal.B - _shown.B) * mix));

        for (var layer = 0; layer < 3; layer++)
        {
            var line = new StreamGeometry();
            using (var path = line.Open())
            {
                const int Points = 220;
                for (var i = 0; i <= Points; i++)
                {
                    var envelope = Math.Sin(Math.PI * i / Points);
                    var v = still ? 0 : Math.Sin(i * .09 + now * 1000 / 700 + layer) * .08;
                    if (talking) v += _voice[Math.Min(_voice.Length - 1, at + i * 9)] / Math.Max(_volume, .05);
                    // The crests stay inside the view, glow included, and taper off towards both ends: nothing is cut flat.
                    var room = Math.Max(4, h / 2 - 10);
                    var point = new Point(i / (double)Points * w, WaveY + Math.Tanh(v * _scale * 2.2) * envelope * room * (1 - layer * .25) + (layer - 1) * 3);
                    if (i == 0) path.BeginFigure(point, false, false); else path.LineTo(point, true, false);
                }
            }
            var alpha = layer == 0 ? 230 : 60;
            // A wide faint stroke under the line stands for the glow.
            dc.DrawGeometry(null, new Pen(new SolidColorBrush(Color.FromArgb((byte)(alpha / 6), _shown.R, _shown.G, _shown.B)), 10) { LineJoin = PenLineJoin.Round }, line);
            dc.DrawGeometry(null, new Pen(new SolidColorBrush(Color.FromArgb((byte)alpha, _shown.R, _shown.G, _shown.B)), 2) { LineJoin = PenLineJoin.Round }, line);
        }
    }
}
