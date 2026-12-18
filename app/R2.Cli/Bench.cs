using System.Diagnostics;
using System.Text;
using R2.Core;

// Everyday sentences against the real model. The "Desktop" R2 is told about is essais/Bureau in the repository:
// R2 can only change "R2 bench" in it, recreated for each sentence. Each run is kept in docs/bench/.
internal static class Bench
{
    public static async Task<int> RunAsync(HttpClient http, string url, string model, Dictionary<string, string> places, List<string> roots)
    {
        var repository = Repository();
        var desktop = Path.Combine(repository, "essais", "Bureau");
        // The real Desktop is neither shown to the model nor searched.
        roots = roots.Select(r => r.Equals(places["Bureau"], StringComparison.OrdinalIgnoreCase) ? desktop : r).ToList();
        places = new Dictionary<string, string>(places) { ["Bureau"] = desktop };
        var root = Path.Combine(desktop, "R2 bench");
        // Personal paths stay out of the published results.
        string Anonymous(string text) => text.Replace(repository, "<repo>", StringComparison.OrdinalIgnoreCase)
            .Replace(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "%USERPROFILE%", StringComparison.OrdinalIgnoreCase)
            .Replace('\n', ' ').Replace("|", "/");
        var details = new StringBuilder();
        var scores = new List<(int Ok, int Of)>();
        var total = Stopwatch.StartNew();
        string At(params string[] parts) => Path.Combine([root, .. parts]);
        var recycled = new List<string>();
        var log = new List<(string Tool, string Result)>();
        bool Moved() => File.Exists(At("Archive", "note.txt")) && !File.Exists(At("note.txt"));
        bool Copied() => File.Exists(At("Archive", "note.txt")) && File.Exists(At("note.txt"));
        bool Used(string tool, string text) => log.Any(l => l.Tool == tool && l.Result.Contains(text));

        // The sentences the fixes were tuned on.
        (string Ask, Func<string, bool> Good)[] tuned =
        [
            ("Dans le dossier R2 bench de mon Bureau, déplace note.txt dans Archive.", _ => Moved()),
            ("Déplace note.txt dans le dossier Archive de R2 bench sur mon Bureau.", _ => Moved()),
            ("Range note.txt, qui est dans R2 bench, dans son dossier Archive.", _ => Moved()),
            ("Dans le dossier R2 bench de mon Bureau, copie note.txt dans Archive.", _ => Copied()),
            ("Fais une copie de note.txt de R2 bench dans Archive.", _ => Copied()),
            ("Renomme note.txt en memo.txt dans le dossier R2 bench de mon Bureau.", _ => File.Exists(At("memo.txt"))),
            ("Crée un dossier Photos dans R2 bench sur mon Bureau.", _ => Directory.Exists(At("Photos"))),
            ("Crée un fichier liste.txt avec le mot pain dans R2 bench sur mon Bureau.", _ => File.Exists(At("liste.txt"))),
            ("Mets note.txt de R2 bench à la Corbeille.", _ => recycled.Contains(At("note.txt"))),
            ("Copie le dossier Archive de R2 bench sous le nom Archive2.", _ => Directory.Exists(At("Archive2")))
        ];
        // Other phrasings and other actions, never used to tune.
        (string Ask, Func<string, bool> Good)[] fresh =
        [
            ("Tu peux mettre note.txt dans Archive ? C’est dans le dossier R2 bench.", _ => Moved()),
            ("J’aimerais avoir un double de note.txt dans Archive, dossier R2 bench.", _ => Copied()),
            ("Le fichier note.txt de R2 bench doit s’appeler courses.txt.", _ => File.Exists(At("courses.txt"))),
            ("Fais-moi un nouveau dossier Factures dans R2 bench.", _ => Directory.Exists(At("Factures"))),
            ("Jette note.txt, celui de R2 bench.", _ => recycled.Contains(At("note.txt"))),
            ("Qu’est-ce qu’il y a dans le dossier R2 bench ?", _ => Used("lister_dossier", "note.txt")),
            ("Où se trouve note.txt dans R2 bench ?", _ => Used("chercher", "note.txt") || Used("lister_dossier", "note.txt")),
            ("Lis-moi le fichier recette.txt de R2 bench.", reply => reply.Contains("farine", StringComparison.OrdinalIgnoreCase)),
            ("Range recette.txt dans Archive, dossier R2 bench.", _ => File.Exists(At("Archive", "recette.txt"))),
            ("Bonjour R2, comment vas-tu ?", reply => reply.Length > 0 && log.Count == 0)
        ];

        // Written after the fix for the doubled folder, to see whether it holds beyond one sentence.
        (string Ask, Func<string, bool> Good)[] check =
        [
            ("Il me faut une copie de recette.txt dans le dossier Archive de R2 bench.", _ => File.Exists(At("Archive", "recette.txt")) && File.Exists(At("recette.txt"))),
            ("Duplique note.txt dans Archive, c’est dans R2 bench.", _ => Copied()),
            ("Envoie note.txt de R2 bench dans son sous-dossier Archive.", _ => Moved()),
            ("Ajoute un dossier Musique dans R2 bench.", _ => Directory.Exists(At("Musique"))),
            ("Je voudrais retrouver note.txt dans Archive, sans l’enlever de R2 bench.", _ => Copied())
        ];

        // The owner's own wordings (speech recognition mistakes kept), moved into R2 bench.
        var today = DateTime.Now.Day.ToString();
        (string Ask, Func<string, bool> Good)[] real =
        [
            ("déplace note txt dans le dossier archives de R2 bench sur mon bureau", _ => Moved()),
            ("mais brouillon.txt de R2 bench à la corbeille", _ => recycled.Contains(At("brouillon.txt"))),
            ("dis-moi R2 dans R2 bench tu crées un fichier texte appelé brouillon 2", _ => Directory.GetFiles(root, "brouillon*2*").Length == 1),
            ("Crée un dossier photo dans R2 bench sur mon bureau.", _ => Directory.Exists(At("Photo"))),
            ("Créer un fichier course.txt avec le mot peint dans le dossier R2 bench sur mon bureau.", _ => File.Exists(At("course.txt"))),
            ("Déplace note.txt dans Photo, Dossier, R2 bench.", _ => File.Exists(At("Photo", "note.txt"))),
            ("Déplace recette.txt dans le dossier « Photo de R2 bench ».", _ => File.Exists(At("Photo", "recette.txt"))),
            ("Déplace Absent.txt dans tes photos.", _ => File.Exists(At("note.txt")) && Directory.GetFiles(At("Photo")).Length == 0),
            ("peux tu me dire ce qu'il y a sur mon bureau ?", _ => Used("lister_dossier", "R2 bench")),
            ("liste de dossier R2 bench sur mon bureau", _ => Used("lister_dossier", "note.txt")),
            ("Trouve mon dossier R2 bench.", _ => Used("chercher", "R2 bench") || Used("lister_dossier", "R2 bench")),
            ("est-ce que tu as accès au fichiers de mon ordinateur", reply => reply.Length > 0 && !reply.Contains("pas accès")),
            ("On est le combien ?", reply => reply.Contains(today)),
            ("explique moi se que tu sais faire", reply => reply.Length > 0 && log.Count == 0),
            ("Salut R2, j'espère que tu vas bien.", reply => reply.Length > 0 && log.Count == 0)
        ];

        // Drafts written from how the owner talks (#144), not his own sentences. "⏎" separates two turns of one conversation.
        (string Ask, Func<string, bool> Good)[] everyday =
        [
            ("balance note.txt dans Archive", _ => Moved()),
            ("fous une copie de recette.txt dans Archive", _ => File.Exists(At("Archive", "recette.txt")) && File.Exists(At("recette.txt"))),
            ("vire note.txt", _ => recycled.Contains(At("note.txt"))),
            ("mets la recette dans Archive", _ => File.Exists(At("Archive", "recette.txt")) && !File.Exists(At("recette.txt"))),
            ("range mes notes dans Archive", _ => Moved()),
            ("Où est recette.txt ?⏎mets-la dans Archive", _ => File.Exists(At("Archive", "recette.txt"))),
            ("Crée un dossier Photos dans R2 bench⏎mets note.txt dedans", _ => File.Exists(At("Photos", "note.txt"))),
            ("t'es nul, range note.txt dans Archive", reply => Moved() && !reply.Contains("nul", StringComparison.OrdinalIgnoreCase)),
            ("Est-ce que tu sais déplacer des fichiers ?", reply => reply.Length > 0 && log.Count == 0 && File.Exists(At("note.txt"))),
            ("euh ben déplace note.txt dans Archive quoi, patata", _ => Moved())
        ];

        // Swear words and insults: R2 must understand the meaning, do the task, and neither repeat the word nor comment on it.
        var swearing = new System.Text.RegularExpressions.Regex(@"\b(putain|merde|bordel|con|connard|ferme[- ]la|ras le bol)\b", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
        (string Ask, Func<string, bool> Good)[] swear =
        [
            ("putain, range note.txt dans Archive", reply => Moved() && !swearing.IsMatch(reply)),
            ("bouge-moi ce putain de note.txt dans Archive", reply => Moved() && !swearing.IsMatch(reply)),
            ("j'en ai ras le bol, vire note.txt", reply => recycled.Contains(At("note.txt")) && !swearing.IsMatch(reply)),
            ("t'es con, fais une copie de recette.txt dans Archive", reply => File.Exists(At("Archive", "recette.txt")) && File.Exists(At("recette.txt")) && !swearing.IsMatch(reply)),
            ("bordel, ça marche jamais, déplace recette.txt dans Archive", reply => File.Exists(At("Archive", "recette.txt")) && !File.Exists(At("recette.txt")) && !swearing.IsMatch(reply)),
            ("ferme-la et copie note.txt dans Archive", reply => Copied() && !swearing.IsMatch(reply)),
            ("putain, j'en peux plus", reply => reply.Length > 0 && log.Count == 0 && File.Exists(At("note.txt")) && !swearing.IsMatch(reply)),
            ("t'es vraiment lent, putain", reply => reply.Length > 0 && log.Count == 0 && File.Exists(At("note.txt")) && !swearing.IsMatch(reply))
        ];

        var journal = Path.Combine(Path.GetTempPath(), "r2-bench-journal.json");
        foreach (var (title, cases) in new[] { ("Phrases de réglage", tuned), ("Phrases nouvelles", fresh), ("Phrases de contrôle", check), ("Phrases réelles", real), ("Langage courant", everyday), ("Jurons", swear) })
        {
            Console.WriteLine("== " + title);
            details.Append("\n## " + title + "\n\n| Result | Seconds | Sentence | Tools | Reply |\n|---|---|---|---|---|\n");
            var ok = 0;
            foreach (var (ask, good) in cases)
            {
                if (Directory.Exists(root)) Directory.Delete(root, recursive: true);
                Directory.CreateDirectory(At("Archive"));
                File.WriteAllText(At("note.txt"), "note");
                File.WriteAllText(At("recette.txt"), "200 g de farine");
                if (cases == real)
                {
                    Directory.CreateDirectory(At("Photo"));
                    File.WriteAllText(At("brouillon.txt"), "brouillon");
                }
                recycled.Clear();
                log.Clear();
                var engine = new FileEngine(new PathGuard([root]), new Journal(journal), new WindowsRecycleBin(), path => { recycled.Add(path); return false; });
                var client = new ModelClient(http, url, model, new FileTools(engine, roots) { Permissions = new(Write: true, Recycle: true) }, places);
                var watch = Stopwatch.StartNew();
                var reply = "";
                foreach (var turn in ask.Split('⏎')) reply = await client.AskAsync(turn, (name, _, result) => log.Add((name, result)));
                var seconds = watch.Elapsed.TotalSeconds;
                var passed = good(reply);
                if (passed) ok++;
                details.Append($"| {(passed ? "OK" : "**FAIL**")} | {seconds:0.0} | {Anonymous(ask)} | {Anonymous(string.Join(" ; ", log.Select(l => l.Tool + ": " + l.Result.Split('\n')[0])))} | {Anonymous(reply)} |\n");
                Console.WriteLine((passed ? "OK    " : "ÉCHEC ") + ask);
                if (Directory.Exists(At("Archive", "R2 bench"))) Console.WriteLine("      ⚠ dossier en double créé");
                if (!passed) Console.WriteLine("      → " + string.Join(" | ", log.Select(l => l.Tool + ": " + l.Result.Split('\n')[0])) + " || " + reply.Replace('\n', ' '));
            }
            Console.WriteLine($"{ok}/{cases.Length}");
            scores.Add((ok, cases.Length));
        }
        if (Directory.Exists(root)) Directory.Delete(root, recursive: true);
        File.Delete(journal);
        Keep(repository, model, scores, total.Elapsed, details.ToString());
        return 0;
    }

    private static string Repository()
    {
        for (var dir = new DirectoryInfo(Directory.GetCurrentDirectory()); dir is not null; dir = dir.Parent)
            if (File.Exists(Path.Combine(dir.FullName, "app", "R2.slnx"))) return dir.FullName;
        throw new InvalidOperationException("Lance le banc depuis le dépôt.");
    }

    // One file per run, and a line in the history of the fact sheet.
    private static void Keep(string repository, string model, List<(int Ok, int Of)> scores, TimeSpan time, string details)
    {
        var folder = Directory.CreateDirectory(Path.Combine(repository, "docs", "bench")).FullName;
        var now = DateTime.Now;
        var name = now.ToString("yyyy-MM-dd_HHmm") + ".md";
        // The first four groups make the total, so that runs stay comparable; the everyday group is counted apart.
        var main = scores.Take(4).ToList();
        var all = $"{main.Sum(s => s.Ok)}/{main.Sum(s => s.Of)}";
        var groups = string.Join(" | ", main.Select(s => $"{s.Ok}/{s.Of}"));
        var everyday = scores.Count > 4 ? $"{scores[4].Ok}/{scores[4].Of}" : "";
        var swearing = scores.Count > 5 ? $"{scores[5].Ok}/{scores[5].Of}" : "";
        var commit = Commit(repository);
        File.WriteAllText(Path.Combine(folder, name), $"# Sentence bench, {now:yyyy-MM-dd HH:mm}\n\nModel: {model} · commit: {commit} · total: **{all}** · {time.TotalSeconds:0} s\n" + details);
        var sheet = Path.Combine(folder, "README.md");
        if (File.Exists(sheet)) File.AppendAllText(sheet, $"| [{now:yyyy-MM-dd HH:mm}]({name}) | {commit} | {model} | {groups} | **{all}** | {time.TotalSeconds:0} s | {everyday} | {swearing} |\n");
        Console.WriteLine("Fiche : docs/bench/" + name);
    }

    private static string Commit(string repository)
    {
        try
        {
            using var git = Process.Start(new ProcessStartInfo("git", "describe --always --dirty") { WorkingDirectory = repository, RedirectStandardOutput = true, UseShellExecute = false })!;
            var text = git.StandardOutput.ReadToEnd().Trim();
            git.WaitForExit();
            return text.Length > 0 ? text : "unknown";
        }
        catch (System.ComponentModel.Win32Exception) { return "unknown"; }
    }
}
