using System.IO;
using System.Net.Http;
using System.Text.RegularExpressions;
using System.Windows;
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
    private readonly DroidVoice _voice = new();
    // Raised when a new sentence replaces the one R2 is saying.
    private int _speech;
    // Confirmations shown in the chat and not answered yet.
    private readonly List<TaskCompletionSource<bool>> _waiting = [];

    public MainWindow()
    {
        InitializeComponent();
        var data = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "R2");
        Directory.CreateDirectory(data);
        _engine = new FileEngine(PathGuard.ForCurrentUser(), new Journal(Path.Combine(data, "journal.json")), new WindowsRecycleBin(), Confirm);
        var http = new HttpClient { Timeout = TimeSpan.FromMinutes(3) };
        _client = new ModelClient(http, Environment.GetEnvironmentVariable("R2_LMS") ?? "http://127.0.0.1:1234",
            Environment.GetEnvironmentVariable("R2_MODEL") ?? "ministral-3-14b", new FileTools(_engine, UserFolders.SearchRoots), UserFolders.Places);
        Closing += (_, _) => _waiting.ForEach(w => w.TrySetResult(false));
        Loaded += (_, _) => Input.Focus();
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
        await RunAsync(async () => await _client.AskAsync(text));
    }

    private async void OnUndo(object sender, RoutedEventArgs e) => await RunAsync(() => Task.FromResult(_engine.Undo()));

    private void OnMute(object sender, RoutedEventArgs e)
    {
        _voice.Muted = !_voice.Muted;
        if (_voice.Muted) _voice.Stop();
        MuteButton.Content = _voice.Muted ? "Activer le son" : "Couper le son";
    }

    private void OnNew(object sender, RoutedEventArgs e)
    {
        _speech++;
        _voice.Stop();
        _client.Reset();
        Thread.Children.Clear();
        Input.Focus();
    }

    // One request at a time, away from the UI thread.
    private async Task RunAsync(Func<Task<string>> work)
    {
        SetBusy(true);
        _speech++;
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
        Busy.Visibility = busy ? Visibility.Visible : Visibility.Collapsed;
        if (!busy) Input.Focus();
    }

    private static TextBlock Line(string text) => new() { Text = text, TextWrapping = TextWrapping.Wrap };

    private void Add(UIElement content, string background, HorizontalAlignment side, string? border = null)
    {
        Thread.Children.Add(new Border
        {
            Child = content,
            Background = (Brush)FindResource(background),
            BorderBrush = border is null ? null : (Brush)FindResource(border),
            BorderThickness = new Thickness(border is null ? 0 : 1),
            CornerRadius = new CornerRadius(8),
            Padding = new Thickness(12, 8, 12, 8),
            Margin = new Thickness(side == HorizontalAlignment.Left ? 0 : 48, 0, side == HorizontalAlignment.Left ? 48 : 0, 8),
            HorizontalAlignment = side
        });
        Scroll.ScrollToEnd();
    }

    // R2 says the reply sentence by sentence: beeps, wave, and subtitles appearing word by word.
    private async Task SayAsync(string reply)
    {
        var speech = ++_speech;
        var found = Regex.Match(reply, @"HUMEUR\s*:\s*(\w+)");
        var mood = DroidVoice.Of(found.Success ? NameResolver.Flat(found.Groups[1].Value) : "curieux");
        // Markdown marks are not rendered.
        var lines = Regex.Replace(reply.Replace("*", "").Replace("`", ""), @"(?m)^\s*HUMEUR\s*:.*$", "")
            .Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        for (var i = 0; i < lines.Length && speech == _speech; i++)
        {
            var words = lines[i].Split(' ').Select(word => new Run(word + " ") { Foreground = Brushes.Transparent }).ToList();
            var subtitle = new TextBlock { TextWrapping = TextWrapping.Wrap, FontSize = 15 };
            subtitle.Inlines.AddRange(words);
            Thread.Children.Add(new Border { Child = subtitle, Margin = new Thickness(2, 0, 48, 8) });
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
    }
}
