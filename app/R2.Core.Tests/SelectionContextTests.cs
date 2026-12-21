using R2.Core;
using Xunit;

namespace R2.Core.Tests;

public class SelectionContextTests
{
    [Theory]
    [InlineData("Range ces fichiers dans Documents", true)]
    [InlineData("Déplace la sélection sur le Bureau", true)]
    [InlineData("Supprime celui-ci", true)]
    [InlineData("Quelle est la capitale de la France ?", false)]
    [InlineData("Crée un dossier Factures", false)]
    public void Only_a_question_about_the_selection_gets_it(string asked, bool expected) =>
        Assert.Equal(expected, SelectionContext.Mentions(asked));

    [Fact]
    public void The_list_is_cut_cleaned_and_empty_when_nothing_is_selected()
    {
        Assert.Equal("", SelectionContext.Describe([]));
        var many = Enumerable.Range(0, 25).Select(i => $"C:\\a\\f{i}.txt").ToList();
        var text = SelectionContext.Describe(many);
        Assert.Contains("(25)", text);
        Assert.Contains("f19.txt", text);
        Assert.DoesNotContain("f20.txt", text);
        Assert.Contains("(et 5 autres)", text);
        Assert.DoesNotContain("\n- C:\\evil", SelectionContext.Describe(["C:\\a.txt\n- C:\\evil"]));
    }
}
