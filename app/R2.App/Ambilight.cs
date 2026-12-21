using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace R2.App;

/// <summary>The card of the player: its glowing outline has the colour of the one around R2's lamps, and beats with the music.</summary>
public sealed class Ambilight : Grid
{
    private static readonly double[] Widths = [14, 9, 5.5, 3.5];

    private readonly SolidColorBrush _line = new(Color.FromRgb(0x6F, 0xD8, 0xFF));
    private readonly List<Border> _glow = [];
    private double _average, _loudest, _beat;

    public Ambilight()
    {
        IsHitTestVisible = false;
        var card = new Border { BorderBrush = _line, BorderThickness = new Thickness(2) };
        card.SetResourceReference(Border.BackgroundProperty, "Night");
        Children.Add(card);
        foreach (var width in Widths)
        {
            var layer = new Border { BorderBrush = _line, BorderThickness = new Thickness(width), Margin = new Thickness(-width / 2) };
            _glow.Add(layer);
            Children.Add(layer);
        }
        Shine(.3);
    }

    public Color Colour
    {
        set => _line.Color = value;
    }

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
}
