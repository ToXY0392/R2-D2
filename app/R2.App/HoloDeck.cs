using System.Diagnostics;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace R2.App;

/// <summary>The card that says what R2-D2 is doing: his logic displays following his voice in the colour of his mood, the state, and the microphone level.</summary>
public sealed class HoloDeck : Grid
{
    private static readonly Typeface Font = new(new FontFamily("Bahnschrift"), FontStyles.Normal, FontWeights.SemiBold, FontStretches.Normal);
    private static readonly Brush Holo = Frozen("#6FD8FF"), Faint = Frozen("#336FD8FF"), Yellow = Frozen("#FFE066");

    private readonly Stopwatch _clock = Stopwatch.StartNew();

    private readonly HoloView _wave = new() { Stars = false, Margin = new Thickness(11, 11, 11, 52), ClipToBounds = true };

    public HoloDeck()
    {
        Children.Add(_wave);
        CompositionTarget.Rendering += (_, _) => InvalidateVisual();
    }

    /// <summary>What R2-D2 is doing, asked at each frame.</summary>
    public Func<string> State { get; set; } = () => "EN ATTENTE";

    /// <summary>Microphone level, from 0 to 1.</summary>
    public double Level { get; set; }

    public void Play(float[] voice, Mood mood) => _wave.Play(voice, mood);

    public const string Preparing = "MISE EN ROUTE";

    /// <summary>Shown alone in the middle of the screen when the application opens.</summary>
    public const string Opening = "CONNEXION À R2-D2";

    protected override void OnRender(DrawingContext dc)
    {
        double w = ActualWidth, h = ActualHeight;
        if (w < 60 || h < 60) return;
        var still = !SystemParameters.ClientAreaAnimation;
        var t = still ? 0 : _clock.Elapsed.TotalSeconds;

        var state = State();
        _wave.Thinking = state == "CALCUL EN COURS";
        // The logic displays show the activity: the state itself only pulses when he thinks.

        var listening = state == "RÉCEPTION";
        var preparing = state == Preparing || state == Opening;
        // Centred between the lamps and the bottom line; higher when the bar needs the room below.
        // Red is kept for his anger: while he thinks, the state stays yellow and breathes.
        if (state == "CALCUL EN COURS") dc.PushOpacity(.65 + .35 * Math.Sin(t * 5));
        Write(dc, state, Yellow, 17, w, listening || preparing ? h - 50 : h - 39);
        if (state == "CALCUL EN COURS") dc.Pop();
        // The bar only shows while R2-D2 listens or gets ready: at any other time it would look stuck.
        if (!listening && !preparing) return;
        const int Segments = 16;
        var room = (w - 48 + 3) / Segments;
        // While he gets ready, a light runs back and forth along the bar: nothing looks frozen.
        var head = (Segments - 1) * (1 - Math.Abs(t * .9 % 2 - 1));
        for (var i = 0; i < Segments; i++)
        {
            var bar = new Rect(24 + i * room, h - 24, room - 3, 16);
            dc.DrawRectangle(listening && i < Level * Segments ? Holo : Faint, null, bar);
            if (!preparing) continue;
            dc.PushOpacity(Math.Max(0, 1 - Math.Abs(i - head) / 3));
            dc.DrawRectangle(Holo, null, bar);
            dc.Pop();
        }
    }

    // Centred on the card.
    private void Write(DrawingContext dc, string text, Brush brush, double size, double width, double top)
    {
        var line = new FormattedText(text, CultureInfo.CurrentUICulture, FlowDirection.LeftToRight, Font, size, brush, VisualTreeHelper.GetDpi(this).PixelsPerDip);
        dc.DrawText(line, new Point((width - line.Width) / 2, top));
    }

    private static Brush Frozen(string colour)
    {
        var brush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(colour));
        brush.Freeze();
        return brush;
    }
}

