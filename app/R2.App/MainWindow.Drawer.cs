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
        if (open) Drawer.Visibility = Scrim.Visibility = Visibility.Visible;
        Scrim.IsHitTestVisible = Drawer.IsHitTestVisible = open;

        var width = Drawer.Width;
        var slide = Motion(open ? 0 : -width, open ? 420 : 260, new CubicEase { EasingMode = open ? EasingMode.EaseOut : EasingMode.EaseIn });
        if (!open) slide.Completed += (_, _) => { if (!_drawerOpen) Drawer.Visibility = Scrim.Visibility = Visibility.Collapsed; };
        ((TranslateTransform)Drawer.RenderTransform).BeginAnimation(TranslateTransform.XProperty, slide);
        Scrim.BeginAnimation(OpacityProperty, Motion(open ? 1 : 0, 260));
        if (!open) return;

        var delay = 90;
        foreach (FrameworkElement key in DrawerKeys.Children)
        {
            var from = new TranslateTransform(-40, 0);
            key.RenderTransform = from;
            var arrive = Motion(0, 380, new BackEase { EasingMode = EasingMode.EaseOut, Amplitude = 0.5 }, delay);
            from.BeginAnimation(TranslateTransform.XProperty, arrive);
            // A disabled key stays dimmed: its wrapper fades, not the key itself.
            var appear = Motion(1, 260, delay: delay);
            appear.From = 0;
            key.BeginAnimation(OpacityProperty, appear);
            delay += 55;
        }
    }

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
