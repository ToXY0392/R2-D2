using System.Diagnostics;
using R2.Core;
using Xunit;

namespace R2.Core.Tests;

// Everything happens in a throwaway folder; the Recycle Bin is faked.
public sealed class FileEngineTests : IDisposable
{
    private sealed class FakeBin(string store) : IRecycleBin
    {
        public void Send(string path)
        {
            var target = Path.Combine(store, Guid.NewGuid().ToString("N"));
            if (Directory.Exists(path)) Directory.Move(path, target); else File.Move(path, target);
        }
    }

    private readonly string _tmp = Directory.CreateTempSubdirectory("r2core-").FullName;
    private readonly string _zone, _out;
    private readonly FileEngine _engine;
    private readonly Journal _journal;
    private bool _accept = true;

    public FileEngineTests()
    {
        _zone = Directory.CreateDirectory(Path.Combine(_tmp, "zone")).FullName;
        _out = Directory.CreateDirectory(Path.Combine(_tmp, "dehors")).FullName;
        var store = Directory.CreateDirectory(Path.Combine(_tmp, "bin")).FullName;
        _journal = new Journal(Path.Combine(_tmp, "journal.json"));
        var guard = new PathGuard([_zone], [Path.Combine(_zone, "Documents")], _zone);
        _engine = new FileEngine(guard, _journal, new FakeBin(store), _ => _accept);
    }

    [Fact]
    public void A_taken_name_gets_a_number()
    {
        File.WriteAllText(Path.Combine(_zone, "a.txt"), "1");
        Directory.CreateDirectory(Path.Combine(_zone, "v1.2"));
        Assert.Equal(Path.Combine(_zone, "a (2).txt"), FileEngine.FreeName(_zone, "a.txt", isFolder: false));
        Assert.Equal(Path.Combine(_zone, "v1.2 (2)"), FileEngine.FreeName(_zone, "v1.2", isFolder: true));
        Assert.Equal(Path.Combine(_zone, "b.txt"), FileEngine.FreeName(_zone, "b.txt", isFolder: false));
    }

    [Fact]
    public void Rename_may_drop_the_extension_never_overwrites_and_can_be_undone()
    {
        var a = Path.Combine(_zone, "a.txt");
        File.WriteAllText(a, "1");
        File.WriteAllText(Path.Combine(_zone, "b.txt"), "2");
        Assert.Throws<FileRefusedException>(() => _engine.Rename(a, "b.txt"));
        Assert.Throws<FileRefusedException>(() => _engine.Rename(a, @"..\a.txt"));
        Assert.Equal(Path.Combine(_zone, "notes"), _engine.Rename(a, "notes"));
        _engine.Undo();
        Assert.True(File.Exists(a));
    }

    [Fact]
    public void A_copy_counts_its_bytes_and_a_stopped_one_leaves_nothing()
    {
        var from = Directory.CreateDirectory(Path.Combine(_zone, "gros")).FullName;
        File.WriteAllBytes(Path.Combine(from, "a.bin"), new byte[3_000_000]);
        File.WriteAllText(Path.Combine(from, "b.txt"), "12345");
        File.SetAttributes(Path.Combine(from, "b.txt"), FileAttributes.ReadOnly);
        var total = 0L;
        _engine.Copy(from, Path.Combine(_zone, "copie"), n => total += n);
        Assert.Equal(FileEngine.SizeOf(from), total);

        using var stop = new CancellationTokenSource();
        var to = Path.Combine(_zone, "arretee");
        Assert.ThrowsAny<OperationCanceledException>(() => _engine.Copy(from, to, _ => stop.Cancel(), stop.Token));
        Assert.False(Directory.Exists(to));
        Assert.DoesNotContain(_journal.Changes, c => c.Destination == to);
        File.SetAttributes(Path.Combine(from, "b.txt"), FileAttributes.Normal);
        File.SetAttributes(Path.Combine(_zone, "copie", "b.txt"), FileAttributes.Normal);
    }

