using System.IO;
using System.Net.Http;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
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
    // Copies and moves under way, with their line once they last long enough to have one.
    private readonly List<(Operation Operation, DateTime Since, OperationLine? Line)> _operations = [];
    private readonly DispatcherTimer _follow = new() { Interval = TimeSpan.FromMilliseconds(200) };
    // Raised when a new sentence replaces the one R2 is saying.
    private int _speech;
    private Microphone? _microphone;
    private Transcriber? _transcriber;
    private Task<Transcriber>? _loading;
    private MicSetup? _setup;
    private ModelSetup? _models;
    private Settings? _settings = Settings.Load(Settings.DefaultFile);
    private bool _working, _speaking;
    // The sentence being dictated, rewritten as it is heard.
    private TextBlock? _draft;
    private Task _preview = Task.CompletedTask;
    private CancellationTokenSource _previewing = new();
    private Transcriber? _quick;
    private Task? _speechReady;
    // True while a click on the microphone waits for the speech models.
    private bool _preparing;
    // Confirmations shown in the chat and not answered yet.
    private readonly List<TaskCompletionSource<bool>> _waiting = [];

    public MainWindow()
    {
        InitializeComponent();
        // Old subtitles fade as they rise. Never while a card waits for the user.
        var fade = Scroll.OpacityMask;
        Scroll.ScrollChanged += (_, _) => Scroll.OpacityMask = _waiting.Count == 0 ? fade : null;
        Thread.LayoutUpdated += (_, _) => Recede();
        // The start-up screen says when it is over.
        Startup.Done += () => OnBoot(this, new RoutedEventArgs());
        BuildSignal();
        SpaceLabels();
        Player.Colour = () => Deck.Colour;
        BuildCards();
        CompositionTarget.Rendering += (_, _) => { if (GlowFrame.Colour.Color != Deck.Colour) GlowFrame.Colour.Color = Deck.Colour; };
        Arrive(Player, 30, 0);
        Arrive(TaskKey, -20, 0);
        Arrive(TaskList, 0, -10);
        // Closing the settings releases the microphone tried there, and keeps a first run from coming back.
        SettingsWindow.Closed += () =>
        {
            CloseMicSetup();
            if (_settings is not { Confirmed: true }) Save((_settings ?? new Settings()) with { Confirmed = true });
        };
        Thread.LayoutUpdated += (_, _) => Hello.Visibility = Thread.Children.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        Deck.State = () => _preparing ? HoloDeck.Preparing : _microphone is null && Running() is { } running ? running : _working ? "CALCUL EN COURS" : _speaking ? "TRANSMISSION" : _microphone is not null ? "RÉCEPTION" : "EN ATTENTE";
        var data = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "R2");
        Directory.CreateDirectory(data);
        _journal = new Journal(Path.Combine(data, "journal.json"));
        Explorer.Attach(_journal, Follow);
        _engine = new FileEngine(PathGuard.ForCurrentUser(), _journal, new WindowsRecycleBin(), Confirm) { Started = Follow };
        _follow.Tick += (_, _) => ShowOperations();
        var http = new HttpClient { Timeout = TimeSpan.FromMinutes(3) };
        var url = Environment.GetEnvironmentVariable("R2_LMS") ?? "http://127.0.0.1:1234";
        var model = Environment.GetEnvironmentVariable("R2_MODEL") ?? "ministral-3-14b";
        _tools = new FileTools(_engine, UserFolders.SearchRoots) { Permissions = _settings ?? new Settings(), Display = (name, text) => Dispatcher.Invoke(() => ShowMarkdown(name, text)) };
        _client = new ModelClient(http, url, model, _tools, UserFolders.Places);
        _studio = new LmStudio(http, url, model, Environment.GetEnvironmentVariable("R2_LMS_KEY") ?? "ministral-3-14b-instruct-2512");
        Closing += (_, _) =>
        {
            _waiting.ForEach(w => w.TrySetResult(false));
            _microphone?.Dispose();
            _setup?.Dispose();
            _models?.Stop();
            // An unfinished copy is removed before the window goes.
            _operations.ForEach(o => o.Operation.Stop());
            SpinWait.SpinUntil(() => _operations.All(o => o.Operation.Outcome is not null), 3000);
        };
        // The model is loaded as soon as the window opens, so the first request does not wait.
        Loaded += async (_, _) =>
        {
            Boot.Focus();
            // First launch: permissions and microphone come first.
            if (_settings is not { Confirmed: true }) ShowMicSetup();
            if (_settings?.Music == true) Player.Visibility = Visibility.Visible;
            ShowModelSetup();
            // A failure stays silent here: the click on the microphone tries again and says why.
            if (File.Exists(Transcriber.DefaultModel)) _ = LoadSpeechAsync();
            // Without a model there is nothing to load: the card says what to do.
            if (_models is null || ModelDownload.Language.Present) await RunAsync(async () => await EnsureModelAsync() ? "" : ModelMissing);
        };
    }

    // Called by the file engines on their working thread.
    private void Follow(Operation operation) => Dispatcher.BeginInvoke(() =>
    {
        _operations.Add((operation, DateTime.UtcNow, null));
        _follow.Start();
    });

    // A short operation shows nothing.
    private void ShowOperations()
    {
        for (var i = _operations.Count - 1; i >= 0; i--)
        {
            var (operation, since, line) = _operations[i];
            if (line is null && operation.Outcome is null && DateTime.UtcNow - since > TimeSpan.FromMilliseconds(500))
            {
                _operations[i] = (operation, since, line = new OperationLine(operation));
                // In the conversation, on R2-D2's side: the copy runs in the background while you go on talking.
                // On a card, only to stand out from the sentences.
                Thread.Children.Add(Plaque(line, HorizontalAlignment.Left));
                Scroll.ScrollToEnd();
            }
            line?.Refresh();
            if (line is not null && !_tray.Exists(t => t.Operation == operation))
            {
                var item = new OperationLine(operation) { Margin = new Thickness(0, 10, 0, 0) };
                _tray.Add((operation, item));
                TaskItems.Children.Add(item);
            }
            if (operation.Outcome is not null) _operations.RemoveAt(i);
        }
        ShowTasks();
        if (_operations.Count == 0) _follow.Stop();
    }

    // The further up a line is, the smaller and the closer to the middle: the recession of a film's opening.
    // Only the drawing is scaled, so the layout, the links and the keys stay where they are expected.
    private const double Far = .72;

    private void Recede()
    {
        if (Scroll.ViewportHeight <= 0) return;
        foreach (FrameworkElement line in Thread.Children)
        {
            var offset = VisualTreeHelper.GetOffset(line); // where the layout put it, whatever it is drawn like
            var at = Thread.TranslatePoint(new Point(0, offset.Y + line.ActualHeight / 2), Scroll);
            var scale = Far + (1 - Far) * Math.Clamp(at.Y / Scroll.ViewportHeight, 0, 1);
            if (line.RenderTransform is not ScaleTransform transform || transform.IsFrozen) line.RenderTransform = transform = new ScaleTransform();
            // Around the middle of the conversation, not of the line, so both sides draw closer together.
            transform.CenterX = Thread.ActualWidth / 2 - offset.X;
            transform.CenterY = line.ActualHeight / 2;
            transform.ScaleX = transform.ScaleY = scale;
        }
    }

    // The indicator of the header: how many tasks run and how far they are; finished ones stay until the list is closed.
    private readonly List<(Operation Operation, OperationLine Line)> _tray = [];

    private void ShowTasks()
    {
        _tray.ForEach(t => t.Line.Refresh());
        TaskKey.Visibility = _tray.Count == 0 ? Visibility.Collapsed : Visibility.Visible;
        if (_tray.Count == 0) { TaskList.Visibility = Visibility.Collapsed; return; }
        var running = _tray.Count(t => t.Operation.Outcome is null);
        TaskLabel.Text = running switch { 0 => "Tâches terminées", 1 => "1 tâche en cours", _ => running + " tâches en cours" };
        TaskBar.Value = _tray.Average(t => t.Operation.Outcome is null ? t.Operation.Fraction : 1);
    }

    private void OnTasks(object sender, RoutedEventArgs e)
    {
        if (TaskList.Visibility != Visibility.Visible) { TaskList.Visibility = Visibility.Visible; return; }
        TaskList.Visibility = Visibility.Collapsed;
        foreach (var done in _tray.Where(t => t.Operation.Outcome is not null).ToList())
        {
            TaskItems.Children.Remove(done.Line);
            _tray.Remove(done);
        }
        ShowTasks();
    }

    private void BuildSignal()
    {
        int[] heights = [6, 10, 13, 16, 13, 10, 6];
        for (var i = 0; i < heights.Length; i++)
        {
            var scale = new ScaleTransform(1, .2);
            Signal.Children.Add(new System.Windows.Shapes.Rectangle { Width = 2, Height = heights[i], Margin = new Thickness(1, 0, 1, 0), RenderTransform = scale, RenderTransformOrigin = new Point(.5, .5), Fill = (Brush)FindResource("Yellow") });
            if (SystemParameters.ClientAreaAnimation)
                scale.BeginAnimation(ScaleTransform.ScaleYProperty, new DoubleAnimation(.2, 1, TimeSpan.FromMilliseconds(450)) { AutoReverse = true, RepeatBehavior = RepeatBehavior.Forever, BeginTime = TimeSpan.FromMilliseconds(i * 90) });
            else scale.ScaleY = .7;
        }
    }

    // A card on the conversation, only to stand out from the sentences: a dark plate with a thin line.
    // A markdown file, shown in the chat on R2's side.
    private void ShowMarkdown(string name, string markdown) => Thread.Children.Add(new MarkdownCard(name, markdown));

    private static Border Plaque(UIElement content, HorizontalAlignment side) => new()
    {
        Child = content, HorizontalAlignment = side, MaxWidth = 540, Padding = new Thickness(16, 10, 16, 10), Margin = new Thickness(0, 14, 0, 22),
        Background = new SolidColorBrush(Color.FromArgb(0xE0, 0x02, 0x05, 0x10)), BorderBrush = new SolidColorBrush(Color.FromArgb(0x48, 0x6F, 0xD8, 0xFF)), BorderThickness = new Thickness(1),
    };

    // What the console says while a long operation runs.
    private string? Running()
    {
        var shown = _operations.FirstOrDefault(o => o.Line is not null && o.Operation.Outcome is null).Operation;
        return shown is null ? null : $"{shown.Verb.ToUpperInvariant()} {shown.Fraction:P0}";
    }

    // Called by the file engine on a worker thread, which waits for the buttons in the chat.
    private static readonly string[] Grumbles =
    [
        "Encore du ménage… Je peux le jeter ?",
        "Bip. Vous voulez que je jette ça, vraiment ?",
        "Je range, je range… et maintenant je jette. Je peux ?",
        "Soit. Mais c’est vous qui décidez, pas moi.",
    ];

    private bool Confirm(string path)
    {
        var answer = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        Dispatcher.Invoke(() =>
        {
            _waiting.Add(answer);
            // Two lines in the text, like the progress of a copy: what, then two keys under it.
            var yes = new Button { Content = "METTRE À LA CORBEILLE", Style = (Style)FindResource("PlateMain"), Margin = new Thickness(0, 0, 16, 0) };
            var no = new Button { Content = "ANNULER", Style = (Style)FindResource("PlateOther") };
            var keys = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 14, 0, 0), Children = { yes, no } };
            var line = new TextBlock { TextWrapping = TextWrapping.Wrap, TextAlignment = TextAlignment.Center, FontSize = 15, ToolTip = path };
            line.Inlines.Add(new Run(Path.GetFileName(path)) { Foreground = (Brush)FindResource("Text") });
            var ask = new StackPanel { Children = { line, keys } };
            // The keys slide up and appear, then the first key breathes gently until he gets an answer.
            keys.RenderTransform = new TranslateTransform(0, 10);
            keys.Opacity = 0;
            keys.RenderTransform.BeginAnimation(TranslateTransform.YProperty, Motion(0, 380, new CubicEase { EasingMode = EasingMode.EaseOut }));
            var appear = Motion(1, 380);
            appear.Completed += (_, _) =>
            {
                keys.BeginAnimation(OpacityProperty, null);
                keys.Opacity = 1;
                if (answer.Task.IsCompleted) return;
                yes.BeginAnimation(OpacityProperty, new DoubleAnimation(.6, 1, TimeSpan.FromMilliseconds(900)) { AutoReverse = true, RepeatBehavior = RepeatBehavior.Forever, EasingFunction = new SineEase() });
            };
            keys.BeginAnimation(OpacityProperty, appear);
            void Answer(bool accepted)
            {
                _waiting.Remove(answer);
                yes.BeginAnimation(OpacityProperty, null);
                ask.Children.Remove(keys);
                line.Inlines.Add(new Run(accepted ? "   Accepté." : "   Refusé, rien n’est supprimé.") { Foreground = new SolidColorBrush(accepted ? Color.FromRgb(0x7C, 0xE3, 0x8B) : Color.FromRgb(0xFF, 0x8A, 0x65)), FontWeight = FontWeights.Bold });
                answer.TrySetResult(accepted);
            }
            yes.Click += (_, _) => Answer(true);
            no.Click += (_, _) => Answer(false);
            // He grumbles before he asks: throwing things away is never his favourite job. The card sits right under his sentence.
            var grumble = Grumbles[Random.Shared.Next(Grumbles.Length)];
            Add(Line(grumble), HorizontalAlignment.Left);
            Thread.Children.Add(Plaque(ask, HorizontalAlignment.Center));
            Scroll.ScrollToEnd();
            var mood = DroidVoice.Of("colere");
            Deck.Play(_voice.Speak(mood, grumble, opening: false), mood);
        });
        return answer.Task.GetAwaiter().GetResult();
    }

    private void OnBoot(object sender, RoutedEventArgs e)
    {
        if (!Boot.IsHitTestVisible) return;
        Boot.IsHitTestVisible = Boot.Focusable = false;
        Startup.Stop();
        var fade = Motion(0, 450);
        fade.Completed += (_, _) => Boot.Visibility = Visibility.Collapsed;
        Boot.BeginAnimation(OpacityProperty, fade);
        var mood = DroidVoice.Of("joie");
        if (!_speaking) Deck.Play(_voice.Speak(mood, "bonjour", opening: true), mood);
        Input.Focus();
    }

    private async void OnSend(object sender, RoutedEventArgs e) => await SendAsync();

    private async void OnKey(object sender, KeyEventArgs e)
    {
        // Enter sends; Shift+Enter starts a new line.
        if (e.Key != Key.Enter || Keyboard.Modifiers.HasFlag(ModifierKeys.Shift)) return;
        e.Handled = true;
        await SendAsync();
    }

    private async Task SendAsync()
    {
        var text = Input.Text.Trim();
        if (text.Length == 0 || !SendButton.IsEnabled || _leaving) return;
        _leaving = true;
        await FadeInputAsync();
        _leaving = false;
        // A typed message replaces the one being dictated.
        if (_microphone is not null) StopListening();
        Add(Line(text), HorizontalAlignment.Right);
        await RunAsync(async () => await EnsureModelAsync() ? await _client.AskAsync(text) : ModelMissing);
    }

    private async void OnUndo(object sender, RoutedEventArgs e) => await RunAsync(() => Task.FromResult(_engine.Undo()));

    private string ModelMissing => "HUMEUR: triste\nLe modèle n’est pas disponible. Ouvre LM Studio et vérifie que Ministral est téléchargé.\n" + _studio.LastError;

    private async Task<bool> EnsureModelAsync()
    {
        if (await _studio.IsReadyAsync()) return true;
        await Dispatcher.InvokeAsync(() => Busy.Visibility = Visibility.Visible);
        var ready = await _studio.EnsureAsync();
        await Dispatcher.InvokeAsync(() => Busy.Visibility = Visibility.Collapsed);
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
        Add(Line(lines.Count == 0 ? "Journal vide." : "Dernières actions :\n" + string.Join('\n', lines)), HorizontalAlignment.Left);
    }

    // A first click records, a second one sends what was said. Silences never cut anything.
    private async void OnListen(object sender, RoutedEventArgs e)
    {
        if (_microphone is not null)
        {
            await SendTakeAsync(_microphone);
            return;
        }
        CloseMicSetup();
        ListenButton.IsEnabled = false;
        ShowListening("Je prépare mes capteurs…");
        _preparing = true;
        try
        {
            await LoadSpeechAsync();
            var settings = _settings ?? new Settings();
            var device = Math.Max(0, Microphone.Devices().ToList().IndexOf(settings.Microphone ?? ""));
            var microphone = new Microphone(device, settings.Threshold, manual: true);
            var loudest = 0.0;
            microphone.Level += level =>
            {
                loudest = Math.Max(loudest, level);
                // The square root makes a quiet voice visible.
                Dispatcher.InvokeAsync(() => Deck.Level = Math.Min(1, Math.Sqrt(level * 10)));
            };
            microphone.Partial += samples => Dispatcher.InvokeAsync(() =>
            {
                // One preview at a time: a slow PC skips some instead of falling behind.
                if (microphone == _microphone && _preview.IsCompleted) _preview = PreviewAsync(samples);
            });
            // R2 stops talking when he is asked to listen.
            _speech++;
            _speaking = false;
            _voice.Stop();
            microphone.Start();
            _microphone = microphone;
            // No beep here: the microphone would record it with the sentence.
            _ = WarnIfSilentAsync(microphone, () => loudest);
            ShowListening(Listening);
        }
        // The audio and speech libraries raise their own exception types: any failure is shown.
        catch (Exception error)
        {
            ShowListening("Écouter");
            Add(Line("Écoute impossible : " + error.Message), HorizontalAlignment.Left);
        }
        finally
        {
            _preparing = false;
            ListenButton.IsEnabled = true;
        }
    }

    // Both speech models, loaded once. Started with the window, so the first click rarely waits.
    private Task LoadSpeechAsync()
    {
        if (_speechReady is null || _speechReady.IsFaulted) _speechReady = Load();
        return _speechReady;

        async Task Load()
        {
            await LoadTranscriberAsync();
            // Without the small model the preview uses the large one, a few seconds behind.
            if (File.Exists(Transcriber.PreviewModel)) _quick = await Task.Run(() => new Transcriber(Transcriber.PreviewModel));
        }
    }

    private async Task WarnIfSilentAsync(Microphone microphone, Func<double> loudest)
    {
        await Task.Delay(TimeSpan.FromSeconds(10));
        if (microphone != _microphone || loudest() >= (_settings ?? new Settings()).Threshold) return;
        Add(Line("Je n’entends presque rien. Ouvre « Réglages » pour choisir l’entrée et régler la sensibilité."), HorizontalAlignment.Left);
    }

    private async Task SendTakeAsync(Microphone microphone)
    {
        if (_working) return;
        microphone.Dispose();
        var samples = microphone.Take();
        _microphone = null;
        Deck.Level = 0;
        var conversation = _speech;
        ListenButton.IsEnabled = SendButton.IsEnabled = false;
        ShowListening("Je transcris…");
        var text = "";
        try
        {
            _previewing.Cancel();
            await _preview;
            if (samples.Length > 0) text = await Task.Run(() => _transcriber!.TranscribeAsync(samples));
            if (text.Length == 0) Add(Line("Je n’ai pas compris."), HorizontalAlignment.Left);
        }
        catch (Exception error)
        {
            Add(Line("Transcription impossible : " + error.Message), HorizontalAlignment.Left);
        }
        finally
        {
            DropDraft();
            ShowListening("Écouter");
            ListenButton.IsEnabled = SendButton.IsEnabled = true;
        }
        // A new conversation started meanwhile: the sentence belongs to the old one.
        if (text.Length == 0 || conversation != _speech) return;
        Add(Line(text), HorizontalAlignment.Right);
        await RunAsync(async () => await EnsureModelAsync() ? await _client.AskAsync(text) : ModelMissing);
    }

    private async Task PreviewAsync(float[] samples)
    {
        _previewing = new CancellationTokenSource();
        var cancel = _previewing.Token;
        try
        {
            var text = await Task.Run(() => (_quick ?? _transcriber!).TranscribeAsync(samples, cancel));
            if (cancel.IsCancellationRequested || text.Length == 0) return;
            if (_draft is null)
            {
                _draft = Line(text);
                Add(_draft, HorizontalAlignment.Right);
                _draft.Opacity = .6;
            }
            else _draft.Text = text;
            // What he hears is also written in the bar, after the meter.
            Hint.Text = text;
            Scroll.ScrollToEnd();
        }
        // Only a preview: the final transcription reports what goes wrong.
        catch (Exception) { }
    }

    private void DropDraft()
    {
        _previewing.Cancel();
        if (_draft is not null) Thread.Children.Remove(_draft);
        _draft = null;
    }

    private const string Listening = "J’écoute… reclique pour envoyer";

    // The microphone turns yellow while R2 listens, and the empty field says what it is doing.
    private void ShowListening(string state)
    {
        var off = state == "Écouter";
        ListenButton.Foreground = (Brush)FindResource(off ? "Holo" : "Yellow");
        ListenButton.ToolTip = state;
        AutomationProperties.SetName(ListenButton, state);
        // Nothing is written in the empty bar while he does not listen.
        Hint.Text = off ? "" : state;
        ListenButton.Tag = !off;
        Signal.Visibility = state == Listening ? Visibility.Visible : Visibility.Collapsed;
        Bar.BorderBrush = (Brush)FindResource(off ? "Holo" : "Yellow");
    }

    private void OnTyped(object sender, TextChangedEventArgs e) =>
        SendButton.Tag = Input.Text.Trim().Length > 0;

    // True while the typed text rises and fades away: a second Enter must not send it twice.
    private bool _leaving;

    // The text leaves the bar by rising and fading, as if it flew up to the chat.
    private async Task FadeInputAsync()
    {
        if (!SystemParameters.ClientAreaAnimation)
        {
            Input.Clear();
            return;
        }
        var rise = new TranslateTransform();
        Input.RenderTransform = rise;
        var time = TimeSpan.FromMilliseconds(260);
        Input.BeginAnimation(OpacityProperty, new DoubleAnimation(0, time));
        rise.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(-10, time));
        await Task.Delay(time);
        Input.Clear();
        Input.BeginAnimation(OpacityProperty, null);
        Input.Opacity = 1;
        Input.RenderTransform = null;
    }

    private void StopListening()
    {
        _microphone?.Dispose();
        _microphone = null;
        DropDraft();
        ShowListening("Écouter");
        Deck.Level = 0;
    }

    // The speech model is loaded once, on first use.
    private async Task<Transcriber> LoadTranscriberAsync()
    {
        if (_loading is null || _loading.IsFaulted) _loading = Task.Run(() => new Transcriber(Transcriber.DefaultModel));
        return _transcriber = await _loading;
    }

    private void OnMicSetup(object sender, RoutedEventArgs e)
    {
        ShowMicSetup();
        ShowModelSetup();
    }

    // One card only, kept so that a running download survives a new conversation.
    private void ShowModelSetup()
    {
        if (_models is null && !ModelSetup.Needed) return;
        _models ??= new ModelSetup();
        if (_models.Parent is Decorator shown)
        {
            shown.Child = null;
            Thread.Children.Remove(shown);
        }
        Add(_models, HorizontalAlignment.Left);
    }

    private void ShowMicSetup()
    {
        StopListening();
        CloseMicSetup();
        var setup = new MicSetup(_settings ?? new Settings(), LoadTranscriberAsync, _voice.Muted, Mute);
        setup.Saved += Save;
        _setup = setup;
        SettingsHost.Content = setup;
        SettingsWindow.Open();
    }

    // Every change is applied and kept at once.
    private void Save(Settings settings)
    {
        _settings = settings;
        _tools.Permissions = settings;
        if (settings.Music) Player.Visibility = Visibility.Visible;
        try { settings.Save(Settings.DefaultFile); }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            Add(Line("Réglage non enregistré : " + error.Message), HorizontalAlignment.Left);
        }
    }

    private void CloseMicSetup()
    {
        if (_setup is null) return;
        _setup.Dispose();
        _setup.IsEnabled = false;
        _setup = null;
    }

    private void Mute(bool muted)
    {
        _voice.Muted = muted;
        if (muted) _voice.Stop();
    }

    private void OnNew(object sender, RoutedEventArgs e)
    {
        _speech++;
        CloseMicSetup();
        _voice.Stop();
        _speaking = false;
        _client.Reset();
        StopListening();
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
            Add(Line(e.Message), HorizontalAlignment.Left);
        }
        catch (Exception e) when (e is HttpRequestException or TaskCanceledException)
        {
            Add(Line("Le modèle ne répond pas. Vérifie que LM Studio est lancé avec Ministral chargé.\n" + e.Message), HorizontalAlignment.Left);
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
        ListenButton.IsEnabled = !busy || _microphone is not null;
        if (!busy) Busy.Visibility = Visibility.Collapsed;
        if (!busy) Input.Focus();
    }

    // One side each, same size: you on the right in blue, R2-D2 on the left in yellow.
    private static void Aside(TextBlock text, bool own)
    {
        text.FontSize = 17;
        text.FontWeight = FontWeights.SemiBold;
        text.MaxWidth = 540;
        text.HorizontalAlignment = own ? HorizontalAlignment.Right : HorizontalAlignment.Left;
        text.TextAlignment = own ? TextAlignment.Right : TextAlignment.Left;
    }

    private static TextBlock Line(string text) => new() { Text = text, TextWrapping = TextWrapping.Wrap };

    // Sentences are plain subtitles; only the cards (settings, confirmations) have a frame.
    private void Add(UIElement content, HorizontalAlignment side)
    {
        if (content is TextBlock sentence)
        {
            var own = side == HorizontalAlignment.Right;
            sentence.Foreground = (Brush)FindResource(own ? "Holo" : "Yellow");
            Aside(sentence, own);
            sentence.Margin = new Thickness(0, 0, 0, 8);
            if (SystemParameters.ClientAreaAnimation) sentence.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(400)));
            Thread.Children.Add(sentence);
            Scroll.ScrollToEnd();
            return;
        }
        if (content is FrameworkElement inside) inside.Margin = new Thickness(16, 14, 16, 14);
        Thread.Children.Add(new HoloFrame { Child = content, Margin = new Thickness(0, 0, 0, 10), HorizontalAlignment = HorizontalAlignment.Center });
        Scroll.ScrollToEnd();
    }

    // A line of a plan reads at a glance: the title is big, the number is yellow, its label blue, the rest white.
    private (List<(Run Run, Brush Final)> Words, Thickness Margin, double Size) Layout(string line, bool title, ref bool inList)
    {
        Brush yellow = (Brush)FindResource("Yellow"), holo = (Brush)FindResource("Holo"), text = (Brush)FindResource("Text");
        var parts = new List<(string Text, Brush Colour, FontWeight Weight)>();
        var shape = Regex.Match(line, @"^(?<n>\d+[.)]\s+)?(?<l>[^:.!?]{1,28}?\s?:)\s+(?<r>.*)$");
        var numbered = Regex.Match(line, @"^(?<n>\d+[.)]\s+)(?<r>.*)$");
        var margin = new Thickness(0, 0, 0, 8);
        double size = 15;
        if (title) { parts.Add((line, yellow, FontWeights.Bold)); size = 19; margin = new Thickness(0, 4, 0, 10); }
        else if (shape.Success)
        {
            if (shape.Groups["n"].Success) { parts.Add((shape.Groups["n"].Value, yellow, FontWeights.Bold)); inList = true; margin = new Thickness(0, 8, 0, 2); }
            else if (inList) margin = new Thickness(18, 0, 0, 2);
            parts.Add((shape.Groups["l"].Value + " ", holo, FontWeights.Bold));
            parts.Add((shape.Groups["r"].Value, text, FontWeights.Normal));
        }
        else if (numbered.Success)
        {
            inList = true;
            margin = new Thickness(0, 8, 0, 2);
            parts.Add((numbered.Groups["n"].Value, yellow, FontWeights.Bold));
            parts.Add((numbered.Groups["r"].Value, text, FontWeights.Normal));
        }
        else parts.Add((line, yellow, FontWeights.SemiBold));
        var words = new List<(Run Run, Brush Final)>();
        foreach (var (partText, colour, weight) in parts)
            foreach (var (piece, path) in SplitLinks(partText))
                foreach (var word in piece.Split(' ', StringSplitOptions.RemoveEmptyEntries))
                {
                    var run = new Run(word + " ") { Foreground = Brushes.Transparent, FontWeight = weight };
                    if (path is not null)
                    {
                        run.TextDecorations = TextDecorations.Underline;
                        run.Cursor = Cursors.Hand;
                        run.ToolTip = path.StartsWith("http", StringComparison.OrdinalIgnoreCase) ? "Ouvrir dans le navigateur" : "Ouvrir dans l’explorateur";
                        run.MouseLeftButtonUp += (_, _) => Open(path);
                    }
                    words.Add((run, path is null ? colour : holo));
                }
        return (words, margin, size);
    }

    // A web address, or a path that exists on this PC, becomes a link: the text is cut into plain pieces and link pieces.
    private static readonly Regex Links = new(@"https?://[^\s""<>]+|[A-Za-z]:\\[^\r\n""<>|*?]*");

    private static List<(string Text, string? Target)> SplitLinks(string text)
    {
        var pieces = new List<(string, string?)>();
        var from = 0;
        while (from < text.Length)
        {
            var m = Links.Match(text, from);
            if (!m.Success) break;
            var target = m.Value.StartsWith("http", StringComparison.OrdinalIgnoreCase) ? m.Value.TrimEnd('.', ',', ';', ':', '!', '?', ')', '»', '”') : ExistingPath(m.Value);
            if (target is null) { pieces.Add((text[from..(m.Index + 3)], null)); from = m.Index + 3; continue; }
            if (m.Index > from) pieces.Add((text[from..m.Index], null));
            pieces.Add((target, target));
            from = m.Index + target.Length;
        }
        if (from < text.Length) pieces.Add((text[from..], null));
        return pieces;
    }

    // The longest start of the text that is a real file or folder, without the punctuation of the sentence.
    private static string? ExistingPath(string candidate)
    {
        var text = candidate.TrimEnd(' ', '.', ',', ';', ':', '!', '?', ')', '»', '”');
        while (text.Length > 3)
        {
            if (File.Exists(text) || Directory.Exists(text)) return text;
            var cut = text.LastIndexOf(' ');
            if (cut < 0) return null;
            text = text[..cut].TrimEnd(' ', '.', ',', ';', ':');
        }
        return null;
    }

    // Web addresses go to the browser; a file is shown selected in the Windows explorer, a folder is opened.
    private static void Open(string target)
    {
        if (target.StartsWith("http", StringComparison.OrdinalIgnoreCase))
        {
            if (Uri.TryCreate(target, UriKind.Absolute, out var uri) && uri.Scheme is "http" or "https") System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(uri.AbsoluteUri) { UseShellExecute = true });
            return;
        }
        var path = target;
        if (!File.Exists(path) && !Directory.Exists(path)) return;
        System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("explorer.exe", File.Exists(path) ? "/select,\"" + path + "\"" : "\"" + path + "\"") { UseShellExecute = true });
    }

    // R2 says the reply sentence by sentence: beeps, wave, and subtitles appearing word by word.
    private async Task SayAsync(string reply)
    {
        var speech = ++_speech;
        _speaking = true;
        var found = Regex.Match(reply, @"HUMEUR\s*:\s*(\w+)");
        var mood = DroidVoice.Of(found.Success ? NameResolver.Flat(found.Groups[1].Value) : "curieux");
        var lines = Subtitle.Clean(Regex.Replace(reply, @"(?m)^\W*HUMEUR\s*:.*$", ""))
            .Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var inList = false;
        for (var i = 0; i < lines.Length && speech == _speech; i++)
        {
            var (words, margin, size) = Layout(lines[i], title: i == 0 && lines.Length >= 3 && !Regex.IsMatch(lines[i], @"[.!?…]$"), ref inList);
            var subtitle = new TextBlock { TextWrapping = TextWrapping.Wrap, FontSize = size };
            Aside(subtitle, false);
            subtitle.Inlines.AddRange(words.Select(w => w.Run));
            subtitle.Margin = margin;
            Thread.Children.Add(subtitle);
            Scroll.ScrollToEnd();

            var samples = _voice.Speak(mood, lines[i], opening: i == 0);
            Deck.Play(samples, mood);
            var pause = TimeSpan.FromSeconds(Math.Max(.4, samples.Length / (double)DroidVoice.Rate) / words.Count);
            foreach (var (run, final) in words)
            {
                run.Foreground = final;
                if (speech == _speech) await Task.Delay(pause);
            }
        }
        if (speech != _speech) return;
        // Leave the last beep and its echo fade before listening again.
        await Task.Delay(600);
        if (speech != _speech) return;
        _speaking = false;
    }
}
