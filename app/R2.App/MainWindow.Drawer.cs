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

    private void OnMenu(object sender, RoutedEventArgs e)
    {
        if (!_drawerOpen) ShowPage(MenuPage);
        ShowDrawer(!_drawerOpen);
    }

    // The gear on the home screen goes straight to the settings page.
    private void OnSettingsKey(object sender, RoutedEventArgs e)
    {
        if (!_drawerOpen) ShowDrawer(true);
        OnMicSetup(sender, e);
    }

    private void OnBack(object sender, RoutedEventArgs e)
    {
        CloseMicSetup();
        ShowPage(MenuPage);
    }

    private void OnFiles(object sender, RoutedEventArgs e)
    {
        ShowPage(FilesPage);
        Explorer.Focus();
    }

    private void ShowPage(FrameworkElement page)
    {
        foreach (var other in new FrameworkElement[] { MenuPage, SettingsPage, FilesPage })
            other.Visibility = other == page ? Visibility.Visible : Visibility.Collapsed;
        FitDrawer();
    }

    // The keys need little room, the settings more, the explorer the whole window.
    private void FitDrawer() => Drawer.Width = FilesPage.Visibility == Visibility.Visible ? Math.Max(280, ((FrameworkElement)Content).ActualWidth - 2 * Drawer.Margin.Left)
        : SettingsPage.Visibility == Visibility.Visible ? 440 : 280;

    private void OnScrim(object sender, MouseButtonEventArgs e) => ShowDrawer(false);

    // The sound key leaves the drawer open, so that its new icon can be seen; the settings key turns its page.
    private void OnDrawerChoice(object sender, RoutedEventArgs e)
    {
        if (e.OriginalSource != MuteButton && e.OriginalSource != MicButton && e.OriginalSource != FilesButton) ShowDrawer(false);
    }

    protected override void OnPreviewKeyDown(KeyEventArgs e)
    {
        base.OnPreviewKeyDown(e);
        if (e.Key != Key.Escape || !_drawerOpen || Explorer.KeepsEscape) return;
        ShowDrawer(false);
        Input.Focus();
        e.Handled = true;
    }

    private void ShowDrawer(bool open)
    {
        _drawerOpen = open;
        // Closing the drawer releases the microphone tried in the settings.
        if (!open) CloseMicSetup();
        MenuButton.Tag = Geometry.Parse(open ? CloseIcon : MenuIcon);
        if (open) Drawer.Visibility = Scrim.Visibility = Visibility.Visible;
        Scrim.IsHitTestVisible = Drawer.IsHitTestVisible = open;

        var width = Drawer.Width + Drawer.Margin.Left;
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
