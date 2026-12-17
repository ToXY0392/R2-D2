using System.Diagnostics;
using System.Windows;
using System.Windows.Media;

namespace R2.App;

/// <summary>R2-D2 starting up on his own: a wheel turns at the centre, data rings spread from it, then the panels of the console light one by one.</summary>
public sealed class BootScreen : FrameworkElement
{
    private const double Length = 2.7;
    private static readonly Color Holo = Color.FromRgb(0x6F, 0xD8, 0xFF), Gold = Color.FromRgb(0xFF, 0xE0, 0x66), Night = Color.FromRgb(0x02, 0x03, 0x0A);
    private readonly Stopwatch _clock = new();

    public BootScreen() => Loaded += (_, _) =>
    {
        // Windows' "show animations" setting turned off: no start-up sequence.
        if (!SystemParameters.ClientAreaAnimation)
        {
            Dispatcher.BeginInvoke(() => Done?.Invoke());
            return;
        }
        _clock.Restart();
        CompositionTarget.Rendering += Frame;
    };

    /// <summary>The sequence is over.</summary>
    public event Action? Done;

    public void Stop() => CompositionTarget.Rendering -= Frame;

    private void Frame(object? sender, EventArgs e)
    {
        InvalidateVisual();
        if (_clock.Elapsed.TotalSeconds < Length) return;
        Stop();
        Done?.Invoke();
    }

    protected override void OnRender(DrawingContext dc)
    {
        double w = ActualWidth, h = ActualHeight, t = _clock.Elapsed.TotalSeconds;
        // The night thins out at the end, on the real interface.
        dc.DrawRectangle(Faded(Night, 1 - Step(t, 2.25, 2.7)), null, new Rect(0, 0, w, h));

        var centre = new Point(w / 2, h / 2);
        for (var i = 0; i < 4; i++)
        {
            var ring = Step(t, .15 + i * .25, 1.35 + i * .25);
            if (ring is <= 0 or >= 1) continue;
            var size = 20 + Ease(ring) * w * .5;
            var dashes = new Pen(Faded(i % 2 == 0 ? Holo : Gold, 1 - ring), 3) { DashStyle = new DashStyle([2 + i, 3], t * 12) };
            dc.DrawEllipse(null, dashes, centre, size, size);
        }

        // The wheel: two circles and three strokes turning.
        var shown = Step(t, 0, .25) * (1 - Step(t, 2.25, 2.6));
        dc.PushOpacity(shown);
        dc.DrawEllipse(Faded(Color.FromRgb(0x0A, 0x14, 0x26), 1), new Pen(Faded(Holo, 1), 2), centre, 66, 66);
        dc.DrawEllipse(null, new Pen(Faded(Gold, .8), 1.2), centre, 56, 56);
        dc.DrawEllipse(Faded(Holo, 1), null, centre, 13, 13);
        dc.PushTransform(new RotateTransform(Ease(Step(t, 0, 2.4)) * 720, centre.X, centre.Y));
        for (var i = 0; i < 3; i++)
        {
            dc.PushTransform(new RotateTransform(i * 120, centre.X, centre.Y));
            dc.DrawRectangle(Faded(Gold, 1), null, new Rect(centre.X - 6, centre.Y - 46, 12, 20));
            dc.Pop();
        }
        dc.Pop();
        dc.Pop();

        // Where the menu key, the console and the chat bar will be.
        var console = new Rect(w / 2 - 120, 14, 240, 126); // the state card
        var bar = Math.Min(760, w - 28);
        Rect[] panels = [new(14, 14, 56, 44), console, new((w - bar) / 2, h - 77, bar, 62)];
        for (var i = 0; i < panels.Length; i++)
        {
            var on = Step(t, 1.0 + i * .35, 1.25 + i * .35);
            if (on <= 0) continue;
            var panel = panels[i];
            // It flickers while it lights.
            dc.PushOpacity(on * (on < 1 && (int)(t * 30) % 2 == 0 ? .3 : 1) * (1 - Step(t, 2.35, 2.7)));
            dc.PushTransform(new TranslateTransform(panel.X, panel.Y));
            if (panel == console) HoloDeck.Frame(dc, panel.Width, panel.Height);
            else HoloFrame.Draw(dc, panel.Width, panel.Height, Math.Min(16, panel.Height / 4));
            dc.Pop();
            dc.Pop();
        }
    }

    private static double Step(double t, double from, double to) => Math.Clamp((t - from) / (to - from), 0, 1);

    private static double Ease(double x) => 1 - Math.Pow(1 - x, 3);

    private static Brush Faded(Color colour, double opacity) => new SolidColorBrush(colour) { Opacity = Math.Clamp(opacity, 0, 1) };
}
