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

    private Mood? _mood;

    public void Play(float[] voice, Mood mood)
    {
        _mood = mood;
        _wave.Play(voice, mood);
    }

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

        var preparing = state == Preparing || state == Opening;
        // Centred between the lamps and the bottom line; higher when the bar needs the room below.
        // Red is kept for his anger: while he thinks, the state stays yellow and breathes.
        if (state == "CALCUL EN COURS") dc.PushOpacity(.65 + .35 * Math.Sin(t * 5));
        // While he speaks, his mood is named next to the state, in its colour.
        if (state == "TRANSMISSION" && _mood is { } mood) WriteMood(dc, mood, w, h - 39);
        else Write(dc, state, Yellow, 17, w, preparing ? h - 50 : h - 39);
        if (state == "CALCUL EN COURS") dc.Pop();
        // The bar only shows while R2-D2 gets ready: at any other time it would look stuck.
        if (!preparing) return;
        const int Segments = 16;
        var room = (w - 48 + 3) / Segments;
        // While he gets ready, a light runs back and forth along the bar: nothing looks frozen.
        var head = (Segments - 1) * (1 - Math.Abs(t * .9 % 2 - 1));
        for (var i = 0; i < Segments; i++)
        {
            var bar = new Rect(24 + i * room, h - 24, room - 3, 16);
            dc.DrawRectangle(Faint, null, bar);
            dc.PushOpacity(Math.Max(0, 1 - Math.Abs(i - head) / 3));
            dc.DrawRectangle(Holo, null, bar);
            dc.Pop();
        }
    }

    // The state is centred on the card; the mood goes on its right.
    private void WriteMood(DrawingContext dc, Mood mood, double width, double top)
    {
        var name = mood.Name switch { "colere" => "COLÈRE", _ => mood.Name.ToUpperInvariant() };
        var state = new FormattedText("TRANSMISSION", CultureInfo.CurrentUICulture, FlowDirection.LeftToRight, Font, 17, Yellow, VisualTreeHelper.GetDpi(this).PixelsPerDip);
        var colour = new SolidColorBrush((Color)ColorConverter.ConvertFromString(mood.Colour));
        colour.Freeze();
        var tag = new FormattedText("· " + name, CultureInfo.CurrentUICulture, FlowDirection.LeftToRight, Font, 12, colour, VisualTreeHelper.GetDpi(this).PixelsPerDip);
        var left = (width - state.Width - 8 - tag.Width) / 2;
        // The pair (state and mood) is centred together.
        dc.DrawText(state, new Point(left, top));
        dc.DrawText(tag, new Point(left + state.Width + 8, top + 4));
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

/// <summary>The microphone key: a ring with the standard microphone. While R2 listens the key opens into a capsule and the voice level plays inside it as columns of lamps.</summary>
public sealed class MicCapsule : FrameworkElement
{
    public static readonly DependencyProperty ActiveProperty = DependencyProperty.Register(
        nameof(Active), typeof(bool), typeof(MicCapsule),
        new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.AffectsRender, (d, _) => ((MicCapsule)d)._since = ((MicCapsule)d)._clock.Elapsed.TotalSeconds));

    private static readonly Brush Fill = new SolidColorBrush(Color.FromArgb(0xE0, 0x02, 0x05, 0x10));

    private readonly Stopwatch _clock = Stopwatch.StartNew();
    private double _since;

    public MicCapsule()
    {
        CompositionTarget.Rendering += (_, _) =>
        {
            if (Active && IsVisible && SystemParameters.ClientAreaAnimation) InvalidateVisual();
        };
    }

    public bool Active
    {
        get => (bool)GetValue(ActiveProperty);
        set => SetValue(ActiveProperty, value);
    }

    /// <summary>Microphone level, from 0 to 1.</summary>
    public Func<double> Level { get; set; } = () => 0;

    protected override void OnRender(DrawingContext dc)
    {
        double w = ActualWidth, h = ActualHeight;
        var d = Math.Min(44, h - 4);
        if (w < d || d < 20) return;
        var t = SystemParameters.ClientAreaAnimation ? _clock.Elapsed.TotalSeconds : 0;
        var colour = Active ? Lamp.Yellow : Lamp.Blue;
        var line = new SolidColorBrush(Color.FromArgb((byte)((Active ? 1 : .7) * 255), colour.R, colour.G, colour.B));
        var pen = new Pen(line, 2) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round, LineJoin = PenLineJoin.Round };
        var ring = new Rect(1, (h - d) / 2, w - 2, d);
        dc.DrawRoundedRectangle(Fill, pen, ring, d / 2, d / 2);

        // The standard microphone, in the round end of the key.
        var centre = new Point(ring.X + d / 2, h / 2);
        dc.DrawRoundedRectangle(null, pen, new Rect(centre.X - 3.5, centre.Y - 9, 7, 12), 3.5, 3.5);
        var cradle = new StreamGeometry();
        using (var path = cradle.Open())
        {
            path.BeginFigure(new Point(centre.X - 7, centre.Y), false, false);
            path.ArcTo(new Point(centre.X + 7, centre.Y), new Size(7, 7), 0, false, SweepDirection.Counterclockwise, true, false);
            path.BeginFigure(new Point(centre.X, centre.Y + 7), false, false);
            path.LineTo(new Point(centre.X, centre.Y + 11), true, false);
            path.BeginFigure(new Point(centre.X - 4, centre.Y + 11), false, false);
            path.LineTo(new Point(centre.X + 4, centre.Y + 11), true, false);
        }
        dc.DrawGeometry(null, pen, cradle);

        // Once the key is open the voice plays inside it, fading in after the opening.
        var open = Math.Clamp((w - d - 4) / 160, 0, 1);
        var show = Math.Max(0, (open - .55) / .45) * Math.Clamp((t - _since - .3) / 1.1, 0, 1);
        if (show <= .02) return;
        var left = ring.X + d + 10;
        var columns = Math.Min(12, (int)((ring.Right - 16 - left) / 10));
        var loud = Math.Max(.25, Level());
        for (var c = 0; c < columns; c++)
        {
            var rise = loud * Math.Abs(Math.Sin(t * 5 + c * .7)) * Math.Abs(Math.Sin(t * 1.9 + c * .23)) * show;
            for (var r = 0; r < 5; r++)
            {
                var at = new Point(left + c * 10, h / 2 - 14 + r * 7);
                if (Math.Abs(r - 2) <= rise * 2.3) Lamp.Draw(dc, at, 2, Lamp.Yellow, .35 + .65 * show);
                else Lamp.Draw(dc, at, 2, Lamp.Blue, .18 * show);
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
