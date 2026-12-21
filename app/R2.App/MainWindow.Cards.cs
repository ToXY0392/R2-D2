using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;
using System.Windows.Threading;

namespace R2.App;

/// <summary>
/// The player and the running tasks are cards: held by a free area, dropped at either end of the top or bottom bar.
/// A taken place is swapped. The bars breathe, and a wave leaves from where a card lands.
/// </summary>
public partial class MainWindow
{
    // t or b for the bar, l or r for the end.
    private readonly Dictionary<FrameworkElement, string> _places = [];
    private readonly Dictionary<string, Rectangle> _slots = [];
    private FrameworkElement? _held;
    private Point _grabbed;
    private bool _dragging;

    private static string CardsFile => System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "R2", "cards.txt");

    private static readonly string[] Places = ["tl", "tr", "bl", "br"];

    private void BuildCards()
    {
        string[] saved = [];
        try { if (File.Exists(CardsFile)) saved = File.ReadAllText(CardsFile).Split(' '); }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException) { }
        var player = saved.Length == 2 && Places.Contains(saved[0]) ? saved[0] : "tr";
        var tasks = saved.Length == 2 && Places.Contains(saved[1]) && saved[1] != player ? saved[1] : player == "tl" ? "tr" : "tl";

        foreach (var place in Places)
        {
            var slot = new Rectangle { Width = 256, Height = place[0] == 't' ? 122 : 74, StrokeThickness = 1, StrokeDashArray = [4, 4], Visibility = Visibility.Collapsed };
            slot.SetResourceReference(Shape.StrokeProperty, "Yellow");
            Put(slot, place, place[0] == 't' ? new Thickness(96, 14, 14, 0) : new Thickness(14, 0, 14, 8));
            slot.VerticalAlignment = place[0] == 't' ? VerticalAlignment.Top : VerticalAlignment.Bottom;
            _slots[place] = slot;
            Overlay.Children.Add(slot);
        }

        foreach (var card in new FrameworkElement[] { Player, TaskKey })
        {
            card.Cursor = Cursors.Hand;
            card.PreviewMouseLeftButtonDown += OnGrab;
            card.PreviewMouseMove += OnCarry;
            card.PreviewMouseLeftButtonUp += OnLetGo;
            card.LostMouseCapture += (_, _) => { if (_dragging && _held == card && Mouse.Captured != card) EndDrag(); };
        }
        Settle(Player, player);
        Settle(TaskKey, tasks);
        Breathe(HeaderBar, 0);
        Breathe(FooterBar, 2);
    }

    private static void Put(FrameworkElement element, string place, Thickness margins)
    {
        var left = place[1] == 'l';
        element.HorizontalAlignment = left ? HorizontalAlignment.Left : HorizontalAlignment.Right;
        element.Margin = new Thickness(left ? margins.Left : 0, margins.Top, left ? 0 : margins.Right, margins.Bottom);
    }

    // Where a card lives: its bar, its end, and what follows from it.
    private void Settle(FrameworkElement card, string place)
    {
        _places[card] = place;
        var top = place[0] == 't';
        var bar = top ? Head : Foot;
        if (card.Parent != bar)
        {
            ((Panel)card.Parent).Children.Remove(card);
            bar.Children.Add(card);
        }
        Put(card, place, top ? new Thickness(96, 0, 14, 0) : new Thickness(14, 0, 14, 0));
        card.VerticalAlignment = VerticalAlignment.Center;
        if (card == Player) Player.Compact(!top);
        else
        {
            // The list unfolds from wherever the indicator is.
            TaskList.VerticalAlignment = top ? VerticalAlignment.Top : VerticalAlignment.Bottom;
            Put(TaskList, place, top ? new Thickness(96, 150, 14, 0) : new Thickness(14, 0, 14, 91));
        }
        // The chat bar makes room for the cards of the bottom bar.
        var room = _places.Values.Any(p => p[0] == 'b') ? 284 : 14;
        Bar.Margin = new Thickness(room, 22, room, 22);
    }

    private void OnGrab(object sender, MouseButtonEventArgs e)
    {
        var card = (FrameworkElement)sender;
        // The keys and bars of the player keep their own use.
        if (card == Player && Player.IsControl((DependencyObject)e.OriginalSource)) return;
        _held = card;
        _grabbed = e.GetPosition(this);
        _dragging = false;
        if (card == Player) card.CaptureMouse();
    }

    private void OnCarry(object sender, MouseEventArgs e)
    {
        if (_held != sender || e.LeftButton != MouseButtonState.Pressed) return;
        var at = e.GetPosition(this);
        var move = at - _grabbed;
        if (!_dragging)
        {
            if (move.Length < 6) return;
            _dragging = true;
            // Taking the mouse from a button also cancels its click.
            _held!.CaptureMouse();
            foreach (var slot in _slots.Values) slot.Visibility = Visibility.Visible;
        }
        _held!.RenderTransform = new TranslateTransform(move.X, move.Y);
        var near = Nearest(at);
        foreach (var (place, slot) in _slots) slot.Fill = place == near ? new SolidColorBrush(Color.FromArgb(0x26, 0xFF, 0xE0, 0x66)) : null;
    }

    private void OnLetGo(object sender, MouseButtonEventArgs e)
    {
        if (_held != sender) return;
        var card = _held!;
        if (!_dragging)
        {
            _held = null;
            if (card == Player) card.ReleaseMouseCapture();
            return;
        }
        e.Handled = true;
        var place = Nearest(e.GetPosition(this));
        var old = _places[card];
        var other = _places.FirstOrDefault(p => p.Key != card && p.Value == place).Key;
        var from = At(card);
        var otherFrom = other is null ? default : At(other);
        EndDrag();
        card.ReleaseMouseCapture();
        if (other is not null) Settle(other, old);
        Settle(card, place);
        Glide(card, from);
        if (other is not null) Glide(other, otherFrom);
        Wave(card, place);
        try { File.WriteAllText(CardsFile, _places[Player] + " " + _places[TaskKey]); }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException) { }
    }

    private void EndDrag()
    {
        if (_held is not null) _held.RenderTransform = null;
        _held = null;
        _dragging = false;
        foreach (var slot in _slots.Values) slot.Visibility = Visibility.Collapsed;
    }

    private string Nearest(Point at) => (at.Y < ((FrameworkElement)Content).ActualHeight / 2 ? "t" : "b") + (at.X < ((FrameworkElement)Content).ActualWidth / 2 ? "l" : "r");

    private Point At(FrameworkElement card) => card.TranslatePoint(new Point(), (UIElement)Content);

    // From where it was to where it now lives, once the layout has placed it.
    private void Glide(FrameworkElement card, Point from) => Dispatcher.InvokeAsync(() =>
    {
        card.RenderTransform = null;
        UpdateLayout();
        var to = At(card);
        var move = new TranslateTransform(from.X - to.X, from.Y - to.Y);
        card.RenderTransform = move;
        var ease = new BackEase { EasingMode = EasingMode.EaseOut, Amplitude = .3 };
        move.BeginAnimation(TranslateTransform.XProperty, Motion(0, 550, ease));
        move.BeginAnimation(TranslateTransform.YProperty, Motion(0, 550, ease));
    }, DispatcherPriority.Loaded);

    // The gold line of a bar brightens and calms, slowly.
    private static void Breathe(Border bar, int offset)
    {
        var line = new SolidColorBrush(Color.FromRgb(0xC9, 0x9A, 0x00));
        bar.BorderBrush = line;
        if (!SystemParameters.ClientAreaAnimation) return;
        line.BeginAnimation(SolidColorBrush.ColorProperty, new ColorAnimation(Color.FromRgb(0xFF, 0xE0, 0x66), TimeSpan.FromSeconds(2))
        {
            AutoReverse = true, RepeatBehavior = RepeatBehavior.Forever, BeginTime = TimeSpan.FromSeconds(offset), EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut }
        });
    }

    private void Wave(FrameworkElement card, string place)
    {
        if (!SystemParameters.ClientAreaAnimation) return;
        var room = (FrameworkElement)Content;
        var yellow = Color.FromRgb(0xFF, 0xE0, 0x66);
        var clear = Color.FromArgb(0, 0xFF, 0xE0, 0x66);
        var centre = place[1] == 'l' ? (place[0] == 't' ? 96 : 14) + 128 : room.ActualWidth - 142;
        var grow = new ScaleTransform(0, 1);
        var wave = new Rectangle
        {
            Width = room.ActualWidth, Height = 3, HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top,
            Margin = new Thickness(centre - room.ActualWidth / 2, place[0] == 't' ? 148 : room.ActualHeight - 92, -room.ActualWidth, 0),
            Fill = new LinearGradientBrush([new GradientStop(clear, 0), new GradientStop(yellow, .5), new GradientStop(clear, 1)], 0),
            RenderTransformOrigin = new Point(.5, .5), RenderTransform = grow
        };
        Overlay.Children.Add(wave);
        grow.BeginAnimation(ScaleTransform.ScaleXProperty, Motion(2, 900, new QuinticEase()));
        var fade = Motion(0, 900);
        fade.Completed += (_, _) => Overlay.Children.Remove(wave);
        wave.BeginAnimation(OpacityProperty, fade);
    }
}
