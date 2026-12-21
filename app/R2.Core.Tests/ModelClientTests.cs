using System.Net;
using System.Text.Json.Nodes;
using R2.Core;
using Xunit;

namespace R2.Core.Tests;

public sealed class ModelClientTests : IDisposable
{
    private sealed class FakeModel(params string[] answers) : HttpMessageHandler
    {
        public readonly List<JsonNode> Requests = [];

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancel)
        {
            Requests.Add(JsonNode.Parse(await request.Content!.ReadAsStringAsync(cancel))!);
            var message = answers[Math.Min(Requests.Count, answers.Length) - 1];
            return new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent("{\"choices\":[{\"message\":" + message + "}]}") };
        }
    }

    private sealed class NoBin : IRecycleBin
    {
        public void Send(string path) => throw new InvalidOperationException("nothing may be recycled here");
    }

    private readonly string _zone = Directory.CreateTempSubdirectory("r2model-").FullName;

    public void Dispose() => Directory.Delete(_zone, recursive: true);

    private ModelClient Client(FakeModel fake, Settings? permissions = null)
    {
        var engine = new FileEngine(new PathGuard([_zone]), new Journal(Path.Combine(_zone, "journal.json")), new NoBin(), _ => false);
        return new ModelClient(new HttpClient(fake), "http://model", "m", new FileTools(engine, [_zone]) { Permissions = permissions ?? new(Write: true, Recycle: true) }, new Dictionary<string, string> { ["Bureau"] = _zone });
    }

    private static string Text(string content) => new JsonObject { ["content"] = content }.ToJsonString();

    private static string Call(string name, JsonObject arguments) => new JsonObject
    {
        ["content"] = null,
        ["tool_calls"] = new JsonArray(new JsonObject { ["id"] = "1", ["type"] = "function", ["function"] = new JsonObject { ["name"] = name, ["arguments"] = arguments.ToJsonString() } })
    }.ToJsonString();

    [Fact]
    public async Task An_announced_action_is_forced_with_the_writing_tools_only()
    {
        var fake = new FakeModel(Text("Je vais créer le dossier."), Call("creer_dossier", new() { ["chemin"] = Path.Combine(_zone, "Photos") }), Text("C’est fait."));
        await Client(fake).AskAsync("Crée un dossier Photos.");
        Assert.True(Directory.Exists(Path.Combine(_zone, "Photos")));
        Assert.Equal("required", fake.Requests[1]["tool_choice"]!.GetValue<string>());
        Assert.DoesNotContain(fake.Requests[1]["tools"]!.AsArray(), t => t!["function"]!["name"]!.GetValue<string>() == "chercher");
        Assert.Equal("auto", fake.Requests[2]["tool_choice"]!.GetValue<string>());
    }

    [Fact]
    public async Task An_unticked_power_is_neither_offered_nor_executed()
    {
        var fake = new FakeModel(Call("creer_dossier", new() { ["chemin"] = Path.Combine(_zone, "Photos") }), Text("Je ne peux pas."));
        var results = new List<string>();
        await Client(fake, new()).AskAsync("Crée un dossier Photos.", (_, _, result) => results.Add(result));
        Assert.False(Directory.Exists(Path.Combine(_zone, "Photos")));
        Assert.StartsWith("REFUS", Assert.Single(results));
        Assert.Equal(["lister_dossier", "lire_fichier", "chercher", "afficher_markdown"], fake.Requests[0]["tools"]!.AsArray().Select(t => t!["function"]!["name"]!.GetValue<string>()));
    }

    [Fact]
    public async Task Nothing_ticked_means_only_the_display_tool()
    {
        var fake = new FakeModel(Text("Je ne peux pas."));
        await Client(fake, new(Read: false)).AskAsync("Copie note.txt");
        Assert.Equal(["afficher_markdown"], Assert.Single(fake.Requests)["tools"]!.AsArray().Select(t => t!["function"]!["name"]!.GetValue<string>()));
    }

    [Fact]
    public async Task The_model_is_told_the_date()
    {
        var fake = new FakeModel(Text("Bonjour."));
        await Client(fake).AskAsync("Quelle année sommes-nous ?");
        Assert.Contains(DateTime.Now.Year.ToString(), fake.Requests[0]["messages"]!.AsArray()[^1]!["content"]!.GetValue<string>());
    }

    [Theory]
    [InlineData("Quelle journée ?")]
    [InlineData("On est le combien ?")]
    public async Task Everyday_ways_of_asking_the_date_are_recognised(string asked)
    {
        var fake = new FakeModel(Text("Voilà."));
        await Client(fake).AskAsync(asked);
        Assert.Contains("NOUS SOMMES LE", fake.Requests[0]["messages"]!.AsArray()[^1]!["content"]!.GetValue<string>());
    }

    [Fact]
    public async Task A_file_request_carries_no_date()
    {
        var fake = new FakeModel(Text("Il suffit d’un clic droit."));
        await Client(fake).AskAsync("Comment créer un dossier ?");
        Assert.DoesNotContain("NOUS SOMMES", fake.Requests[0]["messages"]!.ToJsonString());
    }

    [Theory]
    [InlineData("Tu as des nouvelles de 3 PO ?", true)]
    [InlineData("Et C-3PO ?", true)]
    [InlineData("Copie note.txt dans Archive.", false)]
    public async Task The_companion_is_explained_only_when_named(string asked, bool told)
    {
        var fake = new FakeModel(Text("Bien."));
        await Client(fake, new()).AskAsync(asked);
        Assert.Equal(told, fake.Requests[0]["messages"]!.AsArray()[^1]!["content"]!.GetValue<string>().Contains("compagnon"));
    }

    [Fact]
    public async Task A_question_is_not_forced_into_an_action()
    {
        var fake = new FakeModel(Text("Il suffit d’un clic droit."));
        await Client(fake).AskAsync("Comment créer un dossier ?");
        Assert.Single(fake.Requests);
    }

    [Fact]
    public async Task A_refused_deletion_removes_nothing()
    {
        File.WriteAllText(Path.Combine(_zone, "note.txt"), "n");
        var fake = new FakeModel(Call("supprimer", new() { ["chemin"] = "note.txt" }), Text("Rien n’est supprimé."));
        var results = new List<string>();
        await Client(fake).AskAsync("Supprime note.txt", (_, _, result) => results.Add(result));
        Assert.True(File.Exists(Path.Combine(_zone, "note.txt")));
        Assert.StartsWith("REFUS", Assert.Single(results));
    }

    [Theory]
    [InlineData("J’ai créé le dossier Photos.")]
    [InlineData("HUMEUR: joie\nDossier créé : Photos")]
    [InlineData("La note a été déplacée dans Archive.")]
    [InlineData("C’est fait !")]
    [InlineData("Le fichier brouillon.txt est maintenant dans la Corbeille.")]
    [InlineData("HUMEUR: joie\nLe fichier est bien à la Corbeille.")]
    public async Task A_claim_without_any_tool_is_corrected(string claim)
    {
        var reply = await Client(new FakeModel(Text(claim))).AskAsync("Occupe-toi de mes affaires.");
        Assert.Equal(ModelClient.NothingDone, reply);
    }

    [Theory]
    [InlineData("Bonjour, je vais très bien.")]
    [InlineData("La note n’a pas été déplacée.")]
    [InlineData("Rien n’est supprimé.")]
    [InlineData("Le dossier contient une copie de la note.")]
    public async Task A_reply_that_claims_nothing_is_kept(string said)
    {
        Assert.Equal(said, await Client(new FakeModel(Text(said))).AskAsync("Bonjour."));
    }

    [Fact]
    public async Task A_recycle_claim_for_a_thrown_away_file_forces_the_tool()
    {
        var path = Path.Combine(_zone, "brouillon.txt");
        File.WriteAllText(path, "n");
        var fake = new FakeModel(Text("Le fichier brouillon.txt est maintenant dans la Corbeille."), Call("supprimer", new() { ["chemin"] = path }), Text("Je demande confirmation."));
        var results = new List<string>();
        await Client(fake).AskAsync("Jette le fichier " + path + " à la Corbeille", (_, _, result) => results.Add(result));
        Assert.Equal("required", fake.Requests[1]["tool_choice"]?.GetValue<string>());
        Assert.Single(results);
    }

    [Fact]
    public async Task A_claim_after_a_failed_tool_is_corrected()
    {
        var fake = new FakeModel(Call("deplacer", new() { ["source"] = "absent.txt", ["destination"] = Path.Combine(_zone, "x.txt") }), Text("C’est fait."));
        Assert.Equal(ModelClient.NothingDone, await Client(fake).AskAsync("Déplace absent.txt."));
    }

    [Theory]
    [InlineData("HUMEUR: joie\nFichier note.txt déplacé dans Photo.\nSon contenu est : pain.", "HUMEUR: joie\nSon contenu est : pain.")]
    [InlineData("Le fichier dit que la facture a été envoyée.", "Le fichier dit que la facture a été envoyée.")]
    [InlineData("HUMEUR: joie\nC’est fait.", ModelClient.NothingDone)]
    public async Task After_a_reading_only_what_the_file_does_not_say_is_removed(string said, string shown)
    {
        File.WriteAllText(Path.Combine(_zone, "note.txt"), "pain. La facture a été envoyée.");
        var fake = new FakeModel(Call("lire_fichier", new() { ["chemin"] = Path.Combine(_zone, "note.txt") }), Text(said));
        Assert.Equal(shown, await Client(fake).AskAsync("Lis-moi note.txt."));
    }

    [Fact]
    public async Task A_claim_backed_by_a_tool_is_kept()
    {
        var fake = new FakeModel(Call("creer_dossier", new() { ["chemin"] = Path.Combine(_zone, "Photos") }), Text("J’ai créé le dossier."));
        Assert.Equal("J’ai créé le dossier.", await Client(fake).AskAsync("Crée un dossier Photos."));
    }

    [Fact]
    public async Task Writing_a_file_never_replaces_one()
    {
        File.WriteAllText(Path.Combine(_zone, "liste.txt"), "pain");
        var fake = new FakeModel(Call("ecrire_fichier", new() { ["chemin"] = Path.Combine(_zone, "liste.txt"), ["contenu"] = "lait" }), Text("Il existe déjà."));
        await Client(fake).AskAsync("Crée liste.txt avec lait");
        Assert.Equal("pain", File.ReadAllText(Path.Combine(_zone, "liste.txt")));
    }

    [Fact]
    public async Task The_selection_is_sent_only_when_the_question_points_at_it()
    {
        var fake = new FakeModel(Text("Fait."), Text("Fait."));
        var client = Client(fake);
        client.Selection = [Path.Combine(_zone, "a.txt")];
        await client.AskAsync("Range ces fichiers");
        await client.AskAsync("Raconte une blague");
        Assert.Contains("SÉLECTION DANS L’EXPLORATEUR", fake.Requests[0]["messages"]!.AsArray()[^1]!["content"]!.GetValue<string>());
        Assert.DoesNotContain("SÉLECTION DANS", fake.Requests[1]["messages"]!.AsArray()[^1]!["content"]!.GetValue<string>());
    }
}
