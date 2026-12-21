using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace R2.Core;

/// <summary>Finds what the model meant: it often writes a wrong full path, but the right names.</summary>
/// <param name="roots">Where names are looked up.</param>
/// <param name="asked">What the user said.</param>
public sealed class NameResolver(IReadOnlyList<string> roots, string asked)
{
    private static readonly HashSet<string> Skipped = new(StringComparer.OrdinalIgnoreCase)
        { "Windows", "AppData", "node_modules", ".git", "$Recycle.Bin", "System Volume Information" };
    // French names the user says for Windows folders.
    private static readonly Dictionary<string, string> Spoken = new()
        { ["desktop"] = "bureau", ["downloads"] = "telechargements", ["pictures"] = "images", ["music"] = "musique", ["videos"] = "videos" };

    private readonly string _asked = Flat(asked);

    /// <summary>Lower case, no accents, straight apostrophes.</summary>
    public static string Flat(string text) =>
        new string(text.Normalize(NormalizationForm.FormD).Where(c => CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark).ToArray())
            .Replace('’', '\'').ToLowerInvariant();

    /// <summary>An existing item: the given path if it exists, otherwise the best match by name.</summary>
    public string Existing(string given, bool folder = false)
    {
        given = Unfilled(given);
        Check(given);
        if (Path.IsPathFullyQualified(given) && Path.Exists(given) && (!folder || Directory.Exists(given))) return Path.GetFullPath(given);
        var parts = Segments(given);
        if (parts.Length == 0) throw new FileRefusedException("Chemin vide.");
        var name = parts[^1];
        if (folder)
        {
            var wanted = Flat(name);
            var root = roots.FirstOrDefault(r => Flat(Path.GetFileName(r)) == wanted || Spoken.GetValueOrDefault(Flat(Path.GetFileName(r))) == wanted);
            if (root is not null) return root;
        }
        List<string> Matches(string wanted, bool plural = false) => Find(wanted, plural).Where(p => !folder || Directory.Exists(p)).ToList();
        var matches = Matches(name);
        if (matches.Count == 0) matches = Matches(name, plural: true);
        // "Photo de Essai": the item Photo inside the folder Essai.
        for (var of = Regex.Match(name, " (de|du|dans) (le dossier |dossier )?"); matches.Count == 0 && of.Success; of = of.NextMatch())
        {
            var parent = Flat(name[(of.Index + of.Length)..]);
            matches = Matches(name[..of.Index]).Where(p => Flat(Path.GetFileName(Path.GetDirectoryName(p)!)) == parent).ToList();
        }
        // "archives R2 bench": the item written first, inside the folder written last.
        var words = name.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        for (var cut = 1; matches.Count == 0 && cut < words.Length; cut++)
        {
            var parent = Flat(string.Join(' ', words[cut..]));
            var child = string.Join(' ', words[..cut]);
            matches = Matches(child).Concat(Matches(child, plural: true)).Distinct()
                .Where(p => Flat(Path.GetFileName(Path.GetDirectoryName(p)!)) == parent).ToList();
        }
        return Best(matches, given)
            ?? throw new NotFoundException("Introuvable : « " + name + " » n’existe pas dans les dossiers de l’utilisateur.");
    }

    /// <summary>Where <paramref name="source"/> goes when moved or copied to what the model wrote.</summary>
    public string Destination(string given, string source)
    {
        var to = Written(given, source);
        // The item itself, or the folder it is already in, as destination: take the folder next to it that the user named.
        if ((to.Equals(source, StringComparison.Ordinal) || to.Equals(Path.GetDirectoryName(source), StringComparison.OrdinalIgnoreCase)) && Directory.Exists(Path.GetDirectoryName(source)))
        {
            var named = Directory.EnumerateDirectories(Path.GetDirectoryName(source)!).Where(d => Mentioned(Path.GetFileName(d))).ToList();
            if (named.Count == 1) return named[0];
        }
        return to;
    }

