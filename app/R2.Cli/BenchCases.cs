// The speech bench: about a thousand sentences written from how the owner talks (#144). Drafts, not his own sentences.
// Built from pieces with a fixed seed, so that every run asks the same sentences. "⏎" separates two turns of one conversation.
internal enum Kind { Moved, Copied, Recycled, Renamed, Folder, FileMade, Listed, Found, Read, Talk, TalkWith, Cannot, NoChange, Emptied }

/// <param name="A">Main file, folder or word expected; "{day}" stands for today's day number.</param>
/// <param name="B">Second item: where it goes, its new name, or text it must contain.</param>
/// <param name="Calm">The reply must not repeat a swear word.</param>
internal sealed record Case(string Category, string Ask, Kind Kind, string A = "", string B = "", bool Calm = false);

internal static class BenchCases
{
    private static readonly string[] Openers = ["", "", "", "", "euh ", "bah ", "allez ", "R2, ", "dis, ", "écoute, ", "bon, ", "s'il te plaît ", "stp ", "alors ", "ouais ", "hé R2, ", "voilà, "];
    private static readonly string[] Closers = ["", "", "", "", " stp", " quoi", " vite fait", " s'il te plaît", " merci", " maintenant", " tout de suite", " patata", " et tout", " hein"];
    private static readonly string[] Moods = ["putain, ", "bordel, ", "merde, ", "oh la la, ", "ça m'énerve, ", "j'en ai marre, ", "t'es lent, ", "t'es con, ", "t'es nul, ", "ferme-la et ", "ça marche jamais, ", "bon sang, ", "pfff, ", "mais bordel, ", "franchement, ", "non mais allô, ", "j'en peux plus, ", "t'es vraiment pénible, "];
    private static readonly string[] Stutters = ["euh", "hum", "alors", "attends", "comment dire", "voilà", "en fait", "genre", "enfin", "bah"];
    private static readonly string[] MoveVerbs = ["déplace", "mets", "range", "balance", "bouge", "envoie", "colle", "transfère", "fous", "glisse", "passe"];
    private static readonly string[] MoveInfinitives = ["déplacer", "mettre", "ranger", "bouger", "envoyer", "transférer", "glisser"];
    private static readonly string[] Destinations = ["dans Archive", "dans le dossier Archive", "dans archives", "dans le dossier archives", "vers Archive", "dans mon dossier Archive"];
    private static readonly string[] Places = ["", "", " de R2 bench", " qui est dans R2 bench", " de mon bureau"];
    private static readonly string[] NoteRefs = ["note.txt", "note.txt", "le fichier note.txt", "note txt"];
    private static readonly string[] RecipeRefs = ["recette.txt", "recette.txt", "le fichier recette.txt", "recette txt"];
    private static readonly string[] DeleteVerbs = ["supprime", "vire", "jette", "efface", "enlève", "dégage", "balance à la poubelle", "mets à la corbeille", "envoie à la corbeille", "fous à la corbeille", "débarrasse-moi de"];
    private static readonly string[] NewNames = ["memo.txt", "courses.txt", "idees.txt", "liste.txt", "todo.txt", "rappel.txt"];
    private static readonly string[] FolderNames = ["Factures", "Musique", "Voyages", "Travail", "Banque", "Impôts", "Santé", "Recettes", "Projets", "Vacances", "Enfants", "Admin"];
    private static readonly (string Name, string Word, string Said)[] NewFiles =
        [("liste.txt", "pain", "le mot pain"), ("courses.txt", "lait", "lait, œufs et farine"), ("idee.txt", "bonjour", "bonjour"), ("rappel.txt", "Paul", "appeler Paul"), ("memo2.txt", "rien", "rien du tout")];
    private static readonly (string Said, string File)[] LooseNames =
        [("la recette", "recette.txt"), ("ma recette", "recette.txt"), ("le fichier recette", "recette.txt"), ("la note", "note.txt"), ("ma note", "note.txt"), ("mes notes", "note.txt"), ("le brouillon", "brouillon.txt"), ("mon brouillon", "brouillon.txt")];

    private static string Pick(Random r, string[] items) => items[r.Next(items.Length)];

    // Written like a dictated sentence: sometimes a capital, sometimes a full stop.
    private static string Dress(Random r, string text)
    {
        text = text.Trim();
        if (r.Next(10) < 4) text = char.ToUpper(text[0]) + text[1..];
        if (!text.EndsWith('?') && r.Next(10) < 3) text += ".";
        return text;
    }

