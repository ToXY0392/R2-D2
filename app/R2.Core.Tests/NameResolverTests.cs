using R2.Core;
using Xunit;

namespace R2.Core.Tests;

public sealed class NameResolverTests : IDisposable
{
    private readonly string _zone = Directory.CreateTempSubdirectory("r2names-").FullName;
    private readonly string _bench;

    public NameResolverTests()
    {
        _bench = Path.Combine(_zone, "R2 bench");
        Directory.CreateDirectory(Path.Combine(_bench, "Archive"));
        File.WriteAllText(Path.Combine(_bench, "note.txt"), "n");
    }

    public void Dispose() => Directory.Delete(_zone, recursive: true);

    private NameResolver Names(string asked) => new([_zone], asked);

    [Fact]
    public void A_wrong_path_is_found_by_its_name() =>
        Assert.Equal(Path.Combine(_bench, "note.txt"), Names("déplace note.txt").Existing(Path.Combine(_zone, "ailleurs", "note.txt")));

    [Fact]
    public void The_user_chooses_between_two_items_of_the_same_name()
    {
        Directory.CreateDirectory(Path.Combine(_zone, "Autre"));
        File.WriteAllText(Path.Combine(_zone, "Autre", "note.txt"), "n");
        Assert.Contains("Plusieurs", Assert.Throws<FileRefusedException>(() => Names("déplace note.txt").Existing("note.txt")).Message);
        Assert.Equal(Path.Combine(_bench, "note.txt"), Names("déplace note.txt de R2 bench").Existing("note.txt"));
    }

    [Fact]
    public void Folders_written_in_the_wrong_order_resolve_to_the_one_the_user_named() =>
        Assert.Equal(Path.Combine(_bench, "Archive"), Names("Déplace note.txt dans le dossier Archive de R2 bench")
            .Destination(Path.Combine(_zone, "Archive", "R2 bench", "note.txt"), Path.Combine(_bench, "note.txt")));

    [Fact]
    public void A_new_name_stays_next_to_its_source() =>
        Assert.Equal(Path.Combine(_bench, "memo.txt"), Names("renomme note.txt en memo.txt").Destination("memo.txt", Path.Combine(_bench, "note.txt")));

    [Fact]
    public void An_invented_name_in_a_wrong_folder_is_dropped() =>
        Assert.Equal(Path.Combine(_bench, "Archive"), Names("un double de note.txt dans Archive, dossier R2 bench")
            .Destination(Path.Combine(_bench, "Archive", "R2 bench", "note_copie.txt"), Path.Combine(_bench, "note.txt")));

    [Fact]
    public void A_named_folder_is_not_created_a_second_time()
    {
        var again = Path.Combine(_bench, "Archive", "R2 bench");
        Assert.Equal(_bench, Names("copie note.txt dans Archive de R2 bench").UnwantedCopy(again));
        Assert.Null(Names("crée un dossier R2 bench dans Archive").UnwantedCopy(again));
    }

    [Fact]
    public void The_item_as_its_own_destination_means_the_named_folder()
    {
        var note = Path.Combine(_bench, "note.txt");
        Assert.Equal(Path.Combine(_bench, "Archive"), Names("un double de note.txt dans Archive").Destination(note, note));
    }

    [Fact]
    public void The_folder_it_is_already_in_means_the_named_folder() =>
        Assert.Equal(Path.Combine(_bench, "Archive"), Names("Range note.txt dans Archive, dossier R2 bench").Destination(_bench, Path.Combine(_bench, "note.txt")));

    [Fact]
    public void A_plural_finds_the_singular_folder() =>
        Assert.Equal(Path.Combine(_bench, "Archive"), Names("dans le dossier archives").Existing("archives", folder: true));

    [Fact]
    public void X_de_Y_is_the_folder_X_inside_Y() =>
        Assert.Equal(Path.Combine(_bench, "Archive"), Names("dans Archive de R2 bench").Existing("Archive de R2 bench", folder: true));

    [Theory]
    [InlineData(@"\\serveur\partage\a.txt")]
    [InlineData("//serveur/partage/a.txt")]
    public void Network_paths_are_not_probed(string path) => Assert.Throws<FileRefusedException>(() => Names("lis a.txt").Existing(path));

    [Fact]
    public void A_listing_goes_to_the_folder_the_user_named_not_to_its_parent()
    {
        Assert.Equal(_bench, Names("liste de dossier R2 bench sur mon bureau").Listing(_zone));
        Assert.Equal(_zone, Names("liste mon bureau").Listing(_zone));
    }

    [Fact]
    public void A_new_file_goes_in_the_folder_the_user_named_when_the_model_wrote_its_parent()
    {
        Assert.Equal(Path.Combine(_bench, "brouillon 2.txt"), Names("dans R2 bench tu crées un fichier texte appelé brouillon 2").CreationIn(Path.Combine(_zone, "brouillon 2.txt")));
        Assert.Equal(Path.Combine(_zone, "brouillon 2.txt"), Names("crée un fichier brouillon 2").CreationIn(Path.Combine(_zone, "brouillon 2.txt")));
        // A new file that carries the name of the folder is not sent inside it.
        Assert.Equal(Path.Combine(_zone, "R2 bench.txt"), Names("crée R2 bench").CreationIn(Path.Combine(_zone, "R2 bench.txt")));
    }
}
