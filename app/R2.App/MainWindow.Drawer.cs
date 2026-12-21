using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace R2.App;

/// <summary>The drawer that holds the console keys: it slides in from the left, its keys one after the other.</summary>
public partial class MainWindow
{
    private const string MenuIcon = "M4,7 H20 M4,12 H20 M4,17 H20", CloseIcon = "M6,6 L18,18 M18,6 L6,18";
    private bool _drawerOpen;

    private void OnMenu(object sender, RoutedEventArgs e) => ShowDrawer(!_drawerOpen);

    private void OnSettingsKey(object sender, RoutedEventArgs e) => OnMicSetup(sender, e);

    private void OnFiles(object sender, RoutedEventArgs e)
    {
        FilesWindow.Open();
        Explorer.Focus();
    }

    private void OnMusic(object sender, RoutedEventArgs e) =>
        Player.Visibility = Player.Visibility == Visibility.Visible ? Visibility.Collapsed : Visibility.Visible;

    private void OnQuit(object sender, RoutedEventArgs e)
    {
        ShowDrawer(false);
        QuitWindow.Open();
    }

    private void OnStay(object sender, RoutedEventArgs e) => QuitWindow.Close();

    private void OnLeave(object sender, RoutedEventArgs e) => Close();

    private void OnScrim(object sender, MouseButtonEventArgs e) => ShowDrawer(false);

    private void OnDrawerChoice(object sender, RoutedEventArgs e) => ShowDrawer(false);

    // Escape closes the drawer, then the window in front.
    protected override void OnPreviewKeyDown(KeyEventArgs e)
    {
        base.OnPreviewKeyDown(e);
        if (e.Key != Key.Escape || (FilesWindow.IsOpen && Explorer.KeepsEscape)) return;
        var front = new[] { FilesWindow, SettingsWindow, QuitWindow }.Where(w => w.IsOpen).OrderByDescending(System.Windows.Controls.Panel.GetZIndex).FirstOrDefault();
        if (_drawerOpen) ShowDrawer(false);
        else if (front is not null) front.Close();
        else return;
        Input.Focus();
        e.Handled = true;
    }

    private void ShowDrawer(bool open)
    {
        _drawerOpen = open;
        MenuButton.Tag = Geometry.Parse(open ? CloseIcon : MenuIcon);
        MenuMark.Visibility = open ? Visibility.Visible : Visibility.Collapsed;
        if (open) Drawer.Visibility = Scrim.Visibility = Visibility.Visible;
        Scrim.IsHitTestVisible = Drawer.IsHitTestVisible = open;

        var width = Drawer.Width;
        var slide = Motion(open ? 0 : -width, open ? 800 : 550, new QuinticEase { EasingMode = open ? EasingMode.EaseOut : EasingMode.EaseInOut });
        if (!open) slide.Completed += (_, _) => { if (!_drawerOpen) Drawer.Visibility = Scrim.Visibility = Visibility.Collapsed; };
        ((TranslateTransform)Drawer.RenderTransform).BeginAnimation(TranslateTransform.XProperty, slide);
        Scrim.BeginAnimation(OpacityProperty, Motion(open ? 1 : 0, 260));
        if (!open) return;

        Mark.BeginAnimation(OpacityProperty, null);
        Mark.Opacity = 0;
        var sweep = Motion(0, 800);
        sweep.From = SystemParameters.ClientAreaAnimation ? 1 : 0;
        Sweep.BeginAnimation(OpacityProperty, sweep);

        var delay = 120;
        foreach (FrameworkElement key in DrawerKeys.Children)
        {
            ComeIn(key, -30, delay);
            delay += 50;
        }
    }

    private static void ComeIn(FrameworkElement element, double from, int delay)
    {
        var move = new TranslateTransform(from, 0);
        element.RenderTransform = move;
        move.BeginAnimation(TranslateTransform.XProperty, Motion(0, 700, new BackEase { EasingMode = EasingMode.EaseOut, Amplitude = .4 }, delay));
        // A disabled key stays dimmed: its wrapper fades, not the key itself.
        var appear = Motion(1, 450, delay: delay);
        appear.From = 0;
        element.BeginAnimation(OpacityProperty, appear);
    }

    // The mark glides to the entry under the pointer.
    private void OnHover(object sender, RoutedEventArgs e)
    {
        var top = ((UIElement)sender).TranslatePoint(new Point(), DrawerKeys).Y;
        ((TranslateTransform)Mark.RenderTransform).BeginAnimation(TranslateTransform.YProperty, Motion(top, 450, new QuinticEase()));
        Mark.BeginAnimation(OpacityProperty, Motion(1, 250));
    }

    // The games unfold under their entry: a yellow line drops, then they come in one by one.
    private void OnGames(object sender, RoutedEventArgs e)
    {
        e.Handled = true; // the drawer stays open
        var open = GamesButton.Uid == "▸";
        GamesButton.Uid = open ? "▾" : "▸";
        if (open) Games.Visibility = Visibility.Visible;
        var height = Motion(open ? GameKeys.Children.Count * 34 : 0, 400, new QuinticEase());
        if (!open) height.Completed += (_, _) => { if (GamesButton.Uid == "▸") Games.Visibility = Visibility.Collapsed; };
        Games.BeginAnimation(HeightProperty, height);
        ((ScaleTransform)GamesLine.RenderTransform).BeginAnimation(ScaleTransform.ScaleYProperty, Motion(open ? 1 : 0, open ? 550 : 300, new QuinticEase()));
        if (!open) return;
        var delay = 100;
        foreach (FrameworkElement key in GameKeys.Children)
        {
            ComeIn(key, -24, delay);
            delay += 80;
        }
    }

    // Spaced capitals, as in the mockup: WPF has no letter spacing, so hair spaces stand in.
    private void SpaceLabels()
    {
        foreach (var button in DrawerKeys.Children.OfType<System.Windows.Controls.Button>())
            button.Content = string.Join('\u200A', ((string)button.Content).ToUpper().ToCharArray());
    }

    // What appears slides in from a little further, and fades in.
    private static void Arrive(FrameworkElement element, double x, double y) => element.IsVisibleChanged += (_, _) =>
    {
        if (!element.IsVisible) return;
        var move = new TranslateTransform(x, y);
        element.RenderTransform = move;
        move.BeginAnimation(TranslateTransform.XProperty, Motion(0, 550, new QuinticEase()));
        move.BeginAnimation(TranslateTransform.YProperty, Motion(0, 550, new QuinticEase()));
        var appear = Motion(1, 350);
        appear.From = 0;
        element.BeginAnimation(OpacityProperty, appear);
    };

    // Windows' "show animations" setting turned off means no motion at all.
    private static DoubleAnimation Motion(double to, int milliseconds, IEasingFunction? ease = null, int delay = 0)
    {
        var moving = SystemParameters.ClientAreaAnimation;
        return new DoubleAnimation(to, TimeSpan.FromMilliseconds(moving ? milliseconds : 0))
        {
            EasingFunction = ease,
            BeginTime = TimeSpan.FromMilliseconds(moving ? delay : 0),
        };
    }
}
