using System.Text;
using R2.Core;

// Talk to R2 in a console ("annuler", "nouveau", "quitter"), or run the sentence bench: R2.Cli bench
Console.OutputEncoding = Encoding.UTF8;

var url = Environment.GetEnvironmentVariable("R2_LMS") ?? "http://127.0.0.1:1234";
var model = Environment.GetEnvironmentVariable("R2_MODEL") ?? "ministral-3-14b";
using var http = new HttpClient { Timeout = TimeSpan.FromMinutes(3) };

var places = UserFolders.Places.ToDictionary();
var roots = UserFolders.SearchRoots.ToList();

if (args is ["entendre", var wav])
{
    // Transcribes a 16 kHz mono 16-bit WAV file, to check the speech model.
    var bytes = File.ReadAllBytes(wav);
    var start = bytes.AsSpan().IndexOf("data"u8) + 8;
    var samples = Enumerable.Range(0, (bytes.Length - start) / 2).Select(i => BitConverter.ToInt16(bytes, start + i * 2) / 32768f).ToArray();
    using var transcriber = new Transcriber(Transcriber.DefaultModel);
    var watch = System.Diagnostics.Stopwatch.StartNew();
    var heard = await transcriber.TranscribeAsync(samples);
    Console.WriteLine($"{heard}\n{samples.Length / 16000.0:0.0} s de son, transcrit en {watch.Elapsed.TotalSeconds:0.0} s");
    return 0;
}
if (args is ["bench"]) return await Bench.RunAsync(http, url, model, places, roots);
// "bench speech" runs 100 sentences, "bench speech 300" three hundred, "bench speech all" every one.
if (args is ["bench", "speech", ..var more]) return await Bench.RunSpeechAsync(http, url, model, places, more switch { [] => 100, ["all"] => null, [var n] when int.TryParse(n, out var count) => count, _ => 100 });

var data = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "R2");
Directory.CreateDirectory(data);
var engine = new FileEngine(PathGuard.ForCurrentUser(), new Journal(Path.Combine(data, "journal.json")), new WindowsRecycleBin(), path =>
{
    Console.Write($"Mettre à la Corbeille « {path} » ? [o/N] ");
    return Console.ReadLine()?.Trim().ToLowerInvariant() is "o" or "oui";
});
var client = new ModelClient(http, url, model, new FileTools(engine, roots) { Permissions = Settings.Load(Settings.DefaultFile) ?? new Settings() }, places);

Console.WriteLine($"R2 ({model}) — « annuler », « nouveau », « quitter ».");
while (true)
{
    Console.Write("> ");
    var line = Console.ReadLine()?.Trim();
    if (line is null or "quitter") return 0;
    if (line.Length == 0) continue;
    if (line == "nouveau") { client.Reset(); continue; }
    try
    {
        if (line == "annuler") Console.WriteLine(engine.Undo());
        else Console.WriteLine(await client.AskAsync(line, (name, _, result) => Console.WriteLine($"  [{name}] {result.Split('\n')[0]}")));
    }
    catch (Exception e) when (e is FileRefusedException or HttpRequestException or TaskCanceledException or IOException)
    {
        Console.WriteLine("ERREUR : " + e.Message);
    }
}
