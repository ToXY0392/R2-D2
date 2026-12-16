using System.Diagnostics;
using System.Text.Json.Nodes;

namespace R2.Core;

/// <summary>Makes sure LM Studio answers with the model loaded, starting what is missing.</summary>
/// <param name="run">Runs one <c>lms</c> command; replaced in tests.</param>
public sealed class LmStudio(HttpClient http, string baseUrl, string model, string modelKey, Func<string[], CancellationToken, Task>? run = null)
{
    private static readonly string Cli = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".lmstudio", "bin", "lms.exe");

    public async Task<bool> IsReadyAsync(CancellationToken cancel = default)
    {
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(cancel);
        limit.CancelAfter(TimeSpan.FromSeconds(3));
        try
        {
            var list = JsonNode.Parse(await http.GetStringAsync(baseUrl.TrimEnd('/') + "/v1/models", limit.Token))?["data"] as JsonArray;
            return list?.Any(m => m?["id"]?.GetValue<string>() == model) == true;
        }
        catch (Exception e) when (e is HttpRequestException or System.Text.Json.JsonException || (e is OperationCanceledException && !cancel.IsCancellationRequested))
        {
            return false;
        }
    }

    /// <returns>False when the model is still not available; the reason is in <see cref="LastError"/>.</returns>
    public async Task<bool> EnsureAsync(CancellationToken cancel = default)
    {
        LastError = null;
        if (await IsReadyAsync(cancel)) return true;
        try
        {
            var command = run ?? RunCliAsync;
            await command(["server", "start"], cancel);
            if (!await IsReadyAsync(cancel)) await command(["load", modelKey, "--identifier", model, "--gpu", "max", "--context-length", "32768", "-y"], cancel);
        }
        catch (Exception e) when (e is InvalidOperationException or System.ComponentModel.Win32Exception || (e is OperationCanceledException && !cancel.IsCancellationRequested))
        {
            LastError = e.Message;
        }
        return await IsReadyAsync(cancel);
    }

    public string? LastError { get; private set; }

    private static async Task RunCliAsync(string[] arguments, CancellationToken cancel)
    {
        if (!File.Exists(Cli)) throw new InvalidOperationException("LM Studio introuvable : " + Cli);
        var start = new ProcessStartInfo(Cli) { CreateNoWindow = true, UseShellExecute = false };
        foreach (var argument in arguments) start.ArgumentList.Add(argument);
        using var process = Process.Start(start)!;
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(cancel);
        limit.CancelAfter(TimeSpan.FromMinutes(3));
        await process.WaitForExitAsync(limit.Token);
        if (process.ExitCode != 0) throw new InvalidOperationException("La commande LM Studio « " + arguments[0] + " » a échoué.");
    }
}
