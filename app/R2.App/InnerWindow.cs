using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace R2.App;

/// <summary>A window inside R2: a title to hold and drag, a cross, and its content.</summary>
public sealed class InnerWindow : Border
{
    private static int _front = 10;
    private readonly TranslateTransform _moved = new(), _rise = new();
    private bool _open;
    private readonly ContentControl _body = new() { Focusable = false, Margin = new Thickness(16, 4, 16, 16) };
    private readonly TextBlock _title = new() { FontSize = 18, FontWeight = FontWeights.Bold, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(16, 0, 0, 0), IsHitTestVisible = false };

    /// <summary>Raised when the window is closed, by the cross or by code.</summary>
    public event Action? Closed;

    public InnerWindow()
    {
        Background = new SolidColorBrush(Color.FromArgb(0xF7, 0x05, 0x0B, 0x1A));
        BorderBrush = new SolidColorBrush(Color.FromArgb(0x99, 0x6F, 0xD8, 0xFF));
        BorderThickness = new Thickness(1);
        HorizontalAlignment = HorizontalAlignment.Center;
        VerticalAlignment = VerticalAlignment.Center;
        Visibility = Visibility.Collapsed;
        RenderTransform = new TransformGroup { Children = { _rise, _moved } };

        var drag = new Thumb { Height = 44, Cursor = Cursors.SizeAll, Template = Bare() };
        drag.DragDelta += (_, e) => Move(e.HorizontalChange, e.VerticalChange);
        var close = new Button { Content = "×", FontSize = 20, Width = 44, Height = 40, Padding = new Thickness(0), HorizontalAlignment = HorizontalAlignment.Right };
        close.Click += (_, _) => Close();
        System.Windows.Automation.AutomationProperties.SetName(close, "Fermer");
        _title.SetResourceReference(TextBlock.ForegroundProperty, "Yellow");
        var header = new Grid { Children = { drag, _title, close } };

        var frame = new DockPanel();
        DockPanel.SetDock(header, Dock.Top);
        frame.Children.Add(header);
        frame.Children.Add(_body);
        Child = frame;
    }

    public string Title
    {
        get => _title.Text;
        set => _title.Text = value;
    }

    public object? Body
    {
        get => _body.Content;
        set => _body.Content = value;
    }

    public bool IsOpen => _open;

    public void Open()
    {
        Panel.SetZIndex(this, ++_front);
        if (_open) return;
        _open = IsHitTestVisible = true;
        Visibility = Visibility.Visible;
        BeginAnimation(OpacityProperty, Motion(0, 1, 300));
        _rise.BeginAnimation(TranslateTransform.YProperty, Motion(12, 0, 400));
    }

    public void Close()
    {
        if (!_open) return;
        _open = IsHitTestVisible = false;
        var fade = Motion(1, 0, 250);
        fade.Completed += (_, _) => { if (!_open) Visibility = Visibility.Collapsed; };
        BeginAnimation(OpacityProperty, fade);
        Closed?.Invoke();
    }

    private static DoubleAnimation Motion(double from, double to, int milliseconds) =>
        new(from, to, TimeSpan.FromMilliseconds(SystemParameters.ClientAreaAnimation ? milliseconds : 0)) { EasingFunction = new QuinticEase() };

    // Never so far that the title cannot be caught again.
    private void Move(double x, double y)
    {
        if (Parent is not FrameworkElement room) return;
        var limitX = Math.Max(0, (room.ActualWidth - ActualWidth) / 2);
        var limitY = Math.Max(0, (room.ActualHeight - ActualHeight) / 2);
        _moved.X = Math.Clamp(_moved.X + x, -limitX, limitX);
        _moved.Y = Math.Clamp(_moved.Y + y, -limitY, limitY);
    }

    // A thumb with nothing to draw but its own surface.
    private static ControlTemplate Bare()
    {
        var surface = new FrameworkElementFactory(typeof(Border));
        surface.SetValue(BackgroundProperty, Brushes.Transparent);
        return new ControlTemplate(typeof(Thumb)) { VisualTree = surface };
    }
}
