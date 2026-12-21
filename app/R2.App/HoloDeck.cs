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

    private readonly HoloView _wave = new() { Stars = false, Margin = new Thickness(11, 11, 11, 52) };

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

    /// <summary>The colour of the outline around the lamps.</summary>
    public Color Colour => _wave.Colour;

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
        // At rest the lamps say it all, as in the mockup.
        if (state == "TRANSMISSION" && _mood is { } mood) WriteMood(dc, mood, w, h - 50);
        else if (state != "EN ATTENTE") Write(dc, state, Yellow, 17, w, h - 50);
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

/// <summary>The card: a dark pane with a thin blue line, like the copy and trash cards.</summary>
public sealed class HoloFrame : Decorator
{
    internal static readonly Brush Card = Frozen("#E0020510");
    internal static readonly Pen Line = new(Frozen("#486FD8FF"), 1), LitLine = new(Frozen("#CC6FD8FF"), 1);

    protected override void OnRender(DrawingContext dc)
    {
        if (ActualWidth > 8 && ActualHeight > 8) dc.DrawRectangle(Card, Line, new Rect(.5, .5, ActualWidth - 1, ActualHeight - 1));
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

/// <summary>The outline of a word button: the card line, at any width.</summary>
public sealed class HoloKey : Decorator
{
    public static readonly DependencyProperty LitProperty = DependencyProperty.Register(
        nameof(Lit), typeof(bool), typeof(HoloKey), new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.AffectsRender));

    /// <summary>True under the pointer or the keyboard: the line brightens.</summary>
    public bool Lit
    {
        get => (bool)GetValue(LitProperty);
        set => SetValue(LitProperty, value);
    }

    protected override void OnRender(DrawingContext dc)
    {
        double w = ActualWidth, h = ActualHeight;
        if (w < 24 || h < 20) return;
        dc.DrawRectangle(Lit ? Hover : HoloFrame.Card, null, new Rect(.5, .5, w - 1, h - 1));
        GlowFrame.Draw(dc, w, h);
    }

    private static readonly Brush Hover = new SolidColorBrush(Color.FromRgb(0x0F, 0x1C, 0x33));
}

/// <summary>The glowing outline of the buttons: the one around R2's lamps, in the same colour at every moment.</summary>
public sealed class GlowFrame : FrameworkElement
{
    /// <summary>Shared by every button: changing its colour repaints them all.</summary>
    public static readonly SolidColorBrush Colour = new(Color.FromRgb(0x6F, 0xD8, 0xFF));

    protected override void OnRender(DrawingContext dc) => Draw(dc, ActualWidth, ActualHeight);

    internal static void Draw(DrawingContext dc, double width, double height)
    {
        if (width < 8 || height < 8) return;
        var edge = new Rect(.75, .75, width - 1.5, height - 1.5);
        foreach (var (thickness, light) in new[] { (7.0, .07), (4.5, .13), (3.0, .25), (1.5, 1.0) })
        {
            dc.PushOpacity(light);
            dc.DrawRectangle(null, new Pen(Colour, thickness), edge);
            dc.Pop();
        }
    }
}
