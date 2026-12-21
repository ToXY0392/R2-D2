namespace R2.Core;

/// <summary>Zips a chosen folder into a destination folder. Never replaces an existing archive.</summary>
public static class Backup
{
    /// <returns>The path of the new ZIP, named after the folder and the time.</returns>
    public static string Run(FileEngine engine, string folder, string destination, DateTime now, CancellationToken cancel = default)
    {
        var source = Path.GetFullPath(folder).TrimEnd('\\', '/');
        var target = Path.GetFullPath(destination).TrimEnd('\\', '/');
        if (!Directory.Exists(source)) throw new FileRefusedException("Dossier introuvable : " + folder);
        if (target.Equals(source, StringComparison.OrdinalIgnoreCase) || target.StartsWith(source + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
            throw new FileRefusedException("La destination est dans le dossier à sauvegarder : " + destination);
        if (!Directory.Exists(target)) engine.CreateFolder(target);
        var name = Path.GetFileName(source) is { Length: > 0 } n ? n : "sauvegarde";
        var stem = $"{name}_{now:yyyy-MM-dd_HH-mm}";
        var zip = Path.Combine(target, stem + ".zip");
        for (var i = 2; Path.Exists(zip); i++) zip = Path.Combine(target, $"{stem}_{i}.zip");
        return engine.Compress([source], zip, cancel);
    }

    /// <summary>Roots of the removable drives that are ready (USB sticks).</summary>
    public static IReadOnlyList<string> Removable(IEnumerable<(string Root, DriveType Type, bool Ready)> drives) =>
        drives.Where(d => d.Type == DriveType.Removable && d.Ready).Select(d => d.Root).ToList();

    public static IReadOnlyList<string> Removable() =>
        Removable(DriveInfo.GetDrives().Select(d => (d.Name, d.DriveType, d.IsReady)));
}