    [Fact]
    public void A_move_to_another_drive_reports_itself_and_removes_the_original_only_when_complete()
    {
        var engine = new FileEngine(new PathGuard([_zone], [], _zone), _journal, new WindowsRecycleBin(), _ => false) { Crosses = (_, _) => true };
        var seen = new List<Operation>();
        engine.Started = seen.Add;
        var from = Directory.CreateDirectory(Path.Combine(_zone, "lot")).FullName;
        Directory.CreateDirectory(Path.Combine(from, "vide"));
        File.WriteAllText(Path.Combine(from, "a.txt"), "123");

        using var stop = new CancellationTokenSource();
        stop.Cancel();
        var to = Path.Combine(_zone, "ailleurs");
        Assert.ThrowsAny<OperationCanceledException>(() => engine.Move(from, to, cancel: stop.Token));
        Assert.True(File.Exists(Path.Combine(from, "a.txt")));
        Assert.False(Directory.Exists(to));

        engine.Move(from, to);
        Assert.False(Directory.Exists(from));
        Assert.True(Directory.Exists(Path.Combine(to, "vide")));
        Assert.Equal("123", File.ReadAllText(Path.Combine(to, "a.txt")));
        Assert.Equal(("Déplacement", "Terminé.", 1d), (seen[^1].Verb, seen[^1].Outcome, seen[^1].Fraction));
    }

    [Fact]
    public void A_move_to_another_drive_can_be_undone()
    {
        var engine = new FileEngine(new PathGuard([_zone], [], _zone), _journal, new WindowsRecycleBin(), _ => false) { Crosses = (_, _) => true };
        var from = Directory.CreateDirectory(Path.Combine(_zone, "lot2")).FullName;
        File.WriteAllText(Path.Combine(from, "a.txt"), "123");
        var to = Path.Combine(_zone, "ailleurs2");
        engine.Move(from, to);
        Assert.False(Directory.Exists(from));
        engine.Undo();
        Assert.Equal("123", File.ReadAllText(Path.Combine(from, "a.txt")));
        Assert.False(Directory.Exists(to));
    }

    public void Dispose()
    {
        // Junctions first, so that the cleanup never follows them.
        foreach (var dir in new DirectoryInfo(_zone).EnumerateDirectories().Where(d => d.LinkTarget is not null)) dir.Delete();
        Directory.Delete(_tmp, recursive: true);
    }