/// <summary>The holographic panel: cut corners, a blue line doubled by a yellow one.</summary>
public sealed class HoloFrame : Decorator
{
    private static readonly Brush Glass = Frozen("#CC060C18");
    private static readonly Pen Outer = new(Frozen("#6FD8FF"), 1.5), Inner = new(Frozen("#CCFFE066"), 1.2);

    public static void Draw(DrawingContext dc, double w, double h, double cut)
    {
        dc.DrawGeometry(Glass, Outer, Panel(1, 1, w - 2, h - 2, cut));
        dc.DrawGeometry(null, Inner, Panel(5, 5, w - 10, h - 10, cut - 3));
    }

    protected override void OnRender(DrawingContext dc)
    {
        if (ActualWidth > 40 && ActualHeight > 30) Draw(dc, ActualWidth, ActualHeight, 16);
    }

    // A rectangle with its corners cut.
    internal static StreamGeometry Panel(double x, double y, double w, double h, double cut)
    {
        var shape = new StreamGeometry();
        using (var path = shape.Open())
        {
            path.BeginFigure(new Point(x + cut, y), true, true);
            path.PolyLineTo([new(x + w - cut, y), new(x + w, y + cut), new(x + w, y + h - cut), new(x + w - cut, y + h),
                new(x + cut, y + h), new(x, y + h - cut), new(x, y + cut)], true, false);
        }
        return shape;
    }

    private static Brush Frozen(string colour)
    {
        var brush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(colour));
        brush.Freeze();
        return brush;
    }
}

/// <summary>A plate with the top left and bottom right corners cut: the answer keys of a question.</summary>
public sealed class Plate : Decorator
{
    public static readonly DependencyProperty FillProperty = DependencyProperty.Register(
        nameof(Fill), typeof(Brush), typeof(Plate), new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty StrokeProperty = DependencyProperty.Register(
        nameof(Stroke), typeof(Brush), typeof(Plate), new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));

    public Brush? Fill
    {
        get => (Brush?)GetValue(FillProperty);
        set => SetValue(FillProperty, value);
    }

    public Brush? Stroke
    {
        get => (Brush?)GetValue(StrokeProperty);
        set => SetValue(StrokeProperty, value);
    }

    protected override void OnRender(DrawingContext dc)
    {
        double w = ActualWidth, h = ActualHeight;
        if (w < 20 || h < 20) return;
        double cut = Math.Min(13, h * .28);
        const double edge = .75;
        var shape = new StreamGeometry();
        using (var path = shape.Open())
        {
            path.BeginFigure(new Point(cut, edge), true, true);
            path.PolyLineTo([new(w - edge, edge), new(w - edge, h - cut), new(w - cut, h - edge), new(edge, h - edge), new(edge, cut)], true, false);
        }
        shape.Freeze();
        dc.DrawGeometry(Fill, new Pen(Stroke, 1.5), shape);
    }
}

/// <summary>Round lamps, as on the state card: the chat bar is drawn with them.</summary>
internal static class Lamp
{
    public static readonly Color Blue = Color.FromRgb(0x6F, 0xD8, 0xFF), Yellow = Color.FromRgb(0xFF, 0xE0, 0x66), White = Color.FromRgb(0xEE, 0xF7, 0xFF);

    public static void Draw(DrawingContext dc, Point at, double radius, Color colour, double opacity, bool glow = false)
    {
        opacity = Math.Clamp(opacity, 0, 1);
        if (glow)
        {
            dc.DrawEllipse(Paint(colour, opacity * .14), null, at, radius * 2.4, radius * 2.4);
            dc.DrawEllipse(Paint(colour, opacity * .22), null, at, radius * 1.6, radius * 1.6);
        }
        dc.DrawEllipse(Paint(colour, opacity), null, at, radius, radius);
    }

    private static SolidColorBrush Paint(Color colour, double opacity)
    {
        var brush = new SolidColorBrush(Color.FromArgb((byte)(opacity * 255), colour.R, colour.G, colour.B));
        brush.Freeze();
        return brush;
    }
}

