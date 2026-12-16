using System.IO;
using System.Net.Http;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using R2.Core;

namespace R2.App;

public partial class MainWindow : Window
{
    private readonly FileEngine _engine;
    private readonly ModelClient _client;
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
        await RunAsync(async () => Clean(await _client.AskAsync(text)));
    }

    private async void OnUndo(object sender, RoutedEventArgs e) => await RunAsync(() => Task.FromResult(_engine.Undo()));

    private void OnNew(object sender, RoutedEventArgs e)
    {
        _client.Reset();
        Thread.Children.Clear();
        Input.Focus();
    }

    // One request at a time, away from the UI thread.
    private async Task RunAsync(Func<Task<string>> work)
    {
        SetBusy(true);
        try
        {
            Add(Line(await Task.Run(work)), "R2Bubble", HorizontalAlignment.Left);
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

    // The mood line drives R2's face later; Markdown marks are not rendered.
    private static string Clean(string reply)
    {
        var text = Regex.Replace(reply, @"(?m)^\s*HUMEUR\s*:.*$\n?", "").Replace("*", "").Replace("`", "").Trim();
        return text.Length > 0 ? text : "…";
    }
}
