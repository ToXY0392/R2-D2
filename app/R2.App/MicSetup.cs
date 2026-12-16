using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using R2.Core;

namespace R2.App;

/// <summary>The microphone settings, shown as a card in the chat: device, level, trial sentence, sensitivity.</summary>
public sealed class MicSetup : StackPanel, IDisposable
{
    private readonly Func<Task<Transcriber>> _transcriber;
    private readonly ComboBox _devices = new() { Margin = new Thickness(0, 6, 0, 8) };
    private readonly ProgressBar _level = new() { Height = 8, Maximum = 1 };
    private readonly Slider _threshold = new() { Minimum = Settings.MinThreshold, Maximum = Settings.MaxThreshold, IsDirectionReversed = true };
    private readonly TextBlock _status = new() { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 8, 0, 0) };
    private readonly List<double> _levels = [];
    private Microphone? _microphone;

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
            Saved?.Invoke(new Settings(_devices.SelectedItem as string, _threshold.Value));
        };
        Children.Add(Text("Réglage du micro"));
        Children.Add(_devices);
        Children.Add(Text("Parle : la barre doit bouger."));
        Children.Add(_level);
        Children.Add(_status);
        Children.Add(Text("Sensibilité (vers la droite : plus sensible)"));
        Children.Add(_threshold);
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
            _status.Text = text.Length > 0 ? "J’ai compris : « " + text + " »\nSi c’est juste, clique sur Enregistrer." : "J’ai entendu un son, sans comprendre. Réessaie.";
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

    private static TextBlock Text(string text) => new() { Text = text, TextWrapping = TextWrapping.Wrap, Foreground = Brushes.White };

    public void Dispose()
    {
        _microphone?.Dispose();
        _microphone = null;
    }
}