/// <summary>The cockpit of the chat bar: a radar sweep, targeting brackets at the corners, link lamps, the text locked in brackets while he types, yellow lamps around the caret, and a comet of lamps when the message is sent.</summary>
public sealed class CaretLamps : FrameworkElement
{
    private readonly Stopwatch _clock = Stopwatch.StartNew();
    private double _x, _flashAt = -9, _sentAt = -9;

    public CaretLamps() => CompositionTarget.Rendering += (_, _) =>
    {
        if (IsVisible && SystemParameters.ClientAreaAnimation) InvalidateVisual();
    };

    /// <summary>The microphone is open.</summary>
    public bool Listening { get; set; }

    /// <summary>There is text to send.</summary>
    public bool Typing { get; set; }

    /// <summary>Where the text starts, in the coordinates of this element.</summary>
    public double TextLeft { get; set; } = 90;

    public void Typed(double x) { _x = x; _flashAt = _clock.Elapsed.TotalSeconds; }

    public void Sent() => _sentAt = _clock.Elapsed.TotalSeconds;

    private void Label(DrawingContext dc, string text, Point at, Color colour, double opacity, bool right = false)
    {
        var formatted = new FormattedText(text, System.Globalization.CultureInfo.CurrentUICulture, FlowDirection.LeftToRight,
            new Typeface(new FontFamily("Segoe UI"), FontStyles.Normal, FontWeights.SemiBold, FontStretches.Normal), 9.5,
            new SolidColorBrush(Color.FromArgb((byte)(Math.Clamp(opacity, 0, 1) * 255), colour.R, colour.G, colour.B)), VisualTreeHelper.GetDpi(this).PixelsPerDip);
        dc.DrawText(formatted, new Point(right ? at.X - formatted.Width : at.X, at.Y - formatted.Height / 2));
    }

