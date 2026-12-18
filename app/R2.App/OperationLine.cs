using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using R2.Core;

namespace R2.App;

/// <summary>A long copy or move in the conversation, on R2-D2's side: one colour per piece of information over a yellow bar, no card.</summary>
public sealed class OperationLine : StackPanel
{
    private readonly Operation _operation;
    private readonly TextBlock _text = new() { TextWrapping = TextWrapping.Wrap, TextAlignment = TextAlignment.Left, FontSize = 15 };
    private readonly Segments _bar = new() { Width = 360, Height = 18, HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(0, 7, 0, 0) };
    private readonly Run _state = new() { FontWeight = FontWeights.Bold };
    private readonly Hyperlink _stop = new(new Run("Arrêter")) { Foreground = Paint(0xFF, 0x8A, 0x65) };

    public OperationLine(Operation operation)
    {
        _operation = operation;
        var blue = (Brush)Application.Current.FindResource("Holo");
        var white = (Brush)Application.Current.FindResource("Text");
        var yellow = (Brush)Application.Current.FindResource("Yellow");
        // The action in blue, the item in white, the destination in green, how far it is in yellow.
        _text.Inlines.Add(new Run(operation.Verb + "  ") { Foreground = blue, FontWeight = FontWeights.Bold });
        _text.Inlines.Add(new Run(operation.Name) { Foreground = white });
        _text.Inlines.Add(new Run("  →  ") { Foreground = blue });
        _text.Inlines.Add(new Run(operation.Folder) { Foreground = Green });
        _state.Foreground = yellow;
        _text.Inlines.Add(_state);
        _text.Inlines.Add(new Run("   "));
        _text.Inlines.Add(_stop);
        _stop.Click += (_, _) => _operation.Stop();
        Children.Add(_text);
        Children.Add(_bar);
        Refresh();
    }

    public void Refresh()
    {
        if (_operation.Outcome is { } outcome)
        {
            _state.Text = "   " + outcome;
            _state.Foreground = outcome.StartsWith("Terminé") ? Green : outcome.StartsWith("Arrêté") ? _stop.Foreground : Paint(0xFF, 0x5C, 0x5C);
            while (_text.Inlines.LastInline != _state) _text.Inlines.Remove(_text.Inlines.LastInline);
            Children.Remove(_bar);
            return;
        }
        _bar.Done = _operation.Fraction;
        var stopping = _operation.Token.IsCancellationRequested;
        _stop.IsEnabled = !stopping;
        _state.Text = "   " + (stopping ? "arrêt en cours…" : _operation.Total > 0 ? $"{_operation.Fraction:P0}" : "calcul…");
    }

    private static readonly Brush Green = Paint(0x7C, 0xE3, 0x8B);

    private static SolidColorBrush Paint(byte r, byte g, byte b) => new(Color.FromRgb(r, g, b));

    // Blocks that light up one after the other, like the meter of the console.
    private sealed class Segments : FrameworkElement
    {
        private const int Count = 36;
        private static readonly Brush Lit = new SolidColorBrush(Color.FromRgb(0xFF, 0xE0, 0x66)), Unlit = new SolidColorBrush(Color.FromArgb(0x30, 0xFF, 0xE0, 0x66));
        private double _done;

        public double Done
        {
            set
            {
                _done = value;
                InvalidateVisual();
            }
        }

        protected override void OnRender(DrawingContext dc)
        {
            var room = (ActualWidth + 3) / Count;
            for (var i = 0; i < Count; i++)
                dc.DrawRectangle(i < _done * Count ? Lit : Unlit, null, new Rect(i * room, 0, Math.Max(0, room - 3), ActualHeight));
        }
    }
}
