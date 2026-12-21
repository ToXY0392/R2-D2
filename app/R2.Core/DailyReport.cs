namespace R2.Core;

/// <summary>A markdown summary of what R2 did on one day, from the journal.</summary>
public static class DailyReport
{
    public static string Build(IEnumerable<Change> changes, DateOnly day)
    {
        var today = changes.Where(c => DateOnly.FromDateTime(c.At.LocalDateTime) == day).OrderBy(c => c.At).ToList();
        var done = today.Where(c => !c.Undone).ToList();
        var text = new System.Text.StringBuilder();
        text.Append("# Rapport du ").Append(day.ToString("dd/MM/yyyy")).Append("\n\n");
        if (today.Count == 0) return text.Append("R2 n’a rien changé ce jour-là.\n").ToString();

        Section(text, "Rangé", done.Where(c => c.Kind is ChangeKind.Move), c => $"{Name(c.Source)} → {c.Destination}");
        Section(text, "Copié", done.Where(c => c.Kind is ChangeKind.Copy), c => $"{Name(c.Source)} → {c.Destination}");
        Section(text, "Créé", done.Where(c => c.Kind is ChangeKind.CreateFolder or ChangeKind.CreateFile), c => c.Source);
        var recycled = done.Where(c => c.Kind is ChangeKind.Recycle).ToList();
        Section(text, "Mis à la Corbeille", recycled, c => c.Source);
        Section(text, "Annulé", today.Where(c => c.Undone), c => $"{Kind(c.Kind)} : {c.Source}");

        text.Append("## À vous de jouer\n\n");
        text.Append(recycled.Count == 0
            ? "Rien n’attend.\n"
            : $"{recycled.Count} élément(s) dans la Corbeille : à restaurer ou à vider quand vous voulez.\n");
        return text.ToString();
    }

    private static void Section(System.Text.StringBuilder text, string title, IEnumerable<Change> items, Func<Change, string> line)
    {
        var list = items.ToList();
        if (list.Count == 0) return;
        text.Append("## ").Append(title).Append(" (").Append(list.Count).Append(")\n\n");
        foreach (var item in list) text.Append("- ").Append(line(item)).Append('\n');
        text.Append('\n');
    }

    private static string Name(string path) => Path.GetFileName(path.TrimEnd('\\', '/')) is { Length: > 0 } n ? n : path;

    private static string Kind(ChangeKind kind) => kind switch
    {
        ChangeKind.Move => "déplacement",
        ChangeKind.Copy => "copie",
        ChangeKind.Recycle => "Corbeille",
        _ => "création"
    };
}