    protected override void OnRender(DrawingContext dc)
    {
        if (!SystemParameters.ClientAreaAnimation) return;
        double w = ActualWidth, h = ActualHeight, now = _clock.Elapsed.TotalSeconds;
        var sent = now - _sentAt;
        var flash = Math.Max(0, 1 - (now - _flashAt) * 2.6);

        // Radar sweep.
        var sweep = now * 170 % (w + 260) - 130;
        var fade = new LinearGradientBrush(Color.FromArgb(0, 0x6F, 0xD8, 0xFF), Color.FromArgb(28, 0x6F, 0xD8, 0xFF), 0);
        fade.Freeze();
        dc.DrawRectangle(fade, null, new Rect(sweep - 70, 1, 70, h - 2));

        // Lamps around the caret, comet when sent.
        for (var x = 10.0; x < w; x += 12)
            for (var y = 22.0; y < h - 12; y += 12)
            {
                var alpha = flash > 0 ? Math.Max(0, 1 - Math.Abs(x - _x) / 46) * (.25 + .65 * flash) : 0;
                if (sent < .9)
                {
                    var behind = 80 + (w - 160) * sent / .9 - x;
                    if (behind >= 0 && behind < 120) alpha = Math.Max(alpha, 1 - behind / 120);
                }
                if (alpha > .02) Lamp.Draw(dc, new Point(x, y), 1.9, Lamp.Yellow, alpha);
            }

        // Targeting brackets: blue at rest, yellow while he listens, types or sends.
        var hot = Listening || Typing || sent < .5;
        var pen = new Pen(new SolidColorBrush(hot ? Color.FromArgb(240, 0xFF, 0xE0, 0x66) : Color.FromArgb(180, 0x6F, 0xD8, 0xFF)), 1.6);
        foreach (var (cx, cy, sx, sy) in new[] { (3.0, 3.0, 1, 1), (w - 3, 3.0, -1, 1), (3.0, h - 3, 1, -1), (w - 3, h - 3, -1, -1) })
        {
            var corner = new StreamGeometry();
            using (var g = corner.Open())
            {
                g.BeginFigure(new Point(cx, cy + sy * 14), false, false);
                g.LineTo(new Point(cx, cy), true, false);
                g.LineTo(new Point(cx + sx * 14, cy), true, false);
            }
            dc.DrawGeometry(null, pen, corner);
        }

        // Status lamp and word.
        Lamp.Draw(dc, new Point(96, 11), 2.2, Listening ? Lamp.Yellow : Lamp.Blue, Listening ? 1 : .3, Listening);
        Label(dc, "MICRO", new Point(104, 11), Listening ? Lamp.Yellow : Lamp.Blue, Listening ? .9 : .35);
        Label(dc, Listening ? "ÉCOUTE" : Typing ? "PRÊT" : "VEILLE", new Point(w - 14, h - 11), Lamp.Blue, .4, true);

        // Sights round the microphone while he listens.
        if (Listening)
        {
            var sights = new Pen(new SolidColorBrush(Color.FromArgb(230, 0xFF, 0xE0, 0x66)), 1.6);
            var centre = new Point(36, h / 2);
            for (var k = 0; k < 2; k++)
            {
                var from = now * 2 + k * Math.PI;
                var arc = new StreamGeometry();
                using (var g = arc.Open())
                {
                    g.BeginFigure(new Point(centre.X + Math.Cos(from) * 32, centre.Y + Math.Sin(from) * 32), false, false);
                    g.ArcTo(new Point(centre.X + Math.Cos(from + 1.1) * 32, centre.Y + Math.Sin(from + 1.1) * 32), new Size(32, 32), 0, false, SweepDirection.Clockwise, true, false);
                }
                dc.DrawGeometry(null, sights, arc);
            }
        }

        // The text locked in brackets; they turn white when it is sent.
        if (Typing || sent < .5)
        {
            double x0 = TextLeft - 4, x1 = Math.Max(_x, TextLeft) + 12, y0 = h / 2 - 12, y1 = h / 2 + 12;
            var lockBrush = sent < .5 ? Color.FromArgb((byte)(255 * (1 - sent * 2)), 0xEE, 0xF7, 0xFF) : Color.FromArgb(215, 0xFF, 0xE0, 0x66);
            var lockPen = new Pen(new SolidColorBrush(lockBrush), 1.4);
            var frame = new StreamGeometry();
            using (var g = frame.Open())
            {
                g.BeginFigure(new Point(x0 + 6, y0), false, false); g.LineTo(new Point(x0, y0), true, false); g.LineTo(new Point(x0, y1), true, false); g.LineTo(new Point(x0 + 6, y1), true, false);
                g.BeginFigure(new Point(x1 - 6, y0), false, false); g.LineTo(new Point(x1, y0), true, false); g.LineTo(new Point(x1, y1), true, false); g.LineTo(new Point(x1 - 6, y1), true, false);
            }
            dc.DrawGeometry(null, lockPen, frame);
        }
    }
}

/// <summary>The back of the chat bar: a grid of lamps that shimmer like the state card, the outer rows brighter so they frame the bar.</summary>
public sealed class LampField : FrameworkElement
{
    private readonly Stopwatch _clock = Stopwatch.StartNew();
    private readonly Random _dice = new();
    private double[] _state = [];
    private double _shuffled;

    public LampField() => CompositionTarget.Rendering += (_, _) =>
    {
        if (IsVisible && SystemParameters.ClientAreaAnimation) InvalidateVisual();
    };

