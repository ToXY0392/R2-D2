using System.Diagnostics;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace R2.App;

/// <summary>The bridge console that holds R2-D2's wave: cut corners, lights, what he is doing, microphone level.</summary>
public sealed class HoloDeck : Grid
{
    private static readonly Typeface Font = new(new FontFamily("Bahnschrift"), FontStyles.Normal, FontWeights.SemiBold, FontStretches.Normal);
    private static readonly Brush Holo = Frozen("#6FD8FF"), Faint = Frozen("#336FD8FF"), Yellow = Frozen("#FFE066"), Off = Frozen("#33FFE066");

    private readonly Stopwatch _clock = Stopwatch.StartNew();
    private readonly HoloView _wave = new() { Stars = false, Margin = new Thickness(6, 38, 6, 46), ClipToBounds = true };

    public HoloDeck()
    {
        Children.Add(_wave);
        _wave.SizeChanged += (_, e) => _wave.WaveY = e.NewSize.Height / 2;
        CompositionTarget.Rendering += (_, _) => InvalidateVisual();
    }

    /// <summary>What R2-D2 is doing, asked at each frame.</summary>
    public Func<string> State { get; set; } = () => "EN VEILLE";

    /// <summary>Microphone level, from 0 to 1.</summary>
    public double Level { get; set; }

    public void Play(float[] voice, Mood mood) => _wave.Play(voice, mood);

    protected override void OnRender(DrawingContext dc)
    {
        double w = ActualWidth, h = ActualHeight;
        if (w < 60 || h < 60) return;
        var still = !SystemParameters.ClientAreaAnimation;

        const double Cut = 22;
        HoloFrame.Draw(dc, w, h, Cut);

        Write(dc, "R2-D2", Holo, 16, new Point(Cut + 2, 13));
        var blink = still ? 0 : (int)(_clock.Elapsed.TotalSeconds * 1.5) % 3;
        for (var i = 0; i < 3; i++) dc.DrawEllipse(i == blink ? Yellow : Off, null, new Point(w - Cut - 4 - i * 14, 22), 3.5, 3.5);

        // The microphone meter only shows while R2-D2 listens: at any other time it would look like a stuck loading bar.
        var state = State();
        var listening = state == "RÉCEPTION";
        var preparing = state == Preparing;
        Write(dc, state, Yellow, 13, new Point(24, h - (listening || preparing ? 56 : 40)));
        if (!listening && !preparing) return;
        const int Segments = 16;
        var room = (w - 48 + 3) / Segments;
        // While R2-D2 gets ready, a light runs back and forth along the bar and his wheel turns: nothing looks frozen.
        var t = still ? 0 : _clock.Elapsed.TotalSeconds;
        var head = (Segments - 1) * (1 - Math.Abs(t * .9 % 2 - 1));
        for (var i = 0; i < Segments; i++)
        {
            var bar = new Rect(24 + i * room, h - 30, room - 3, 5);
            dc.DrawRectangle(listening && i < Level * Segments ? Holo : Faint, null, bar);
            if (!preparing) continue;
            dc.PushOpacity(Math.Max(0, 1 - Math.Abs(i - head) / 3));
            dc.DrawRectangle(Holo, null, bar);
            dc.Pop();
        }
        if (preparing) Wheel(dc, new Point(w - 46, h - 50), 13, t * 200);
    }

    public const string Preparing = "MISE EN ROUTE";

    private static void Wheel(DrawingContext dc, Point centre, double radius, double angle)
    {
        dc.DrawEllipse(null, new Pen(Holo, 1.6), centre, radius, radius);
        var stroke = new Pen(Yellow, 2.2) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round };
        for (var i = 0; i < 3; i++)
        {
            var a = (angle + i * 120) * Math.PI / 180;
            var (x, y) = (Math.Cos(a), Math.Sin(a));
            dc.DrawLine(stroke, new Point(centre.X + x * radius * .25, centre.Y + y * radius * .25), new Point(centre.X + x * radius * .72, centre.Y + y * radius * .72));
        }
    }

    private void Write(DrawingContext dc, string text, Brush brush, double size, Point at) =>
        dc.DrawText(new FormattedText(text, CultureInfo.CurrentUICulture, FlowDirection.LeftToRight, Font, size, brush, VisualTreeHelper.GetDpi(this).PixelsPerDip), at);

    private static Brush Frozen(string colour)
    {
        var brush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(colour));
        brush.Freeze();
        return brush;
    }
}

/// <summary>The holographic panel: cut corners, a blue line doubled by a yellow one, scanlines.</summary>
public sealed class HoloFrame : Decorator
{
    private static readonly Brush Glass = Frozen("#CC060C18"), Scan = Frozen("#0A6FD8FF");
    private static readonly Pen Outer = new(Frozen("#6FD8FF"), 1.5), Inner = new(Frozen("#CCFFE066"), 1.2);

    public static void Draw(DrawingContext dc, double w, double h, double cut)
    {
        dc.DrawGeometry(Glass, Outer, Panel(1, 1, w - 2, h - 2, cut));
        dc.DrawGeometry(null, Inner, Panel(5, 5, w - 10, h - 10, cut - 3));
        for (var y = 9.0; y < h - 8; y += 4) dc.DrawRectangle(Scan, null, new Rect(8, y, w - 16, 1));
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
