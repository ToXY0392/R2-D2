using System.IO;
using System.Net.Http;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using R2.Core;

namespace R2.App;

public partial class MainWindow : Window
{
    private readonly FileEngine _engine;
    private readonly ModelClient _client;
    private readonly FileTools _tools;
    private readonly Journal _journal;
    private readonly LmStudio _studio;
    private readonly DroidVoice _voice = new();
    // Raised when a new sentence replaces the one R2 is saying.
    private int _speech;
    private Microphone? _microphone;
    private Transcriber? _transcriber;
    private Task<Transcriber>? _loading;
    private MicSetup? _setup;
    private Settings? _settings = Settings.Load(Settings.DefaultFile);
    private bool _working, _speaking;
    // Confirmations shown in the chat and not answered yet.
    private readonly List<TaskCompletionSource<bool>> _waiting = [];

    public MainWindow()
    {
        InitializeComponent();
        // Old subtitles fade as they leave the top. Never while a card waits for the user, and not when everything fits.
        var fade = Scroll.OpacityMask;
        Scroll.OpacityMask = null;
        Scroll.ScrollChanged += (_, _) => Scroll.OpacityMask = Scroll.ScrollableHeight > 0 && _setup is null && _waiting.Count == 0 ? fade : null;
        // The wave keeps the same place on a small window and on a full screen.
        SizeChanged += (_, _) => Holo.WaveY = Math.Max(120, ActualHeight * .18);
        var data = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "R2");
        Directory.CreateDirectory(data);
        _journal = new Journal(Path.Combine(data, "journal.json"));
        _engine = new FileEngine(PathGuard.ForCurrentUser(), _journal, new WindowsRecycleBin(), Confirm);
        var http = new HttpClient { Timeout = TimeSpan.FromMinutes(3) };
        var url = Environment.GetEnvironmentVariable("R2_LMS") ?? "http://127.0.0.1:1234";
        var model = Environment.GetEnvironmentVariable("R2_MODEL") ?? "ministral-3-14b";
        _tools = new FileTools(_engine, UserFolders.SearchRoots) { Permissions = _settings ?? new Settings() };
        _client = new ModelClient(http, url, model, _tools, UserFolders.Places);
        _studio = new LmStudio(http, url, model, Environment.GetEnvironmentVariable("R2_LMS_KEY") ?? "ministral-3-14b-instruct-2512");
        Closing += (_, _) =>
        {
            _waiting.ForEach(w => w.TrySetResult(false));
            _microphone?.Dispose();
            _setup?.Dispose();
        };
        // The model is loaded as soon as the window opens, so the first request does not wait.
        Loaded += async (_, _) =>
        {
            Boot.Focus();
            // First launch: permissions and microphone come first.
            if (_settings is not { Confirmed: true }) ShowMicSetup();
            await RunAsync(async () => await EnsureModelAsync() ? "" : ModelMissing);
        };
    }

    // Called by the file engine on a worker thread, which waits for the buttons in the chat.
    private bool Confirm(string path)
    {
        var answer = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        Dispatcher.Invoke(() =>
        {
            _waiting.Add(answer);
            var yes = new Button { Content = "Mettre à la Corbeille", Margin = new Thickness(0, 8, 8, 0) };
            var no = new Button { Content = "Garder", Margin = new Thickness(0, 8, 0, 0) };
            var buttons = new StackPanel { Orientation = Orientation.Horizontal, Children = { yes, no } };
            var card = new StackPanel { Children = { Line("Mettre à la Corbeille ?\n" + path), buttons } };
            void Answer(bool accepted)
            {
                _waiting.Remove(answer);
                card.Children.Remove(buttons);
                card.Children.Add(Line(accepted ? "Accepté." : "Refusé, rien n’est supprimé."));
                answer.TrySetResult(accepted);
            }
            yes.Click += (_, _) => Answer(true);
            no.Click += (_, _) => Answer(false);
            Add(card, "R2Bubble", HorizontalAlignment.Left, "Yellow");
            var mood = DroidVoice.Of("curieux");
            Holo.Play(_voice.Speak(mood, "Corbeille ?", opening: false), mood);
        });
        return answer.Task.GetAwaiter().GetResult();
    }

    private void OnBoot(object sender, RoutedEventArgs e)
    {
        Boot.Visibility = Visibility.Collapsed;
        var mood = DroidVoice.Of("joie");
        if (!_speaking) Holo.Play(_voice.Speak(mood, "bonjour", opening: true), mood);
        Input.Focus();
    }

    private async void OnSend(object sender, RoutedEventArgs e) => await SendAsync();

    private async void OnKey(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter) await SendAsync();
    }

    private async Task SendAsync()
    {
        var text = Input.Text.Trim();
        if (text.Length == 0 || !SendButton.IsEnabled) return;
        Input.Clear();
        Add(Line(text), "UserBubble", HorizontalAlignment.Right);
        await RunAsync(async () => await EnsureModelAsync() ? await _client.AskAsync(text) : ModelMissing);
    }

    private async void OnUndo(object sender, RoutedEventArgs e) => await RunAsync(() => Task.FromResult(_engine.Undo()));

    private string ModelMissing => "HUMEUR: triste\nLe modèle n’est pas disponible. Ouvre LM Studio et vérifie que Ministral est téléchargé.\n" + _studio.LastError;

    private async Task<bool> EnsureModelAsync()
    {
        if (await _studio.IsReadyAsync()) return true;
        await Dispatcher.InvokeAsync(() => Busy.Text = "R2-D2 démarre LM Studio et charge le modèle, patiente…");
        var ready = await _studio.EnsureAsync();
        await Dispatcher.InvokeAsync(() => Busy.Text = "R2-D2 réfléchit…");
        return ready;
    }

    // The latest changes, shown in the chat like everything else.
    private void OnJournal(object sender, RoutedEventArgs e)
    {
        static string Describe(Change c) => c.At.ToLocalTime().ToString("dd/MM HH:mm") + "  " + c.Kind switch
        {
            ChangeKind.CreateFolder => "Dossier créé : " + c.Source,
            ChangeKind.CreateFile => "Fichier créé : " + c.Source,
            ChangeKind.Copy => "Copié : " + c.Source + " → " + c.Destination,
            ChangeKind.Move => "Déplacé : " + c.Source + " → " + c.Destination,
            _ => "Mis à la Corbeille : " + c.Source
        } + (c.Undone ? "  (annulé)" : "");
        var lines = _journal.Changes.TakeLast(15).Reverse().Select(Describe).ToList();
        Add(Line(lines.Count == 0 ? "Journal vide." : "Dernières actions :\n" + string.Join('\n', lines)), "R2Bubble", HorizontalAlignment.Left);
    }

    // The button switches continuous listening on and off.
    private async void OnListen(object sender, RoutedEventArgs e)
    {
        if (_microphone is not null)
        {
            StopListening();
            return;
        }
        CloseMicSetup();
        ListenButton.IsEnabled = false;
        ShowListening("Préparation…");
        try
        {
            await LoadTranscriberAsync();
            var settings = _settings ?? new Settings();
            var device = Math.Max(0, Microphone.Devices().ToList().IndexOf(settings.Microphone ?? ""));
            var microphone = new Microphone(device, settings.Threshold) { Deaf = _working || _speaking };
            microphone.Heard += samples => Dispatcher.InvokeAsync(() => OnHeardAsync(microphone, samples));
            microphone.Hearing += hearing => Dispatcher.InvokeAsync(() => ShowListening(hearing ? "Je t’entends…" : Listening));
            var loudest = 0.0;
            microphone.Level += level =>
            {
                loudest = Math.Max(loudest, level);
                // The square root makes a quiet voice visible.
                Dispatcher.InvokeAsync(() => Level.Value = Math.Min(1, Math.Sqrt(level * 10)));
            };
            microphone.Start();
            _microphone = microphone;
            Level.Visibility = Visibility.Visible;
            var mood = DroidVoice.Of("curieux");
            if (!_speaking) Holo.Play(_voice.Speak(mood, "oui", opening: false), mood);
            _ = WarnIfSilentAsync(microphone, () => loudest);
            ShowListening(Listening);
        }
        // The audio and speech libraries raise their own exception types: any failure is shown.
        catch (Exception error)
        {
            ShowListening("Écouter");
            Add(Line("Écoute impossible : " + error.Message), "R2Bubble", HorizontalAlignment.Left, "Yellow");
        }
        finally
        {
            ListenButton.IsEnabled = true;
        }
    }

    private async Task WarnIfSilentAsync(Microphone microphone, Func<double> loudest)
    {
        await Task.Delay(TimeSpan.FromSeconds(10));
        if (microphone != _microphone || loudest() >= (_settings ?? new Settings()).Threshold) return;
        Add(Line("Je n’entends presque rien. Ouvre « Réglages » pour choisir l’entrée et régler la sensibilité."), "R2Bubble", HorizontalAlignment.Left, "Yellow");
    }

    private async Task OnHeardAsync(Microphone microphone, float[] samples)
    {
        if (microphone != _microphone || _working) return;
        microphone.Deaf = true;
        try
        {
            ShowListening("Je transcris…");
            var text = await Task.Run(() => _transcriber!.TranscribeAsync(samples));
            if (microphone == _microphone) ShowListening(Listening);
            if (text.Length == 0) Add(Line("Je n’ai pas compris."), "R2Bubble", HorizontalAlignment.Left);
            if (text.Length == 0 || microphone != _microphone || _working) return;
            Add(Line(text), "UserBubble", HorizontalAlignment.Right);
            await RunAsync(async () => await EnsureModelAsync() ? await _client.AskAsync(text) : ModelMissing);
        }
        catch (Exception error)
        {
            Add(Line("Transcription impossible : " + error.Message), "R2Bubble", HorizontalAlignment.Left, "Yellow");
        }
        finally
        {
            Hearing();
        }
    }

    private const string Listening = "J’écoute (arrêter)";

    // The microphone turns yellow while R2 listens, and the empty field says what it is doing.
    private void ShowListening(string state)
    {
        var off = state == "Écouter";
        ListenButton.Foreground = (Brush)FindResource(off ? "Holo" : "Yellow");
        ListenButton.ToolTip = state;
        AutomationProperties.SetName(ListenButton, state);
        Hint.Text = off ? "Écris à R2-D2…" : state;
    }

    // R2 does not listen to itself.
    private void Hearing()
    {
        if (_microphone is not null) _microphone.Deaf = _working || _speaking;
    }

    private void StopListening()
    {
        _microphone?.Dispose();
        _microphone = null;
        ShowListening("Écouter");
        Level.Visibility = Visibility.Collapsed;
    }

    // The speech model is loaded once, on first use.
    private async Task<Transcriber> LoadTranscriberAsync()
    {
        if (_loading is null || _loading.IsFaulted) _loading = Task.Run(() => new Transcriber(Transcriber.DefaultModel));
        return _transcriber = await _loading;
    }

    private void OnMicSetup(object sender, RoutedEventArgs e) => ShowMicSetup();

    private void ShowMicSetup()
    {
        StopListening();
        CloseMicSetup();
        var setup = new MicSetup(_settings ?? new Settings(), LoadTranscriberAsync);
        setup.Saved += settings =>
        {
            _settings = settings;
            _tools.Permissions = settings;
            try
            {
                settings.Save(Settings.DefaultFile);
                Add(Line("Réglage enregistré. Clique sur le micro pour me parler."), "R2Bubble", HorizontalAlignment.Left);
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException)
            {
                Add(Line("Réglage non enregistré : " + error.Message), "R2Bubble", HorizontalAlignment.Left, "Yellow");
            }
            _setup = null;
        };
        _setup = setup;
        Add(setup, "R2Bubble", HorizontalAlignment.Left, "Yellow");
    }

    private void CloseMicSetup()
    {
        if (_setup is null) return;
        _setup.Dispose();
        _setup.IsEnabled = false;
        _setup = null;
    }

    private void OnMute(object sender, RoutedEventArgs e)
    {
        _voice.Muted = !_voice.Muted;
        if (_voice.Muted) _voice.Stop();
        MuteButton.Tag = Geometry.Parse(_voice.Muted
            ? "M4,9 H8 L13,5 V19 L8,15 H4 Z M16,9 L21,15 M21,9 L16,15"
            : "M4,9 H8 L13,5 V19 L8,15 H4 Z M16,9 A4,4 0 0 1 16,15 M18.5,6.5 A7.5,7.5 0 0 1 18.5,17.5");
        MuteButton.ToolTip = _voice.Muted ? "Activer le son" : "Couper le son";
        AutomationProperties.SetName(MuteButton, (string)MuteButton.ToolTip);
    }

    private void OnNew(object sender, RoutedEventArgs e)
    {
        _speech++;
        CloseMicSetup();
        _voice.Stop();
        _speaking = false;
        Hearing();
        _client.Reset();
        Thread.Children.Clear();
        Input.Focus();
    }

    // One request at a time, away from the UI thread.
    private async Task RunAsync(Func<Task<string>> work)
    {
        SetBusy(true);
        _speech++;
        _speaking = false;
        try
        {
            var reply = await Task.Run(work);
            SetBusy(false);
            await SayAsync(reply);
        }
        catch (Exception e) when (e is FileRefusedException or IOException or UnauthorizedAccessException)
        {
            Add(Line(e.Message), "R2Bubble", HorizontalAlignment.Left, "Yellow");
        }
        catch (Exception e) when (e is HttpRequestException or TaskCanceledException)
        {
            Add(Line("Le modèle ne répond pas. Vérifie que LM Studio est lancé avec Ministral chargé.\n" + e.Message), "R2Bubble", HorizontalAlignment.Left, "Yellow");
        }
        finally
        {
            SetBusy(false);
        }
    }

    private void SetBusy(bool busy)
    {
        SendButton.IsEnabled = UndoButton.IsEnabled = NewButton.IsEnabled = !busy;
        _working = busy;
        Hearing();
        Busy.Visibility = busy ? Visibility.Visible : Visibility.Collapsed;
        if (!busy) Input.Focus();
    }

    private static TextBlock Line(string text) => new() { Text = text, TextWrapping = TextWrapping.Wrap };

    // Sentences are plain subtitles; only the cards (settings, confirmations) have a frame.
    private void Add(UIElement content, string background, HorizontalAlignment side, string? border = null)
    {
        if (content is TextBlock sentence)
        {
            var own = side == HorizontalAlignment.Right;
            sentence.Foreground = (Brush)FindResource(own ? "Holo" : "Yellow");
            sentence.FontSize = own ? 15 : 18;
            sentence.TextAlignment = TextAlignment.Center;
            sentence.Margin = new Thickness(0, own ? 10 : 0, 0, 8);
            Thread.Children.Add(sentence);
            Scroll.ScrollToEnd();
            return;
        }
        Thread.Children.Add(new Border
        {
            Child = content,
            Background = (Brush)FindResource(background),
            BorderBrush = border is null ? null : (Brush)FindResource(border),
            BorderThickness = new Thickness(border is null ? 0 : 1),
            CornerRadius = new CornerRadius(8),
            Padding = new Thickness(12, 8, 12, 8),
            Margin = new Thickness(0, 0, 0, 10),
            HorizontalAlignment = HorizontalAlignment.Center
        });
        Scroll.ScrollToEnd();
    }

    // R2 says the reply sentence by sentence: beeps, wave, and subtitles appearing word by word.
    private async Task SayAsync(string reply)
    {
        var speech = ++_speech;
        _speaking = true;
        Hearing();
        var found = Regex.Match(reply, @"HUMEUR\s*:\s*(\w+)");
        var mood = DroidVoice.Of(found.Success ? NameResolver.Flat(found.Groups[1].Value) : "curieux");
        var lines = Subtitle.Clean(Regex.Replace(reply, @"(?m)^\W*HUMEUR\s*:.*$", ""))
            .Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        for (var i = 0; i < lines.Length && speech == _speech; i++)
        {
            var words = lines[i].Split(' ').Select(word => new Run(word + " ") { Foreground = Brushes.Transparent }).ToList();
            var subtitle = new TextBlock { TextWrapping = TextWrapping.Wrap, TextAlignment = TextAlignment.Center, FontSize = 19, FontWeight = FontWeights.SemiBold };
            subtitle.Inlines.AddRange(words);
            subtitle.Margin = new Thickness(0, 0, 0, 8);
            Thread.Children.Add(subtitle);
            Scroll.ScrollToEnd();

            var samples = _voice.Speak(mood, lines[i], opening: i == 0);
            Holo.Play(samples, mood);
            var pause = TimeSpan.FromSeconds(Math.Max(.4, samples.Length / (double)DroidVoice.Rate) / words.Count);
            foreach (var word in words)
            {
                word.Foreground = (Brush)FindResource("Yellow");
                if (speech == _speech) await Task.Delay(pause);
            }
        }
        if (speech != _speech) return;
        // Leave the last beep and its echo fade before listening again.
        await Task.Delay(600);
        if (speech != _speech) return;
        _speaking = false;
        Hearing();
    }
}