    protected override void OnRender(DrawingContext dc)
    {
        int columns = (int)((ActualWidth - 10) / 12) + 1, rows = (int)((ActualHeight - 10) / 12) + 1;
        var now = _clock.Elapsed.TotalSeconds;
        if (_state.Length != columns * rows) _state = new double[columns * rows];
        if (now - _shuffled > .45)
        {
            _shuffled = now;
            for (var i = 0; i < _state.Length; i++)
                if (_dice.NextDouble() < .22) _state[i] = _dice.NextDouble();
        }
        for (var c = 0; c < columns; c++)
            for (var r = 0; r < rows; r++)
            {
                var edge = r == 0 || r == rows - 1 || c == 0 || c == columns - 1;
                var s = _state[c * rows + r];
                var colour = Lamp.Blue;
                var alpha = edge ? .30 : .09;
                if (s > .86) { colour = Lamp.White; alpha = edge ? .75 : .55; }
                else if (s > .62) alpha = edge ? .6 : .34;
                Lamp.Draw(dc, new Point(10 + c * 12, 10 + r * 12), edge ? 1.9 : 1.6, colour, alpha);
            }
    }
}

/// <summary>The microphone: a big lamp ringed by twelve small ones. While he listens the big one breathes in yellow and a light runs round the ring.</summary>
public sealed class MicLamp : FrameworkElement
{
    public static readonly DependencyProperty ActiveProperty = DependencyProperty.Register(
        nameof(Active), typeof(bool), typeof(MicLamp), new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.AffectsRender));

    private readonly Stopwatch _clock = Stopwatch.StartNew();

    public MicLamp() => CompositionTarget.Rendering += (_, _) =>
    {
        if (Active && IsVisible) InvalidateVisual();
    };

    public bool Active
    {
        get => (bool)GetValue(ActiveProperty);
        set => SetValue(ActiveProperty, value);
    }

    protected override void OnRender(DrawingContext dc)
    {
        var still = !SystemParameters.ClientAreaAnimation;
        var t = still ? 0 : _clock.Elapsed.TotalSeconds;
        var centre = new Point(ActualWidth / 2, ActualHeight / 2);
        var reach = Math.Min(ActualWidth, ActualHeight) / 2 - 5;
        for (var i = 0; i < 12; i++)
        {
            var angle = i / 12.0 * Math.PI * 2 - Math.PI / 2;
            var at = new Point(centre.X + Math.Cos(angle) * reach, centre.Y + Math.Sin(angle) * reach);
            if (!Active) Lamp.Draw(dc, at, 2.6, Lamp.Blue, .5);
            else
            {
                var behind = ((t * 3 % 12 - i) % 12 + 12) % 12;
                Lamp.Draw(dc, at, 2.6, Lamp.Yellow, Math.Max(.15, 1 - behind / 6), true);
            }
        }
        var inner = reach * .6;
        for (var i = 0; i < 8; i++)
        {
            var angle = -i / 8.0 * Math.PI * 2 - Math.PI / 2;
            var at = new Point(centre.X + Math.Cos(angle) * inner, centre.Y + Math.Sin(angle) * inner);
            if (!Active) Lamp.Draw(dc, at, 2, Lamp.Blue, .38);
            else Lamp.Draw(dc, at, 2, Lamp.Yellow, Math.Max(.12, 1 - ((t * 2.4 % 8 - i) % 8 + 8) % 8 / 4), true);
        }
        if (Active)
        {
            var breath = .65 + .35 * Math.Sin(t * 5);
            Lamp.Draw(dc, centre, 7, Lamp.Yellow, .6 + .4 * breath, true);
        }
        else
        {
            Lamp.Draw(dc, centre, 7, Lamp.Blue, .9);
            Lamp.Draw(dc, new Point(centre.X - 2.5, centre.Y - 2.5), 2.6, Lamp.White, .7);
        }
    }
}

/// <summary>The send key: an arrow of lamps, dim while there is nothing to send, yellow once there is.</summary>
public sealed class ArrowLamp : FrameworkElement
{
    private static readonly string[] Pattern = ["...#....", "....#...", "#######.", "....#...", "...#...."];

