using System.Text;
using R2.Core;

// Talk to R2 in a console ("annuler", "nouveau", "quitter"), or run the sentence bench: R2.Cli bench
Console.OutputEncoding = Encoding.UTF8;

var url = Environment.GetEnvironmentVariable("R2_LMS") ?? "http://127.0.0.1:1234";
var model = Environment.GetEnvironmentVariable("R2_MODEL") ?? "ministral-3-14b";
using var http = new HttpClient { Timeout = TimeSpan.FromMinutes(3) };

var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
var places = new Dictionary<string, string>
{
    ["Profil"] = home,
    ["Bureau"] = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),
    ["Documents"] = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
    ["Téléchargements"] = Path.Combine(home, "Downloads"),
    ["Images"] = Environment.GetFolderPath(Environment.SpecialFolder.MyPictures),
    ["Musique"] = Environment.GetFolderPath(Environment.SpecialFolder.MyMusic),
    ["Vidéos"] = Environment.GetFolderPath(Environment.SpecialFolder.MyVideos)
};
var roots = places.Values.Where(p => p != home).Append(home).Append(@"C:\Dev").ToList();

if (args is ["bench"]) return await Bench.RunAsync(http, url, model, places, roots);

var data = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "R2");
Directory.CreateDirectory(data);
var engine = new FileEngine(PathGuard.ForCurrentUser(), new Journal(Path.Combine(data, "journal.json")), new WindowsRecycleBin(), path =>
{
    Console.Write($"Mettre à la Corbeille « {path} » ? [o/N] ");
    return Console.ReadLine()?.Trim().ToLowerInvariant() is "o" or "oui";
});
var client = new ModelClient(http, url, model, new FileTools(engine, roots), places);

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