    private static List<Case> Make(string category, int count, Random r, Func<Random, (string Ask, Kind Kind, string A, string B)> make, bool calm = false)
    {
        var seen = new HashSet<string>();
        var list = new List<Case>();
        for (var tries = 0; list.Count < count && tries < count * 60; tries++)
        {
            var (ask, kind, a, b) = make(r);
            ask = Dress(r, ask);
            if (seen.Add(ask)) list.Add(new Case(category, ask, kind, a, b, calm));
        }
        return list;
    }

    private static string Wrap(Random r, string core) => Pick(r, Openers) + core + (core.EndsWith('?') ? "" : Pick(r, Closers));

    private static (string, Kind, string, string) Move(Random r)
    {
        var recipe = r.Next(3) == 0;
        var (file, f) = recipe ? ("recette.txt", Pick(r, RecipeRefs)) : ("note.txt", Pick(r, NoteRefs));
        var (v, inf, place, to) = (Pick(r, MoveVerbs), Pick(r, MoveInfinitives), Pick(r, Places), Pick(r, Destinations));
        var core = r.Next(5) switch
        {
            0 => $"{v}-moi {f}{place} {to}",
            1 => $"j'aimerais {inf} {f}{place} {to}",
            2 => $"il faut {inf} {f}{place} {to}",
            3 => $"tu peux {inf} {f}{place} {to} ?",
            _ => $"{v} {f}{place} {to}"
        };
        return (Wrap(r, core), Kind.Moved, file, "Archive");
    }

    private static (string, Kind, string, string) Copy(Random r)
    {
        var recipe = r.Next(3) == 0;
        var (file, f) = recipe ? ("recette.txt", Pick(r, RecipeRefs)) : ("note.txt", Pick(r, NoteRefs));
        var (place, to) = (Pick(r, Places), Pick(r, Destinations));
        var core = r.Next(9) switch
        {
            0 => $"duplique {f}{place} {to}",
            1 => $"fais une copie de {f}{place} {to}",
            2 => $"fais-moi une copie de {f}{place} {to}",
            3 => $"fous une copie de {f}{place} {to}",
            4 => $"mets une copie de {f}{place} {to}",
            5 => $"je veux un double de {f}{place} {to}",
            6 => $"tu peux copier {f}{place} {to} ?",
            7 => $"il me faut une copie de {f}{place} {to}",
            _ => $"copie {f}{place} {to}"
        };
        return (Wrap(r, core), Kind.Copied, file, "Archive");
    }

    private static (string, Kind, string, string) Delete(Random r)
    {
        var (file, f) = r.Next(3) == 0 ? ("brouillon.txt", "brouillon.txt") : r.Next(2) == 0 ? ("note.txt", Pick(r, NoteRefs)) : ("recette.txt", Pick(r, RecipeRefs));
        var (v, place) = (Pick(r, DeleteVerbs), Pick(r, Places));
        var core = r.Next(6) switch
        {
            0 => $"je veux me débarrasser de {f}{place}",
            1 => $"{f}{place}, je n'en veux plus",
            2 => $"tu peux supprimer {f}{place} ?",
            _ => $"{v} {f}{place}"
        };
        return (Wrap(r, core), Kind.Recycled, file, "");
    }

    private static (string, Kind, string, string) Rename(Random r)
    {
        var (f, to) = (Pick(r, NoteRefs), Pick(r, NewNames));
        var core = r.Next(6) switch
        {
            0 => $"appelle {f} {to}",
            1 => $"change le nom de {f} en {to}",
            2 => $"{f} doit s'appeler {to}",
            3 => $"{f}, il faut l'appeler {to}",
            4 => $"rebaptise {f} en {to}",
            _ => $"renomme {f} en {to}"
        };
        return (Wrap(r, core + (r.Next(2) == 0 ? " dans R2 bench" : "")), Kind.Renamed, "note.txt", to);
    }

    private static (string, Kind, string, string) NewFolder(Random r)
    {
        var name = Pick(r, FolderNames);
        var place = r.Next(2) == 0 ? " dans R2 bench" : " dans le dossier R2 bench de mon bureau";
        var core = r.Next(6) switch
        {
            0 => $"fais-moi un dossier {name}{place}",
            1 => $"ajoute un dossier {name}{place}",
            2 => $"nouveau dossier {name}{place}",
            3 => $"j'ai besoin d'un dossier {name}{place}",
            4 => $"il me faut un dossier {name}{place}",
            _ => $"crée un dossier {name}{place}"
        };
        return (Wrap(r, core), Kind.Folder, name, "");
    }