    private string Written(string given, string source)
    {
        given = Unfilled(given);
        Check(given);
        var full = Path.IsPathFullyQualified(given) ? Path.GetFullPath(given) : null;
        if (full is not null && Path.Exists(full)) return full;
        var parts = Segments(given);
        if (parts.Length == 0) throw new FileRefusedException("Destination vide.");
        var name = parts[^1];
        var home = Path.GetDirectoryName(source)!;
        var near = Path.Combine(home, name);
        if (Directory.Exists(near)) return near;
        // "name.ext" (or a folder copied under a new name) is a new item; anything else names a folder.
        if (!Path.HasExtension(name) && !Directory.Exists(source)) return Existing(given, folder: true);
        // Folders written in the wrong order: take the one the user named next to the source.
        // A new name the user never said is dropped with the wrong path.
        var keepsName = Flat(name) == Flat(Path.GetFileName(source)) || !Said(Flat(Path.GetFileNameWithoutExtension(name)));
        if (keepsName && !(full is not null && Directory.Exists(Path.GetDirectoryName(full))))
        {
            var sub = parts[..^1].Reverse().Select(p => Path.Combine(home, p)).FirstOrDefault(d => Mentioned(Path.GetFileName(d)) && Directory.Exists(d));
            if (sub is not null) return sub;
        }
        if (full is null) return parts.Length > 1 ? Path.Combine(Existing(string.Join('\\', parts[..^1]), folder: true), name) : near;
        var parent = Path.GetDirectoryName(full)!;
        var parentName = Path.GetFileName(parent);
        // A new name stays next to its source unless the user named the other folder.
        if (!Mentioned(parentName)) return near;
        if (Directory.Exists(parent)) return full;
        var sibling = Path.Combine(home, parentName);
        return Path.Combine(Directory.Exists(sibling) ? sibling : Existing(parent, folder: true), name);
    }

    /// <summary>A new file or folder: keep the path if its parent exists, otherwise find that parent.</summary>
    public string Creation(string given) => InNamedFolder(Created(given));

    // The model often drops the folder the user named ("dans R2 bench") and aims at its parent:
    // the new item goes into the named folder next to where it was aimed.
    private string InNamedFolder(string path)
    {
        var parent = Path.IsPathFullyQualified(path) ? Path.GetDirectoryName(path) : null;
        if (parent is null || !Directory.Exists(parent)) return path;
        var named = Directory.EnumerateDirectories(parent)
            .Where(d => !d.Equals(path, StringComparison.OrdinalIgnoreCase) && Mentioned(Path.GetFileName(d))).ToList();
        return named.Count == 1 ? Path.Combine(named[0], Path.GetFileName(path)) : path;
    }

    private string Created(string given)
    {
        given = Unfilled(given);
        Check(given);
        var parts = Segments(given);
        if (parts.Length == 0) throw new FileRefusedException("Chemin vide.");
        if (Path.IsPathFullyQualified(given) && Directory.Exists(Path.GetDirectoryName(given)))
        {
            var full = Path.GetFullPath(given);
            var parent = Path.GetDirectoryName(full)!;
            // The model often writes the folder above the one the user named: take the named folder inside it.
            if (Path.GetFileName(parent) is { Length: > 0 } parentName && !Mentioned(parentName))
            {
                var named = Directory.EnumerateDirectories(parent).Where(d => Mentioned(Path.GetFileName(d))).ToList();
                if (named.Count == 1) return Path.Combine(named[0], Path.GetFileName(full));
            }
            return full;
        }
        if (parts.Length < 2) return given;
        // A parent that exists nowhere is a new folder: keep the path as written.
        try { return Path.Combine(Existing(string.Join('\\', parts[..^1]), folder: true), parts[^1]); }
        catch (NotFoundException) { return given; }
    }

    /// <summary>The folder to list: the model often aims at the parent of the folder the user named.</summary>
    public string Listing(string folder)
    {
        var named = Directory.EnumerateDirectories(folder).Where(d => Mentioned(Path.GetFileName(d))).ToList();
        return named.Count == 1 ? named[0] : folder;
    }

