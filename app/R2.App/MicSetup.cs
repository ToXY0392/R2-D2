using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using R2.Core;

namespace R2.App;

/// <summary>The first-run and settings card in the chat: permissions, then the microphone (device, level, trial, sensitivity).</summary>
public sealed class MicSetup : StackPanel, IDisposable
{
    private readonly Func<Task<Transcriber>> _transcriber;
    private readonly ComboBox _devices = new() { Margin = new Thickness(0, 6, 0, 8) };
    private readonly ProgressBar _level = new() { Height = 8, Maximum = 1 };
    private readonly Slider _threshold = new() { Minimum = Settings.MinThreshold, Maximum = Settings.MaxThreshold, IsDirectionReversed = true };
    private readonly TextBlock _status = new() { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 8, 0, 0) };
    private readonly List<double> _levels = [];
    private readonly CheckBox _read = Box("Lire et chercher dans les fichiers");
    private readonly CheckBox _write = Box("Créer, déplacer, renommer, copier");
    private readonly CheckBox _recycle = Box("Mettre à la Corbeille (avec confirmation)");
    private readonly CheckBox _music = Box("Piloter la musique de Spotify");
    private Microphone? _microphone;
    private string? _understood; // the last sentence understood, kept on screen

    public event Action<Settings>? Saved;

    public MicSetup(Settings current, Func<Task<Transcriber>> transcriber)
    {
        _transcriber = transcriber;
        Width = 360;
        foreach (var name in Microphone.Devices()) _devices.Items.Add(name);
        _devices.SelectedIndex = Math.Max(0, _devices.Items.IndexOf(current.Microphone));
        _devices.SelectionChanged += (_, _) => Start();
        _threshold.Value = current.Threshold;
        var save = new Button { Content = "Enregistrer", Margin = new Thickness(0, 10, 0, 0), HorizontalAlignment = HorizontalAlignment.Left };
        save.Click += (_, _) =>
        {
            Dispose();
            IsEnabled = false;
            Saved?.Invoke(new Settings(_devices.SelectedItem as string, _threshold.Value,
                _read.IsChecked == true, _write.IsChecked == true, _recycle.IsChecked == true, Confirmed: true,
                WatchDownloads: current.WatchDownloads, Music: _music.IsChecked == true));
        };
        _read.IsChecked = current.Read;
        _write.IsChecked = current.Write;
        _recycle.IsChecked = current.Recycle;
        _music.IsChecked = current.Music;
        var all = new Button { Content = "Tout cocher", Margin = new Thickness(0, 6, 0, 14), HorizontalAlignment = HorizontalAlignment.Left };
        all.Click += (_, _) => _read.IsChecked = _write.IsChecked = _recycle.IsChecked = _music.IsChecked = true;
        var privacy = new Button { Content = "Confidentialité du micro (Windows)", Margin = new Thickness(0, 8, 0, 0), HorizontalAlignment = HorizontalAlignment.Left };
        privacy.Click += (_, _) => Process.Start(new ProcessStartInfo("ms-settings:privacy-microphone") { UseShellExecute = true });
        Children.Add(Text("Ce que R2-D2 a le droit de faire"));
        Children.Add(_read);
        Children.Add(_write);
        Children.Add(_recycle);
        Children.Add(_music);
        Children.Add(all);
        Children.Add(Text("Réglage du micro"));
        Children.Add(_devices);
        Children.Add(Text("Parle : la barre doit bouger."));
        Children.Add(_level);
        Children.Add(_status);
        Children.Add(Text("Sensibilité (vers la droite : plus sensible)"));
        Children.Add(_threshold);
        Children.Add(privacy);
        Children.Add(save);
        Start();
    }

    // Listens with the chosen device; each sentence heard is shown and tunes the sensitivity.
    private void Start()
    {
        _microphone?.Dispose();
        _microphone = null;
        _levels.Clear();
        if (_devices.Items.Count == 0) { _status.Text = "Aucun micro détecté par Windows."; return; }
        try
        {
            var microphone = new Microphone(_devices.SelectedIndex, Settings.MinThreshold);
            microphone.Level += level => Dispatcher.InvokeAsync(() =>
            {
                _levels.Add(level);
                if (_levels.Count > 200) _levels.RemoveAt(0); // the last ten seconds
                _level.Value = Math.Min(1, Math.Sqrt(level * 10));
            });
            microphone.Heard += samples => Dispatcher.InvokeAsync(() => TrialAsync(microphone, samples));
            microphone.Start();
            _microphone = microphone;
            _status.Text = "Dis une phrase, par exemple « Liste mon Bureau », puis attends.";
            _understood = null;
        }
        // The audio library raises its own exception types.
        catch (Exception error)
        {
            _status.Text = "Micro inutilisable : " + error.Message;
        }
    }

    private async Task TrialAsync(Microphone microphone, float[] samples)
    {
        if (microphone != _microphone) return;
        microphone.Deaf = true;
        var threshold = Settings.Calibrate(_levels);
        try
        {
            _status.Text = "Je transcris…";
            var transcriber = await _transcriber();
            var text = await Task.Run(() => transcriber.TranscribeAsync(samples));
            if (text.Length > 0) _threshold.Value = threshold;
            _status.Text = _understood = TrialMessage.Next(text, _understood);
        }
        catch (Exception error)
        {
            _status.Text = "Transcription impossible : " + error.Message;
        }
        finally
        {
            microphone.Deaf = false;
        }
    }

    private static CheckBox Box(string label) => new() { Content = label, Foreground = Brushes.White };

    private static TextBlock Text(string text) => new() { Text = text, TextWrapping = TextWrapping.Wrap, Foreground = Brushes.White };

    public void Dispose()
    {
        _microphone?.Dispose();
        _microphone = null;
    }
}
