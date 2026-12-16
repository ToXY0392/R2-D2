using System.Diagnostics;
using System.IO;
using System.Net.Http;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using R2.Core;

namespace R2.App;

/// <summary>The card shown when R2 lacks something: LM Studio or a model. Nothing is fetched without a click.</summary>
public sealed class ModelSetup : StackPanel
{
    private static readonly string Cli = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".lmstudio", "bin", "lms.exe");

    private readonly CancellationTokenSource _stop = new();

    public static bool Needed => !File.Exists(Cli) || !ModelDownload.Language.Present || !ModelDownload.Speech.Present;

    public ModelSetup()
    {
        Width = 360;
        Children.Add(Text("Ce qu’il me manque"));
        if (!File.Exists(Cli)) AddLmStudio();
        foreach (var model in new[] { ModelDownload.Language, ModelDownload.Speech })
            if (!model.Present) AddModel(model);
    }

    public void Stop() => _stop.Cancel();

    private void AddLmStudio()
    {
        var status = Text("LM Studio n’est pas installé, ou n’a jamais été ouvert.");
        var install = Button("Installer LM Studio (winget)");
        install.Click += (_, _) =>
        {
            try
            {
                // In its own window, so that winget shows what it installs.
                Process.Start(new ProcessStartInfo("cmd.exe", "/k winget install --id ElementLabs.LMStudio -e") { UseShellExecute = true });
                status.Text = "Quand l’installation est finie, ouvre LM Studio une fois, puis relance R2-D2.";
            }
            catch (System.ComponentModel.Win32Exception error)
            {
                status.Text = "Impossible : " + error.Message;
            }
        };
        Children.Add(status);
        Children.Add(install);
    }

    private void AddModel(ModelDownload model)
    {
        var status = Text($"{model.Name} : {model.Size / 1e9:0.0} Go, depuis {model.Url.Host}.");
        var bar = new ProgressBar { Height = 8, Maximum = 1, Margin = new Thickness(0, 4, 0, 0), Visibility = Visibility.Collapsed };
        var fetch = Button("Télécharger");
        fetch.Click += async (_, _) =>
        {
            fetch.IsEnabled = false;
            bar.Visibility = Visibility.Visible;
            var progress = new Progress<double>(done =>
            {
                bar.Value = done;
                status.Text = done < 1 ? $"{model.Name} : {done:P0}" : $"{model.Name} : vérification du fichier…";
            });
            try
            {
                using var http = new HttpClient { Timeout = Timeout.InfiniteTimeSpan };
                await Task.Run(() => model.FetchAsync(http, progress, _stop.Token));
                status.Text = model.Name + " : prêt." + (model == ModelDownload.Language ? " Ferme LM Studio, puis relance R2-D2." : "");
                fetch.Visibility = bar.Visibility = Visibility.Collapsed;
            }
            catch (Exception error) when (error is HttpRequestException or IOException or UnauthorizedAccessException or OperationCanceledException)
            {
                status.Text = model.Name + " : " + error.Message;
                fetch.Content = "Réessayer";
                fetch.IsEnabled = true;
            }
        };
        Children.Add(status);
        Children.Add(bar);
        Children.Add(fetch);
    }

    private static Button Button(string label) => new() { Content = label, Margin = new Thickness(0, 6, 0, 10), HorizontalAlignment = HorizontalAlignment.Left };

    private static TextBlock Text(string text) => new() { Text = text, TextWrapping = TextWrapping.Wrap, Foreground = Brushes.White };
}