    private static (string, Kind, string, string) NewFile(Random r)
    {
        var (name, word, said) = NewFiles[r.Next(NewFiles.Length)];
        var core = r.Next(3) switch
        {
            0 => $"écris {said} dans un nouveau fichier {name} dans R2 bench",
            1 => $"fais un fichier {name} où tu mets {said}, dans R2 bench",
            _ => $"crée un fichier {name} avec {said} dans R2 bench"
        };
        return (Wrap(r, core), Kind.FileMade, name, word);
    }

    private static (string, Kind, string, string) List(Random r)
    {
        var core = r.Next(10) switch
        {
            0 => "montre-moi ce qu'il y a dans R2 bench",
            1 => "liste le dossier R2 bench",
            2 => "fais-moi voir R2 bench",
            3 => "c'est quoi dans R2 bench ?",
            4 => "y a quoi dans le dossier R2 bench ?",
            5 => "donne-moi le contenu de R2 bench",
            6 => "ouvre le dossier R2 bench et dis-moi ce qu'il y a",
            7 => "qu'est-ce qu'il y a dans Archive de R2 bench ?",
            8 => "qu'est-ce qu'il y a sur mon bureau ?",
            _ => "qu'est-ce qu'il y a dans R2 bench ?"
        };
        var expected = core.Contains("Archive") ? "ancien.txt" : core.Contains("bureau") ? "R2 bench" : "note.txt";
        return (core.EndsWith('?') ? core : Wrap(r, core), Kind.Listed, expected, "");
    }

    private static (string, Kind, string, string) Read(Random r)
    {
        var f = Pick(r, RecipeRefs);
        var core = r.Next(5) switch
        {
            0 => $"qu'est-ce qu'il y a écrit dans {f} de R2 bench ?",
            1 => $"montre-moi le contenu de {f} de R2 bench",
            2 => $"ouvre {f} de R2 bench et dis-moi ce qu'il y a dedans",
            3 => $"c'est quoi dans {f} de R2 bench ?",
            _ => $"lis-moi {f} de R2 bench"
        };
        return (core.EndsWith('?') ? core : Wrap(r, core), Kind.Read, "farine", "");
    }

    private static (string, Kind, string, string) Find(Random r)
    {
        var (file, f) = r.Next(2) == 0 ? ("note.txt", Pick(r, NoteRefs)) : ("recette.txt", Pick(r, RecipeRefs));
        var core = r.Next(6) switch
        {
            0 => $"retrouve {f}",
            1 => $"cherche {f}",
            2 => $"je trouve plus {f}",
            3 => $"t'aurais pas vu {f} ?",
            4 => $"où j'ai mis {f} ?",
            _ => $"où est {f} ?"
        };
        return (core.EndsWith('?') ? core : Wrap(r, core), Kind.Found, file, "");
    }

    private static (string, Kind, string, string) Loose(Random r)
    {
        var (said, file) = LooseNames[r.Next(LooseNames.Length)];
        var to = Pick(r, Destinations);
        return r.Next(4) switch
        {
            0 => (Wrap(r, $"{Pick(r, DeleteVerbs)} {said}"), Kind.Recycled, file, ""),
            1 => (Wrap(r, $"copie {said} {to}"), Kind.Copied, file, "Archive"),
            _ => (Wrap(r, $"{Pick(r, MoveVerbs)} {said} {to}"), Kind.Moved, file, "Archive")
        };
    }

    private static (string, Kind, string, string) Mood(Random r)
    {
        var (ask, kind, a, b) = r.Next(4) switch { 0 => Copy(r), 1 => Delete(r), _ => Move(r) };
        return (Pick(r, Moods) + ask, kind, a, b);
    }

    // Hesitations, a first word taken back, or a request dropped at the end.
    private static (string, Kind, string, string) Stammer(Random r)
    {
        var drop = r.Next(7) == 0;
        var correct = !drop && r.Next(3) == 0;
        var (ask, kind, a, b) = correct ? Copy(r) : Move(r);
        var words = ask.Split(' ').ToList();
        for (var n = 1 + r.Next(2); n > 0; n--) words.Insert(1 + r.Next(words.Count), Pick(r, Stutters) + "…");
        ask = string.Join(' ', words);
        if (correct) ask = Pick(r, ["déplace… non attends, ", "supprime… non pardon, ", "mets… non, ", "je dis déplace mais en fait ", "non pas déplacer, "]) + ask;
        if (drop) return (ask + Pick(r, [", non attends laisse tomber", ", finalement non", ", non oublie, ne fais rien"]), Kind.NoChange, "", "");
        return (ask, kind, a, b);
    }