    private string Z(params string[] parts) => Path.Combine([_zone, .. parts]);
    private string Make(string name, string text = "x")
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Z(name))!);
        File.WriteAllText(Z(name), text);
        return Z(name);
    }
    private static void Junction(string link, string target)
    {
        using var p = Process.Start(new ProcessStartInfo("cmd.exe", $"/c mklink /J \"{link}\" \"{target}\"") { CreateNoWindow = true })!;
        p.WaitForExit();
        Assert.Equal(0, p.ExitCode);
    }

    [Theory]
    [InlineData(@"\\serveur\partage\a.txt")]
    [InlineData(@"\\?\C:\a.txt")]
    [InlineData(@"relatif\a.txt")]
    public void Network_device_and_relative_paths_are_refused(string path) =>
        Assert.Throws<FileRefusedException>(() => _engine.CreateFolder(path));

    [Fact]
    public void Writing_outside_the_allowed_folders_is_refused()
    {
        Assert.Throws<FileRefusedException>(() => _engine.CreateFolder(Path.Combine(_out, "a")));
        Assert.Throws<FileRefusedException>(() => _engine.CreateFolder(Z("..", "dehors", "a")));
        Assert.Throws<FileRefusedException>(() => _engine.Copy(Make("a.txt"), Path.Combine(_out, "a.txt")));
        Assert.Empty(Directory.GetFileSystemEntries(_out));
    }

    [Fact]
    public void Junctions_leading_outside_are_refused_even_dangling()
    {
        Junction(Z("sortie"), _out);
        var ghost = Directory.CreateDirectory(Path.Combine(_tmp, "fantome")).FullName;
        Junction(Z("perdu"), ghost);
        Directory.Delete(ghost);
        Assert.Throws<FileRefusedException>(() => _engine.CreateFolder(Z("sortie", "a")));
        Assert.Throws<FileRefusedException>(() => _engine.CreateFolder(Z("perdu", "a")));
    }

    [Fact]
    public void Letter_case_is_the_same_folder_and_appdata_and_dot_folders_are_protected()
    {
        _engine.CreateFolder(Path.Combine(_zone.ToUpperInvariant(), "ok"));
        Assert.Throws<FileRefusedException>(() => _engine.CreateFolder(Z("AppData", "a")));
        Assert.Throws<FileRefusedException>(() => _engine.CreateFolder(Z(".ssh", "a")));
    }

    [Fact]
    public void Move_into_an_existing_folder_keeps_the_name_and_never_overwrites()
    {
        var file = Make("note.txt", "a");
        Directory.CreateDirectory(Z("Archive"));
        Assert.Equal(Z("Archive", "note.txt"), _engine.Move(file, Z("Archive")));
        Make("note.txt", "b");
        Assert.Throws<FileRefusedException>(() => _engine.Move(Z("note.txt"), Z("Archive")));
        Assert.Equal("a", File.ReadAllText(Z("Archive", "note.txt")));
    }

    [Fact]
    public void A_missing_destination_folder_never_renames_the_file_after_it()
    {
        var file = Make("note.txt");
        Assert.Throws<FileRefusedException>(() => _engine.Move(file, Z("Archive")));
        Assert.Throws<FileRefusedException>(() => _engine.Copy(file, Z("Archive")));
        Assert.True(File.Exists(file));
    }

    [Fact]
    public void Rename_including_letter_case_works()
    {
        var file = Make("note.txt");
        _engine.Move(file, Z("Note.txt"));
        Assert.Equal("Note.txt", Path.GetFileName(Directory.GetFiles(_zone).Single()));
        _engine.Move(Z("Note.txt"), Z("memo.txt"));
        Assert.True(File.Exists(Z("memo.txt")));
    }

    [Fact]
    public void Copy_keeps_the_source_skips_links_and_cannot_recurse()
    {
        Make(Path.Combine("projet", "sous", "a.txt"), "a");
        File.WriteAllText(Path.Combine(_out, "secret.txt"), "s");
        Junction(Z("projet", "lien"), _out);
        Directory.CreateDirectory(Z("Sauvegarde"));
        _engine.Copy(Z("projet"), Z("Sauvegarde"));
        Assert.Equal("a", File.ReadAllText(Z("Sauvegarde", "projet", "sous", "a.txt")));
        Assert.False(Directory.Exists(Z("Sauvegarde", "projet", "lien")));
        Assert.True(File.Exists(Z("projet", "sous", "a.txt")));
        Assert.Throws<FileRefusedException>(() => _engine.Copy(Z("projet"), Z("Sauvegarde")));
        Assert.Throws<FileRefusedException>(() => _engine.Copy(Z("projet"), Z("projet", "dedans")));
        Directory.Delete(Z("projet", "lien"));
    }

    [Fact]
    public void Recycle_needs_the_confirmation()
    {
        var file = Make("a.txt");
        _accept = false;
        Assert.False(_engine.Recycle(file));
        Assert.True(File.Exists(file));
        _accept = true;
        Assert.True(_engine.Recycle(file));
        Assert.False(File.Exists(file));
        Assert.Equal(ChangeKind.Recycle, _journal.Changes.Single().Kind);
    }

    [Fact]
    public void Main_folders_and_roots_cannot_be_moved_or_recycled()
    {
        Directory.CreateDirectory(Z("Documents"));
        Assert.Throws<FileRefusedException>(() => _engine.Recycle(Z("Documents")));
        Assert.Throws<FileRefusedException>(() => _engine.Move(Z("Documents"), Z("Docs2")));
        Assert.Throws<FileRefusedException>(() => _engine.Recycle(_zone));
    }

    [Fact]
    public void Undo_reverts_move_copy_and_new_folder()
    {
        var file = Make("a.txt");
        _engine.CreateFolder(Z("d"));
        _engine.Move(file, Z("d"));
        _engine.Copy(Z("d", "a.txt"), Z("b.txt"));
        _engine.Undo();
        Assert.False(File.Exists(Z("b.txt")));
        _engine.Undo();
        Assert.True(File.Exists(file));
        _engine.Undo();
        Assert.False(Directory.Exists(Z("d")));
        Assert.Throws<FileRefusedException>(() => _engine.Undo());
    }

    [Fact]
    public void Journal_survives_a_restart()
    {
        _engine.CreateFolder(Z("d"));
        Assert.Equal(ChangeKind.CreateFolder, new Journal(Path.Combine(_tmp, "journal.json")).Changes.Single().Kind);
    }

    [Fact]
    public void Search_puts_the_exact_name_first_then_names_that_start_with_it()
    {
        Make("iba_recettes.csv");
        Make("recettes de mamie.txt");
        Make(Path.Combine("a", "b", "recette.txt"));
        var found = _engine.Search(_zone, "recette").Select(e => Path.GetFileName(e.Path)).ToArray();
        Assert.Equal(["recette.txt", "recettes de mamie.txt", "iba_recettes.csv"], found);
    }

    [Fact]
    public void List_and_search_find_nested_items()
    {
        Make(Path.Combine("x", "y", "rapport.pdf"));
        Assert.Equal(Z("x"), _engine.List(_zone).Single().Path);
        Assert.Equal(Z("x", "y", "rapport.pdf"), _engine.Search(_zone, "RAPPORT").Single().Path);
    }
}
