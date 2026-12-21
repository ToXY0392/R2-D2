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

    private readonly CheckBox _mute = Box("Couper le son de R2");
    private Settings _current;

    /// <summary>Raised at every change: there is no button to save.</summary>
    public event Action<Settings>? Saved;

    public MicSetup(Settings current, Func<Task<Transcriber>> transcriber, bool muted, Action<bool> mute)
    {
        _transcriber = transcriber;
        _current = current;
        foreach (var name in Microphone.Devices()) _devices.Items.Add(name);
        _devices.SelectedIndex = Math.Max(0, _devices.Items.IndexOf(current.Microphone));
        _threshold.Value = current.Threshold;
        _read.IsChecked = current.Read;
        _write.IsChecked = current.Write;
        _recycle.IsChecked = current.Recycle;
        _music.IsChecked = current.Music;
        _mute.IsChecked = muted;

        foreach (var box in new[] { _read, _write, _recycle, _music })
        {
            box.Checked += (_, _) => Keep();
            box.Unchecked += (_, _) => Keep();
        }
        _devices.SelectionChanged += (_, _) => { Keep(); Start(); };
        _threshold.ValueChanged += (_, _) => Keep();
        _mute.Checked += (_, _) => mute(true);
        _mute.Unchecked += (_, _) => mute(false);

        var all = new Button { Content = "Tout cocher", Margin = new Thickness(0, 6, 0, 0), HorizontalAlignment = HorizontalAlignment.Left };
        all.Click += (_, _) => _read.IsChecked = _write.IsChecked = _recycle.IsChecked = true;
        var privacy = new Button { Content = "Confidentialité du micro (Windows)", Margin = new Thickness(0, 10, 0, 0), HorizontalAlignment = HorizontalAlignment.Left };
        privacy.Click += (_, _) => Process.Start(new ProcessStartInfo("ms-settings:privacy-microphone") { UseShellExecute = true });

        (string Name, StackPanel Page)[] pages =
        [
            ("Droits", Column(Text("Ce que R2-D2 a le droit de faire"), _read, _write, _recycle, all)),
            ("Micro", Column(_devices, Text("Parle : la barre doit bouger."), _level, _status, Text("Sensibilité (vers la droite : plus sensible)"), _threshold, privacy)),
            ("Son", Column(_mute)),
            ("Comptes", Column(_music, Text("Spotify est piloté par les touches multimédia de Windows : aucun compte à relier."), Text("Messagerie : bientôt."))),
            ("Général", Column(Text("Surveillance des téléchargements et démarrage avec Windows : bientôt."))),
            ("Modèle", Column(Text("Modèle de langage : Ministral 3 14B"), Text("Moteur : LM Studio"), Text("Reconnaissance vocale : Whisper large-v3-turbo")))
        ];
        var tabs = new WrapPanel { Margin = new Thickness(0, 0, 0, 14) };
        var page = new ContentControl { Focusable = false, MinHeight = 260, Content = pages[0].Page };
        foreach (var (name, content) in pages)
        {
            var tab = new Button { Content = name, Padding = new Thickness(10, 5, 10, 5), Margin = new Thickness(0, 0, 6, 6) };
            tab.Click += (_, _) =>
            {
                page.Content = content;
                foreach (Button other in tabs.Children) other.SetResourceReference(Control.ForegroundProperty, other == tab ? "Yellow" : "Text");
                // The microphone listens only while its tab is shown.
                if (name == "Micro") Start();
                else Dispose();
            };
            tabs.Children.Add(tab);
        }
        ((Button)tabs.Children[0]).SetResourceReference(Control.ForegroundProperty, "Yellow");
        Children.Add(tabs);
        Children.Add(page);
    }

    private static StackPanel Column(params UIElement[] children)
    {
        var column = new StackPanel();
        foreach (var child in children) column.Children.Add(child);
        return column;
    }

    private void Keep() => Saved?.Invoke(_current = _current with
    {
        Microphone = _devices.SelectedItem as string, Threshold = _threshold.Value, Confirmed = true,
        Read = _read.IsChecked == true, Write = _write.IsChecked == true, Recycle = _recycle.IsChecked == true, Music = _music.IsChecked == true
    });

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