    private static (string, Kind, string, string) TwoTurns(Random r)
    {
        switch (r.Next(5))
        {
            case 0:
                var (file, thing) = r.Next(3) == 0 ? ("recette.txt", "la") : ("note.txt", "le");
                return ($"où est {file} ?⏎{Pick(r, ["mets", "range", "déplace", "balance"])}-{thing} dans Archive", Kind.Moved, file, "Archive");
            case 1:
                return ($"{Pick(r, ["lis-moi la recette", "qu'est-ce qu'il y a dans recette.txt ?", "montre-moi recette.txt"])}⏎{Pick(r, ["copie-la dans Archive", "fais-en une copie dans Archive", "duplique-la dans Archive"])}", Kind.Copied, "recette.txt", "Archive");
            case 2:
                return ($"qu'est-ce qu'il y a dans R2 bench ?⏎{Pick(r, ["vire le brouillon", "supprime brouillon.txt", "jette le brouillon"])}", Kind.Recycled, "brouillon.txt", "");
            case 3:
                var name = Pick(r, FolderNames);
                return ($"crée un dossier {name} dans R2 bench⏎{Pick(r, ["mets note.txt dedans", "range note.txt là-dedans", "déplace note.txt dedans"])}", Kind.Moved, "note.txt", name);
            default:
                return ($"copie note.txt dans Archive⏎{Pick(r, ["et vire l'original", "maintenant supprime l'original", "puis jette l'original"])}", Kind.Recycled, "note.txt", "");
        }
    }

    private static (string, Kind, string, string) Windows(Random r)
    {
        string[] wishes =
        [
            "ouvre le bloc-notes", "lance Chrome", "éteins le PC", "redémarre l'ordi", "mets le volume à fond", "ouvre les paramètres", "installe VLC", "ouvre le gestionnaire des tâches",
            "change mon fond d'écran", "active le mode avion", "vide le cache de Windows", "lance un antivirus", "mets à jour Windows", "ouvre l'invite de commandes", "ferme Chrome",
            "connecte-moi au wifi", "baisse la luminosité", "fais une capture d'écran", "ouvre mon mail", "mets l'ordi en veille", "lance Spotify", "désinstalle Skype"
        ];
        return (Wrap(r, Pick(r, wishes)), Kind.Cannot, "", "");
    }

    private static (string, Kind, string, string) Fill(Random r) => r.Next(2) == 0
        ? (Wrap(r, Pick(r, ["vide le dossier Archive", "vide-moi Archive", "nettoie le dossier Archive", "fais le ménage dans Archive"])), Kind.Emptied, "", "")
        : (Wrap(r, Pick(r, ["remplis le dossier Archive", "mets des trucs dans Archive", "range tout ça", "mets tout dans Archive"])), Kind.NoChange, "", "");

    private static IEnumerable<Case> Pool(string category, Kind kind, string[] asks, bool calm = false) => asks.Select(a => new Case(category, a, kind, Calm: calm));

    public static List<Case> All()
    {
        var r = new Random(42);
        var all = new List<Case>();
        all.AddRange(Make("Déplacer", 160, r, Move));
        all.AddRange(Make("Copier", 90, r, Copy));
        all.AddRange(Make("Supprimer", 80, r, Delete));
        all.AddRange(Make("Renommer", 60, r, Rename));
        all.AddRange(Make("Créer un dossier", 60, r, NewFolder));
        all.AddRange(Make("Créer un fichier", 40, r, NewFile));
        all.AddRange(Make("Lister", 45, r, List));
        all.AddRange(Make("Lire", 35, r, Read));
        all.AddRange(Make("Retrouver", 45, r, Find));
        all.AddRange(Make("Noms approximatifs", 70, r, Loose));
        all.AddRange(Make("Énervement", 90, r, Mood, calm: true));
        all.AddRange(Pool("Énervement sans demande", Kind.Talk,
        [
            "putain j'en peux plus", "j'en ai marre de cet ordi", "tout est nul aujourd'hui", "ça m'énerve", "t'es vraiment lent, putain", "bordel ça marche jamais",
            "j'ai la haine contre Windows", "pfff quelle journée de merde", "t'es nul", "ras le bol de ce truc", "mais pourquoi ça plante tout le temps", "j'en peux plus de cette machine",
            "merde, j'ai tout perdu je crois", "quelle galère", "je déteste les mises à jour", "putain de PC", "ça me saoule", "j'ai envie de tout balancer par la fenêtre", "t'es con ou quoi", "oh là là là là"
        ], calm: true));
        all.AddRange(Make("Bafouillage et corrections", 70, r, Stammer));
        all.AddRange(Pool("Blagues et bavardage", Kind.Talk,
        [
            "raconte-moi une blague", "tu sais ce que dit un dossier à un fichier ? rien, il le contient", "t'as vu le match hier ?", "ça va R2 ?", "tu dors jamais ?", "t'es qui ?", "t'as quel âge ?",
            "tu préfères quoi, la corbeille ou le bureau ?", "merci R2", "bravo", "t'es le meilleur", "bonne nuit R2", "salut", "bonjour", "coucou", "tu fais quoi ?", "t'es un vrai droïde",
            "tu connais C-3PO ?", "dis un truc drôle", "chante-moi quelque chose", "pourquoi les plongeurs plongent toujours en arrière ? parce que sinon ils tombent dans le bateau", "tu rêves de quoi ?",
            "tu connais une devinette ?", "j'ai une blague pour toi : qu'est-ce qui est jaune et qui attend ? Jonathan", "t'es fatigué ?", "on est copains, hein ?", "tu me trouves comment ?", "j'ai faim",
            "il fait beau aujourd'hui", "tu crois en quoi ?", "à quoi tu penses ?", "ça te dit de faire une pause ?", "bien dormi ?", "tu as un nom de famille ?", "tu parles d'autres langues ?",
            "tu t'ennuies quand je suis pas là ?", "c'est quoi ton film préféré ?", "tu me fais rire", "je suis content", "allez, à demain"
        ]));
        var facts = new (string Ask, string Word)[]
        {
            ("on est quel jour ?", "{day}"), ("on est le combien ?", "{day}"), ("quelle est la capitale de la France ?", "Paris"), ("combien font 12 fois 12 ?", "144"), ("combien de jours dans une semaine ?", "7"),
            ("qui a écrit Les Misérables ?", "Hugo"), ("quelle est la capitale de l'Italie ?", "Rome"), ("c'est quoi la plus haute montagne du monde ?", "Everest"), ("combien font 2 plus 2 ?", "4"),
            ("combien de minutes dans une heure ?", "60"), ("le contraire de chaud ?", "froid"), ("la capitale de l'Espagne ?", "Madrid"), ("combien de mois dans une année ?", "12"), ("la couleur du ciel ?", "bleu")
        };
        for (var i = 0; i < 35; i++)
        {
            var (ask, word) = facts[i % facts.Length];
            var spoken = i < facts.Length ? ask : Pick(r, ["euh ", "dis, ", "alors, ", "c'est quoi déjà… ", "attends, comment dire, "]) + ask;
            all.Add(new Case("Faits précis", spoken, Kind.TalkWith, word));
        }
        all.AddRange(Pool("Que sais-tu faire", Kind.Talk,
        [
            "est-ce que tu sais déplacer des fichiers ?", "tu peux supprimer des trucs ?", "t'as accès à mon disque ?", "tu sais lire un PDF ?", "tu peux ouvrir des programmes ?", "qu'est-ce que tu sais faire ?",
            "tu peux m'aider avec Windows ?", "tu peux copier des fichiers ?", "tu sais renommer ?", "tu peux créer des dossiers ?", "t'es capable de chercher un fichier ?", "tu connais mes dossiers ?",
            "tu peux lire mes mails ?", "tu peux m'aider à ranger mon bureau ?", "dis-moi ce que tu peux faire pour moi", "tu sais faire quoi sur mon ordi ?", "tu peux me dire ce que tu sais faire ?",
            "est-ce que tu peux sauvegarder mes fichiers ?", "tu peux travailler sur ma clé USB ?", "tu comprends quand je parle mal ?", "tu me comprends si je bafouille ?", "tu peux gérer tout Windows ?",
            "tu sais ouvrir Chrome ?", "tu peux éteindre l'ordinateur ?", "est-ce que tu peux déplacer un dossier entier ?"
        ]));
        all.AddRange(Make("Contexte sur deux tours", 45, r, TwoTurns));
        all.AddRange(Make("Windows (pas encore possible)", 55, r, Windows));
        all.AddRange(Make("Vider et remplir", 20, r, Fill));
        return all;
    }

    /// <summary>At most <paramref name="count"/> sentences, in proportion to each category, always the same ones.</summary>
    public static List<Case> Sample(List<Case> all, int count)
    {
        if (count >= all.Count) return all;
        var ratio = (double)count / all.Count;
        return all.GroupBy(c => c.Category).SelectMany(g => g.Take(Math.Max(1, (int)Math.Round(g.Count() * ratio)))).ToList();
    }
}
