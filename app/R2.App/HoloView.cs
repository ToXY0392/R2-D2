using System.Diagnostics;
using System.Windows;
using System.Windows.Media;

namespace R2.App;

/// <summary>Deep stars, and the logic display of R2: small lamps that follow his voice.</summary>
public sealed class HoloView : FrameworkElement
{
    private static readonly Color Rest = Color.FromRgb(0x6f, 0xd8, 0xff);

    private readonly Stopwatch _clock = Stopwatch.StartNew();
    private readonly Random _random = new();
    private readonly double[][] _stars;
    private float[] _voice = [];
    private double _voiceStart, _volume = 1, _shuffled;
    private const int Columns = 19, Rows = 5;
    // One brightness per lamp.
    private readonly double[] _lamps = new double[Columns * Rows];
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

    /// <summary>True while R2 thinks: the lamps change much faster.</summary>
    public bool Thinking { get; set; }

    public void Play(float[] voice, Mood mood)
    {
        _voice = voice;
        _voiceStart = _clock.Elapsed.TotalSeconds;
        _volume = mood.Volume;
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
        var goal = talking ? _target : Rest;
        var mix = still ? 1 : .15;
        _shown = Color.FromRgb((byte)(_shown.R + (goal.R - _shown.R) * mix), (byte)(_shown.G + (goal.G - _shown.G) * mix), (byte)(_shown.B + (goal.B - _shown.B) * mix));

        // The lamps jump from one pattern to the next, never smoothly: an old machine at work.
        if (now - _shuffled > (talking ? .09 : Thinking ? .07 : .45) && (!still || talking || _shuffled == 0))
        {
            _shuffled = now;
            for (var i = 0; i < _lamps.Length; i++)
                if (talking || Thinking || _random.NextDouble() < .3) _lamps[i] = _random.NextDouble();
        }

        var cell = Math.Min((w - 8) / Columns, (h - 8) / Rows);
        dc.DrawRectangle(Shade(Color.FromRgb(0x02, 0x05, 0x0C), 1), new Pen(Shade(Rest, .35), 1), new Rect(.5, .5, w - 1, h - 1));

        // A glowing outline around the lamps, in the colour of his mood.
        var edge = new Rect(1, 1, w - 2, h - 2);
        foreach (var (width, light) in new[] { (14.0, .07), (9.0, .13), (5.0, .25), (2.0, 1.0) })
            dc.DrawRectangle(null, new Pen(Shade(_shown, light), width), edge);
        double x0 = (w - Columns * cell) / 2, y0 = (h - Rows * cell) / 2;
        for (var column = 0; column < Columns; column++)
        {
            // While he beeps, each column rises from the middle row with its own slice of the sound.
            var loud = 0.0;
            if (talking)
            {
                var from = Math.Min(_voice.Length - 1, at + column * 110);
                for (var k = from; k < Math.Min(_voice.Length, from + 220); k += 4) loud = Math.Max(loud, Math.Abs(_voice[k]));
                loud = Math.Min(1, loud / Math.Max(_volume, .05));
            }
            for (var row = 0; row < Rows; row++)
            {
                var lamp = _lamps[column * Rows + row];
                var reached = talking && Math.Abs(row - Rows / 2) <= loud * (Rows / 2) * (.6 + lamp * .8);
                // At rest most lamps are dim, some blue, a few white, like the front of his dome.
                var colour = talking ? _shown : lamp > .86 ? Color.FromRgb(0xEE, 0xF7, 0xFF) : Rest;
                var light = reached ? 1 : talking ? .1 : lamp > (Thinking ? .45 : .6) ? .35 + lamp * .65 : .1;
                var centre = new Point(x0 + (column + .5) * cell, y0 + (row + .5) * cell);
                if (light > .5) dc.DrawEllipse(Shade(colour, light * .25), null, centre, cell * .62, cell * .62);
                dc.DrawEllipse(Shade(colour, light), null, centre, cell * .34, cell * .34);
            }
        }
    }

    private static SolidColorBrush Shade(Color colour, double opacity) => new(Color.FromArgb((byte)(Math.Clamp(opacity, 0, 1) * 255), colour.R, colour.G, colour.B));
}
