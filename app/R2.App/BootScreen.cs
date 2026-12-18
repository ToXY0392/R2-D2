using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;

namespace R2.App;

/// <summary>The opening: the state card alone in the middle of the night, a light running along its bar, saying it connects to R2-D2.</summary>
public sealed class BootScreen : Grid
{
    private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromSeconds(3) };

    public BootScreen()
    {
        Background = new SolidColorBrush(Color.FromRgb(0x02, 0x03, 0x0A));
        Children.Add(new HoloView { Wave = false });
        Children.Add(new HoloDeck
        {
            Width = 240, Height = 126, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center,
            RenderTransformOrigin = new Point(.5, .5), RenderTransform = new ScaleTransform(1.5, 1.5), State = () => HoloDeck.Opening,
        });
        _timer.Tick += (_, _) =>
        {
            Stop();
            Done?.Invoke();
        };
        Loaded += (_, _) =>
        {
            // Windows' "show animations" setting turned off: no opening sequence.
            if (!SystemParameters.ClientAreaAnimation) Dispatcher.BeginInvoke(() => Done?.Invoke());
            else _timer.Start();
        };
    }

    /// <summary>The opening is over.</summary>
    public event Action? Done;

    public void Stop() => _timer.Stop();
}