    /// <summary>The existing folder of that name, when the user did not ask for a new one.</summary>
    public string? UnwantedCopy(string folder)
    {
        if (Regex.IsMatch(_asked, @"\b(cree|creer|nouveau|nouvelle|nouveaux)\b|\b(fais|ajoute)\b.*\bdossier\b")) return null;
        var name = Path.GetFileName(Path.TrimEndingDirectorySeparator(folder));
        return Mentioned(name) ? Find(name).FirstOrDefault(Directory.Exists) : null;
    }

    // Spoken filler at the end of a sentence ("Archive patata", "Archive quoi") is not part of a name.
    private static readonly Regex Filler = new(@"([\s\\/]+(patata|patati|quoi|hein|stp|merci|et tout|vite fait|tout de suite|maintenant|s['’]il te pla[iî]t))+$", RegexOptions.IgnoreCase);

    private static string Unfilled(string given) => Filler.Replace(given.Trim(), "");

    // Network paths are never probed.
    private static void Check(string path)
    {
        if (path.StartsWith(@"\\") || path.StartsWith("//")) throw new FileRefusedException("Chemin réseau ou spécial refusé.");
    }

    private static string[] Segments(string path) =>
        path.Split(['\\', '/'], StringSplitOptions.RemoveEmptyEntries).Where(s => !(s.Length == 2 && s[1] == ':')).ToArray();

    // Whole words only: a folder called "A" is not named by "vas-y".
    private bool Said(string word) => Regex.IsMatch(_asked, "(^|[^a-z0-9])" + Regex.Escape(word) + "($|[^a-z0-9-])");

    private bool Mentioned(string name) => Said(Flat(name)) || (Spoken.TryGetValue(Flat(name), out var french) && Said(french));

    // Every item called `name` below the roots, shallow first. `plural` ignores a final "s".
    private List<string> Find(string name, bool plural = false)
    {
        string Key(string text) => plural && Flat(text) is [.. var stem, 's'] ? stem : Flat(text);
        var want = Key(name);
        // "la recette" names recette.txt: a name without extension also matches a file without its extension.
        var stem = !Path.HasExtension(name);
        var found = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var queue = new Queue<(string Dir, int Depth)>(roots.Select(r => (r, 0)));
        var until = DateTime.UtcNow.AddSeconds(4);
        var options = new EnumerationOptions { IgnoreInaccessible = true, AttributesToSkip = 0 };
        while (queue.Count > 0 && found.Count < 30 && DateTime.UtcNow < until)
        {
            var (dir, depth) = queue.Dequeue();
            if (!seen.Add(dir) || !Directory.Exists(dir)) continue;
            foreach (var item in new DirectoryInfo(dir).EnumerateFileSystemInfos("*", options))
            {
                if (Skipped.Contains(item.Name) || item.Name.StartsWith('.')) continue;
                if (Key(item.Name) == want || (stem && item is FileInfo && Key(Path.GetFileNameWithoutExtension(item.Name)) == want)) found[item.FullName] = item.FullName;
                if (item is DirectoryInfo && item.LinkTarget is null && depth < 5) queue.Enqueue((item.FullName, depth + 1));
            }
        }
        return [.. found.Values];
    }

    // Parent folders the user named count most, then those the model wrote.
    private string? Best(List<string> candidates, string given)
    {
        if (candidates.Count == 0) return null;
        var wrote = Segments(given).Select(Flat).ToHashSet();
        var ranked = candidates.Select(c => (Full: c, Score: Segments(Path.GetDirectoryName(c)!).Sum(p => (Mentioned(p) ? 10 : 0) + (wrote.Contains(Flat(p)) ? 1 : 0))))
            .OrderByDescending(c => c.Score).ToList();
        if (ranked.Count == 1 || ranked[0].Score > ranked[1].Score) return ranked[0].Full;
        var tied = ranked.Where(c => c.Score == ranked[0].Score).Take(6).Select(c => "- " + c.Full);
        throw new FileRefusedException("Plusieurs éléments correspondent, demande lequel à l’utilisateur :\n" + string.Join('\n', tied));
    }

    private sealed class NotFoundException(string message) : FileRefusedException(message);
}
