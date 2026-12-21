using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;

namespace R2.App;

/// <summary>The card of the player: its glowing outline takes, on each side, the colour of that side of the cover, and beats with the music.</summary>
public sealed class Ambilight : Grid
{
    private const int Size = 8;

    // Left, top, right, bottom.
    private readonly GradientStop[] _edge = new GradientStop[4];
    private readonly List<Border> _glow = [];
    private double _average, _loudest, _beat;

    public Ambilight()
    {
        IsHitTestVisible = false;
        var line = new LinearGradientBrush { StartPoint = new Point(0, 0), EndPoint = new Point(1, 1) };
        for (var i = 0; i < 4; i++) line.GradientStops.Add(_edge[i] = new GradientStop(Colors.Transparent, i / 3.0));
        // The same glow as around R2's lamps: wider and fainter lines around a sharp one.
        foreach (var width in Widths)
        {
            var layer = new Border { BorderBrush = line, BorderThickness = new Thickness(width), Margin = new Thickness(-width / 2) };
            _glow.Add(layer);
            Children.Add(layer);
        }
        var card = new Border { BorderBrush = line, BorderThickness = new Thickness(2) };
        card.SetResourceReference(Border.BackgroundProperty, "Night");
        Children.Insert(0, card);
        Shine(.3);
    }

    private static readonly double[] Widths = [14, 9, 5.5, 3.5];

    /// <summary>Follows the sound, given at each frame: a jump above the recent level is a beat.</summary>
    public void Hear(double peak, double seconds)
    {
        _loudest = Math.Max(peak, Math.Max(.05, _loudest - seconds * .05));
        var onset = Math.Max(0, peak - _average) / _loudest;
        _average += (peak - _average) * Math.Min(1, seconds * 4);
        // Up at once, down softly.
        _beat = Math.Max(Math.Min(1, onset * 3), _beat - seconds * 3.5);
        Shine(SystemParameters.ClientAreaAnimation ? .25 * peak / _loudest + .75 * _beat : .3);
    }

    private void Shine(double level)
    {
        double[] rest = [0, .03, .1, .22], full = [.16, .3, .5, .75];
        for (var i = 0; i < _glow.Count; i++) _glow[i].Opacity = rest[i] + (full[i] - rest[i]) * level;
    }

    /// <summary>Takes the colours of a picture; without one, the light goes out.</summary>
    public void Show(byte[]? picture)
    {
        var sides = Sides(picture);
        var time = TimeSpan.FromMilliseconds(SystemParameters.ClientAreaAnimation ? 900 : 0);
        for (var i = 0; i < 4; i++)
        {
            var colour = sides?[i] ?? Colors.Transparent;
            _edge[i].BeginAnimation(GradientStop.ColorProperty, new ColorAnimation(colour, time));
        }
    }

    private static Color[]? Sides(byte[]? picture)
    {
        if (picture is null) return null;
        var pixels = new byte[Size * Size * 4];
        try
        {
            var small = new BitmapImage();
            small.BeginInit();
            small.StreamSource = new MemoryStream(picture);
            small.DecodePixelWidth = small.DecodePixelHeight = Size;
            small.CacheOption = BitmapCacheOption.OnLoad;
            small.EndInit();
            new FormatConvertedBitmap(small, PixelFormats.Bgra32, null, 0).CopyPixels(pixels, Size * 4, 0);
        }
        // Not a picture WPF can read.
        catch (Exception error) when (error is NotSupportedException or IOException or ArgumentException) { return null; }

        return
        [
            Average(pixels, (x, _) => x < 3), Average(pixels, (_, y) => y < 3),
            Average(pixels, (x, _) => x >= Size - 3), Average(pixels, (_, y) => y >= Size - 3)
        ];
    }

    // Vivid points count for more, and the result is pushed to full brightness: a light, not a paint.
    private static Color Average(byte[] pixels, Func<int, int, bool> side)
    {
        double red = 0, green = 0, blue = 0, total = 0;
        for (var y = 0; y < Size; y++)
            for (var x = 0; x < Size; x++)
            {
                if (!side(x, y)) continue;
                var at = (y * Size + x) * 4;
                double b = pixels[at], g = pixels[at + 1], r = pixels[at + 2];
                var weight = 1 + Math.Max(r, Math.Max(g, b)) - Math.Min(r, Math.Min(g, b));
                (red, green, blue, total) = (red + r * weight, green + g * weight, blue + b * weight, total + weight);
            }
        var push = 255 / Math.Max(60, Math.Max(red, Math.Max(green, blue)) / total);
        return Color.FromRgb((byte)Math.Min(255, red / total * push), (byte)Math.Min(255, green / total * push), (byte)Math.Min(255, blue / total * push));
    }
}