    public static readonly DependencyProperty ReadyProperty = DependencyProperty.Register(
        nameof(Ready), typeof(bool), typeof(ArrowLamp), new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.AffectsRender));

    public bool Ready
    {
        get => (bool)GetValue(ReadyProperty);
        set => SetValue(ReadyProperty, value);
    }

    private readonly Stopwatch _clock = Stopwatch.StartNew();

    public ArrowLamp() => CompositionTarget.Rendering += (_, _) =>
    {
        if (Ready && IsVisible && SystemParameters.ClientAreaAnimation) InvalidateVisual();
    };

    protected override void OnRender(DrawingContext dc)
    {
        double x0 = (ActualWidth - 7 * 10) / 2, y0 = (ActualHeight - 4 * 10) / 2;
        if (Ready) Lamp.Draw(dc, new Point(ActualWidth / 2, ActualHeight / 2), 20, Lamp.Yellow, .35 + .25 * Math.Sin(_clock.Elapsed.TotalSeconds * 4));
        for (var row = 0; row < Pattern.Length; row++)
            for (var column = 0; column < Pattern[row].Length; column++)
                if (Pattern[row][column] == '#')
                    Lamp.Draw(dc, new Point(x0 + column * 10, y0 + row * 10), 3, Ready ? Lamp.Yellow : Lamp.Blue, Ready ? 1 : .3, Ready);
    }
}

/// <summary>The meter of the voice in the chat bar: columns of lamps that rise from the middle row with the sound level, like the state card when he speaks.</summary>
public sealed class BarWave : FrameworkElement
{
    private readonly Stopwatch _clock = Stopwatch.StartNew();

    public BarWave() => CompositionTarget.Rendering += (_, _) =>
    {
        if (IsVisible) InvalidateVisual();
    };

    /// <summary>Microphone level, from 0 to 1.</summary>
    public Func<double> Level { get; set; } = () => 0;

    protected override void OnRender(DrawingContext dc)
    {
        var still = !SystemParameters.ClientAreaAnimation;
        var t = still ? 0 : _clock.Elapsed.TotalSeconds;
        var loud = Math.Max(.25, Level());
        var columns = Math.Max(4, (int)(ActualWidth / 11.5));
        var top = (ActualHeight - 6 * 7.4) / 2;
        for (var column = 0; column < columns; column++)
        {
            var rise = loud * Math.Abs(Math.Sin(t * 5 + column * .7)) * Math.Abs(Math.Sin(t * 1.9 + column * .23));
            for (var row = 0; row < 7; row++)
            {
                var at = new Point(3 + column * 11.5, top + row * 7.4);
                if (Math.Abs(row - 3) <= rise * 3.4) Lamp.Draw(dc, at, 2.4, Lamp.Yellow, 1, true);
                else Lamp.Draw(dc, at, 2.4, Lamp.Blue, .18);
            }
        }
    }
}

/// <summary>The outline of a word button: the same cut corners and double line, at any width.</summary>
public sealed class HoloKey : Decorator
{
    public static readonly DependencyProperty LitProperty = DependencyProperty.Register(
        nameof(Lit), typeof(bool), typeof(HoloKey), new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.AffectsRender));

    /// <summary>True under the pointer or the keyboard: the outer line turns yellow.</summary>
    public bool Lit
    {
        get => (bool)GetValue(LitProperty);
        set => SetValue(LitProperty, value);
    }

    protected override void OnRender(DrawingContext dc)
    {
        double w = ActualWidth, h = ActualHeight;
        if (w < 24 || h < 20) return;
        var fill = (Brush)FindResource("Night");
        dc.DrawGeometry(fill, new Pen((Brush)FindResource(Lit ? "Yellow" : "Holo"), 1.4), HoloFrame.Panel(1, 1, w - 2, h - 2, 9));
        dc.DrawGeometry(null, new Pen((Brush)FindResource("Yellow"), .8), HoloFrame.Panel(4, 4, w - 8, h - 8, 7));
    }
}
