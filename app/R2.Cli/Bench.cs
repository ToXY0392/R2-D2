using R2.Core;

// Everyday sentences against the real model. R2 can only change Desktop\R2 bench, recreated for each sentence.
internal static class Bench
{
    public static async Task<int> RunAsync(HttpClient http, string url, string model, Dictionary<string, string> places, List<string> roots)
    {
        var root = Path.Combine(places["Bureau"], "R2 bench");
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

        var journal = Path.Combine(Path.GetTempPath(), "r2-bench-journal.json");
        foreach (var (title, cases) in new[] { ("Phrases de réglage", tuned), ("Phrases nouvelles", fresh), ("Phrases de contrôle", check) })
        {
            Console.WriteLine("== " + title);
            var ok = 0;
            foreach (var (ask, good) in cases)
            {
                if (Directory.Exists(root)) Directory.Delete(root, recursive: true);
                Directory.CreateDirectory(At("Archive"));
                File.WriteAllText(At("note.txt"), "note");
                File.WriteAllText(At("recette.txt"), "200 g de farine");
                recycled.Clear();
                log.Clear();
                var engine = new FileEngine(new PathGuard([root]), new Journal(journal), new WindowsRecycleBin(), path => { recycled.Add(path); return false; });
                var client = new ModelClient(http, url, model, new FileTools(engine, roots) { Permissions = new(Write: true, Recycle: true) }, places);
                var reply = await client.AskAsync(ask, (name, _, result) => log.Add((name, result)));
                var passed = good(reply);
                if (passed) ok++;
                Console.WriteLine((passed ? "OK    " : "ÉCHEC ") + ask);
                if (Directory.Exists(At("Archive", "R2 bench"))) Console.WriteLine("      ⚠ dossier en double créé");
                if (!passed) Console.WriteLine("      → " + string.Join(" | ", log.Select(l => l.Tool + ": " + l.Result.Split('\n')[0])) + " || " + reply.Replace('\n', ' '));
            }
            Console.WriteLine($"{ok}/{cases.Length}");
        }
        if (Directory.Exists(root)) Directory.Delete(root, recursive: true);
        File.Delete(journal);
        return 0;
    }
}
