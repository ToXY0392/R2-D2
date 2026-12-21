namespace R2.Core;

/// <summary>A refused or impossible operation. The message is safe to show to the user (French).</summary>
public class FileRefusedException(string message) : Exception(message);

/// <summary>Where R2 may write. Every path that is changed goes through <see cref="Writable"/>.</summary>
public sealed class PathGuard
{
    private readonly string[] _roots;
    private readonly string[] _mainFolders;
    private readonly string? _home;

    /// <param name="writeRoots">Folders R2 may change.</param>
    /// <param name="mainFolders">Folders that can never be moved or recycled themselves (Desktop, Documents…).</param>
    /// <param name="profile">User profile: its AppData and dot folders are never writable.</param>
    public PathGuard(IEnumerable<string> writeRoots, IEnumerable<string>? mainFolders = null, string? profile = null)
    {
        _roots = writeRoots.Select(r => Real(Path.GetFullPath(r))).ToArray();
        _mainFolders = (mainFolders ?? []).Select(f => Real(Path.GetFullPath(f))).ToArray();
        _home = profile is null ? null : Real(Path.GetFullPath(profile));
    }

    /// <summary>The user profile, the user's own folders at the root of the system drive (see <see cref="UserFolders.OpenFolders"/>) and every other drive. Windows and Program Files stay read-only.</summary>
    public static PathGuard ForCurrentUser()
    {
        var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        var system = Path.GetPathRoot(Environment.SystemDirectory)!;
        var drives = DriveInfo.GetDrives().Where(d => d.IsReady && !d.Name.Equals(system, StringComparison.OrdinalIgnoreCase)).Select(d => d.Name);
        var main = new[] { Environment.SpecialFolder.DesktopDirectory, Environment.SpecialFolder.MyDocuments, Environment.SpecialFolder.MyPictures, Environment.SpecialFolder.MyMusic, Environment.SpecialFolder.MyVideos }
            .Select(Environment.GetFolderPath).Where(p => p.Length > 0).Append(Path.Combine(home, "Downloads")).Append(home);
        return new PathGuard(drives.Append(home).Concat(UserFolders.OpenFolders(system)), main, home);
    }

    /// <summary>Full path, refusing network and device paths.</summary>
    public static string Full(string path)
    {
        if (string.IsNullOrWhiteSpace(path)) throw new FileRefusedException("Chemin vide.");
        if (path.StartsWith(@"\\") || path.StartsWith("//")) throw new FileRefusedException("Chemin réseau ou spécial refusé.");
        if (!Path.IsPathFullyQualified(path)) throw new FileRefusedException("Chemin complet attendu : " + path);
        return Path.TrimEndingDirectorySeparator(Path.GetFullPath(path));
    }

    /// <summary>The real path if it may be changed; links and junctions are followed first.</summary>
    public string Writable(string path)
    {
        var real = Real(Full(path));
        if (!_roots.Any(root => IsInside(real, root))) throw new FileRefusedException("Écriture interdite à cet endroit : " + path);
        if (_home is not null && IsInside(real, _home))
        {
            var top = Path.GetRelativePath(_home, real).Split(Path.DirectorySeparatorChar)[0];
            if (top.Equals("AppData", StringComparison.OrdinalIgnoreCase) || (top.Length > 1 && top[0] == '.' && top != ".."))
                throw new FileRefusedException("Dossier système ou caché du profil : écriture interdite.");
        }
        return real;
    }

    /// <summary>Same as <see cref="Writable"/>, and the item itself may be moved or recycled.</summary>
    public string Movable(string path)
    {
        var real = Writable(path);
        if (_roots.Concat(_mainFolders).Any(f => f.Equals(real, StringComparison.OrdinalIgnoreCase)))
            throw new FileRefusedException("Impossible de déplacer ou supprimer un dossier principal.");
        return real;
    }

    public static bool IsInside(string path, string root) =>
        path.Equals(root, StringComparison.OrdinalIgnoreCase) ||
        path.StartsWith(Path.EndsInDirectorySeparator(root) ? root : root + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase);

    // Resolves every link on the existing part of the path and keeps the not-yet-created tail.
    private static string Real(string full, int depth = 0)
    {
        if (depth > 16) throw new FileRefusedException("Liens trop imbriqués : " + full);
        var root = Path.GetPathRoot(full)!;
        var current = root;
        var parts = full[root.Length..].Split(Path.DirectorySeparatorChar, StringSplitOptions.RemoveEmptyEntries);
        for (var i = 0; i < parts.Length; i++)
        {
            current = Path.Combine(current, parts[i]);
            var info = new DirectoryInfo(current);
            var target = info.LinkTarget ?? new FileInfo(current).LinkTarget;
            if (target is null) continue;
            var resolved = Path.GetFullPath(target, Path.GetDirectoryName(current)!);
            return Real(Path.TrimEndingDirectorySeparator(Path.Combine([resolved, .. parts[(i + 1)..]])), depth + 1);
        }
        return Path.TrimEndingDirectorySeparator(current);
    }
}
