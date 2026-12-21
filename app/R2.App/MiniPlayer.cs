using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;
using System.Windows.Threading;
using NAudio.CoreAudioApi;
using R2.Core;

namespace R2.App;

/// <summary>The Spotify app in the header: track, previous, play or pause, next, progress and volume.</summary>
public sealed class MiniPlayer : Grid
{
    private const string PlayShape = "M8,5 L19,12 L8,19 Z", PauseShape = "M8,5 V19 M16,5 V19";

    private readonly SpotifyMusic _music = new();
    private readonly Ambilight _light = new();
    private readonly TextBlock _title = new() { FontSize = 14, HorizontalAlignment = HorizontalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis };
    private readonly TextBlock _artist = new() { FontSize = 12, HorizontalAlignment = HorizontalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis, Opacity = .65 };
    private readonly Path _play = Icon(PlayShape);
    private readonly ScaleTransform _played = new(0, 1);
    private readonly Grid _progress = new() { Height = 17, Margin = new Thickness(28, 4, 28, 0), Background = Brushes.Transparent, Cursor = Cursors.Hand };
    private readonly UniformGrid _segments = new() { Rows = 1 };
    private readonly DockPanel _volume = new() { Margin = new Thickness(14, 1, 28, 0), Background = Brushes.Transparent, Cursor = Cursors.Hand, ToolTip = "Volume de Spotify" };
    private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromSeconds(1) };
    private TimeSpan _length;
    private bool _playing;
    private readonly StackPanel _row = new();
    private StackPanel _keys = null!;

    public MiniPlayer()
    {
        Width = 256;
        // The whole card can be held, not only what is drawn on it.
        Background = Brushes.Transparent;
        BuildBars();
        Visibility = Visibility.Collapsed;
        var keys = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 4, 0, 0) };
        keys.Children.Add(Key(Icon("M18,6 L10,12 L18,18 Z M7,6 V18"), "Précédent", () => _music.Send(MusicCommand.Previous)));
        keys.Children.Add(Key(_play, "Lecture ou pause", () => _music.Send(_playing ? MusicCommand.Pause : MusicCommand.Play)));
        keys.Children.Add(Key(Icon("M6,6 L14,12 L6,18 Z M17,6 V18"), "Suivant", () => _music.Send(MusicCommand.Next)));
        _keys = keys;
        _row.Children.Add(keys);
        _row.Children.Add(_progress);
        _row.Children.Add(_volume);
        var lines = new StackPanel { Margin = new Thickness(0, 6, 0, 8), Children = { _title, _artist, _row } };
        Children.Add(_light);
        Children.Add(lines);

        Hold(_progress, _progress, share =>
        {
            _played.BeginAnimation(ScaleTransform.ScaleXProperty, null);
            _played.ScaleX = share;
        }, share =>
        {
            var at = _length * share;
            _ = Task.Run(() => _music.Seek(at));
        });
        Hold(_volume, _segments, share =>
        {
            var lit = (int)Math.Round(share * 10);
            Light(lit);
            SetVolume(lit / 10f);
        }, _ => { });
        _timer.Tick += async (_, _) => await ReadAsync();
        _device = new MMDeviceEnumerator();
        // Nothing is read while the player is hidden.
        IsVisibleChanged += async (_, _) =>
        {
            _timer.IsEnabled = IsVisible;
            CompositionTarget.Rendering -= OnFrame;
            if (IsVisible) CompositionTarget.Rendering += OnFrame;
            if (IsVisible) await ReadAsync();
        };
    }

    private readonly MMDeviceEnumerator _device;
    private readonly List<AudioSessionControl> _spotify = [];
    private TimeSpan _frame, _listed;

    // The level of Spotify's own line in the mixer, read at each frame: nothing is recorded.
    private void OnFrame(object? sender, EventArgs e)
    {
        var frame = ((RenderingEventArgs)e).RenderingTime;
        if (frame == _frame) return;
        var seconds = Math.Min(.1, (frame - _frame).TotalSeconds);
        _frame = frame;
        try
        {
            if (frame - _listed > TimeSpan.FromSeconds(3))
            {
                _listed = frame;
                _spotify.Clear();
                var sessions = _device.GetDefaultAudioEndpoint(DataFlow.Render, Role.Multimedia).AudioSessionManager.Sessions;
                for (var i = 0; i < sessions.Count; i++)
                {
                    using var process = Process.GetProcessById((int)sessions[i].GetProcessID);
                    if (process.ProcessName.Equals("Spotify", StringComparison.OrdinalIgnoreCase)) _spotify.Add(sessions[i]);
                }
            }
            var peak = 0f;
            foreach (var session in _spotify) peak = Math.Max(peak, session.AudioMeterInformation.MasterPeakValue);
            if (Colour is { } colour) _light.Colour = colour();
            _light.Hear(peak, seconds);
        }
        // The sound output changed or Spotify closed: list again soon.
        catch (Exception) { _spotify.Clear(); }
    }

    /// <summary>The colour of R2 at this moment, asked at each frame.</summary>
    public Func<Color>? Colour { get; set; }

    /// <summary>On the bottom bar the card is lower: no artist, the volume beside the keys.</summary>
    public void Compact(bool small)
    {
        _artist.Visibility = small ? Visibility.Collapsed : Visibility.Visible;
        _row.Orientation = small ? Orientation.Horizontal : Orientation.Vertical;
        _row.Margin = small ? new Thickness(8, 0, 0, 0) : default;
        _keys.Margin = new Thickness(0, small ? 2 : 4, 0, 0);
        foreach (Button key in _keys.Children)
        {
            (key.Width, key.Height) = small ? (32, 24) : (44, 32);
            key.Margin = small ? new Thickness(0, 0, 4, 0) : new Thickness(6, 0, 6, 0);
        }
        // The progress line comes first when the card is tall, last when it is low.
        _volume.Width = small ? 130 : double.NaN;
        _volume.Margin = small ? new Thickness(4, 2, 0, 0) : new Thickness(14, 1, 28, 0);
        _progress.Margin = small ? new Thickness(8, 0, 8, 0) : new Thickness(28, 4, 28, 0);
        _progress.Height = small ? 11 : 17;
        var lines = (StackPanel)_row.Parent;
        lines.Margin = small ? new Thickness(0, 3, 0, 3) : new Thickness(0, 6, 0, 8);
        ((Panel)_progress.Parent).Children.Remove(_progress);
        if (small) lines.Children.Add(_progress);
        else _row.Children.Insert(1, _progress);
    }

    /// <summary>True on a key or a bar: holding there does not move the card.</summary>
    public bool IsControl(DependencyObject? at)
    {
        for (; at is not null && at != this; at = VisualTreeHelper.GetParent(at))
            if (at is Button || at == _progress || at == _volume) return true;
        return false;
    }

    private Button Key(Path icon, string name, Func<bool> act)
    {
        var key = new Button { Content = icon, Width = 44, Height = 32, Padding = new Thickness(0), Margin = new Thickness(6, 0, 6, 0), ToolTip = name };
        System.Windows.Automation.AutomationProperties.SetName(key, name);
        key.Click += async (_, _) =>
        {
            await Task.Run(act);
            await Task.Delay(300); // Spotify takes a moment to say what it plays now
            await ReadAsync();
        };
        return key;
    }

    private static Path Icon(string shape)
    {
        var path = new Path { Data = Geometry.Parse(shape), StrokeThickness = 1.7, Width = 12, Height = 12, Stretch = Stretch.Uniform, StrokeLineJoin = PenLineJoin.Round };
        path.SetResourceReference(Shape.StrokeProperty, "Holo");
        return path;
    }

    private async Task ReadAsync()
    {
        var (track, volume) = await Task.Run(() => (_music.Current(), Volume()));
        _title.Text = track?.Title ?? "Spotify";
        _artist.Text = track is null ? "aucun morceau" : track.Artist + " · Spotify";
        _playing = track?.Playing == true;
        _play.Data = Geometry.Parse(_playing ? PauseShape : PlayShape);
        _length = track?.Length ?? TimeSpan.Zero;
        // Not while the hand holds a bar. Between two readings the line glides on.
        if (!_progress.IsMouseCaptured)
        {
            var share = _length > TimeSpan.Zero ? track!.Position / _length : 0;
            var next = _playing && _length > TimeSpan.Zero ? Math.Min(1, share + _timer.Interval / _length) : share;
            _played.BeginAnimation(ScaleTransform.ScaleXProperty, new DoubleAnimation(share, next, _timer.Interval));
        }
        _light.Opacity = _playing ? 1 : .45;
        _volume.IsEnabled = volume is not null;
        if (volume is { } level && !_volume.IsMouseCaptured) Light((int)Math.Round(level * 10));
    }

    private void BuildBars()
    {
        var track = new Border { Height = 3, VerticalAlignment = VerticalAlignment.Center, IsHitTestVisible = false };
        track.SetResourceReference(Border.BackgroundProperty, "Holo");
        track.Opacity = .2;
        var fill = new Border { Height = 3, VerticalAlignment = VerticalAlignment.Center, RenderTransform = _played };
        fill.SetResourceReference(Border.BackgroundProperty, "Yellow");
        _progress.Children.Add(track);
        _progress.Children.Add(fill);

        var speaker = Icon("M4,9 V15 H8 L13,19 V5 L8,9 Z M16,9 A4,4 0 0 1 16,15 M18.5,6.5 A8,8 0 0 1 18.5,17.5");
        speaker.Width = speaker.Height = 18;
        speaker.Margin = new Thickness(0, 0, 10, 0);
        _volume.Children.Add(speaker);
        for (var i = 0; i < 10; i++)
        {
            var segment = new Border { Margin = new Thickness(1) };
            segment.SetResourceReference(Border.BackgroundProperty, "Holo");
            _segments.Children.Add(segment);
        }
        var frame = new Border { Height = 12, BorderThickness = new Thickness(1), Child = _segments };
        frame.SetResourceReference(Border.BorderBrushProperty, "Holo");
        _volume.Children.Add(frame);
    }

    private void Light(int lit)
    {
        for (var i = 0; i < _segments.Children.Count; i++) _segments.Children[i].Opacity = i < lit ? .65 : 0;
    }

    // A click, or hold and drag: how far along the bar the hand is.
    private static void Hold(FrameworkElement target, FrameworkElement bar, Action<double> move, Action<double> release)
    {
        double Share(MouseEventArgs e) => Math.Clamp(e.GetPosition(bar).X / Math.Max(1, bar.ActualWidth), 0, 1);
        target.MouseLeftButtonDown += (_, e) => { target.CaptureMouse(); move(Share(e)); };
        target.MouseMove += (_, e) => { if (target.IsMouseCaptured) move(Share(e)); };
        target.MouseLeftButtonUp += (_, e) =>
        {
            if (!target.IsMouseCaptured) return;
            release(Share(e));
            target.ReleaseMouseCapture();
        };
    }

    // Spotify's own line in the Windows volume mixer: the rest of the PC is left alone.
    private static float? Volume() => OnSpotify(s => s.SimpleAudioVolume.Volume);

    private static void SetVolume(float level) => OnSpotify(s => s.SimpleAudioVolume.Volume = level);

    private static float? OnSpotify(Func<AudioSessionControl, float> act)
    {
        try
        {
            using var devices = new MMDeviceEnumerator();
            using var output = devices.GetDefaultAudioEndpoint(DataFlow.Render, Role.Multimedia);
            var sessions = output.AudioSessionManager.Sessions;
            float? result = null;
            for (var i = 0; i < sessions.Count; i++)
            {
                using var process = Process.GetProcessById((int)sessions[i].GetProcessID);
                if (process.ProcessName.Equals("Spotify", StringComparison.OrdinalIgnoreCase)) result = act(sessions[i]);
            }
            return result;
        }
        // No sound output, or a program that closed while we looked.
        catch (Exception) { return null; }
    }
}
