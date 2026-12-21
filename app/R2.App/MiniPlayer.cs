using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;
using NAudio.CoreAudioApi;
using R2.Core;

namespace R2.App;

/// <summary>The Spotify app in the header: track, previous, play or pause, next, progress and volume.</summary>
public sealed class MiniPlayer : StackPanel
{
    private const string PlayShape = "M8,5 L19,12 L8,19 Z", PauseShape = "M8,5 V19 M16,5 V19";

    private readonly SpotifyMusic _music = new();
    private readonly TextBlock _title = new() { FontSize = 14, HorizontalAlignment = HorizontalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis };
    private readonly TextBlock _artist = new() { FontSize = 12, HorizontalAlignment = HorizontalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis, Opacity = .65 };
    private readonly Path _play = Icon(PlayShape);
    private readonly Slider _progress = new() { Maximum = 1, IsMoveToPointEnabled = true, Height = 16, Margin = new Thickness(20, 2, 20, 0) };
    private readonly Slider _volume = new() { Maximum = 1, IsMoveToPointEnabled = true, Height = 16, Margin = new Thickness(20, 0, 20, 0), ToolTip = "Volume de Spotify" };
    private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromSeconds(1) };
    private TimeSpan _length;
    private bool _playing, _reading;

    public MiniPlayer()
    {
        Width = 256;
        Visibility = Visibility.Collapsed;
        var keys = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 4, 0, 0) };
        keys.Children.Add(Key(Icon("M18,6 L10,12 L18,18 Z M7,6 V18"), "Précédent", () => _music.Send(MusicCommand.Previous)));
        keys.Children.Add(Key(_play, "Lecture ou pause", () => _music.Send(_playing ? MusicCommand.Pause : MusicCommand.Play)));
        keys.Children.Add(Key(Icon("M6,6 L14,12 L6,18 Z M17,6 V18"), "Suivant", () => _music.Send(MusicCommand.Next)));
        Children.Add(_title);
        Children.Add(_artist);
        Children.Add(keys);
        Children.Add(_progress);
        Children.Add(_volume);

        _progress.PreviewMouseLeftButtonUp += (_, _) =>
        {
            var at = _length * _progress.Value;
            _ = Task.Run(() => _music.Seek(at));
        };
        _volume.ValueChanged += (_, e) => { if (!_reading) SetVolume((float)e.NewValue); };
        _timer.Tick += async (_, _) => await ReadAsync();
        // Nothing is read while the player is hidden.
        IsVisibleChanged += async (_, _) =>
        {
            _timer.IsEnabled = IsVisible;
            if (IsVisible) await ReadAsync();
        };
    }

    private Button Key(Path icon, string name, Func<bool> act)
    {
        var key = new Button { Content = icon, Width = 44, Height = 28, Padding = new Thickness(0), Margin = new Thickness(6, 0, 6, 0), ToolTip = name };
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
        _artist.Text = track is null ? "aucun morceau" : track.Artist;
        _playing = track?.Playing == true;
        _play.Data = Geometry.Parse(_playing ? PauseShape : PlayShape);
        _length = track?.Length ?? TimeSpan.Zero;
        _reading = true;
        // Not while the hand holds a bar.
        if (!_progress.IsMouseCaptureWithin) _progress.Value = _length > TimeSpan.Zero ? track!.Position / _length : 0;
        _volume.IsEnabled = volume is not null;
        if (volume is { } level && !_volume.IsMouseCaptureWithin) _volume.Value = level;
        _reading = false;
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
