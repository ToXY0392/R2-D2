using R2.Core;
using Xunit;

namespace R2.Core.Tests;

public class HabitsTests
{
    private static Change Move(string to, bool undone = false, ChangeKind kind = ChangeKind.Move) =>
        new(Guid.NewGuid(), DateTimeOffset.Now, kind, @"C:\Téléchargements\" + Path.GetFileName(to), to, undone);

    [Fact]
    public void A_repeated_move_of_one_type_to_one_folder_becomes_a_proposal()
    {
        var found = Habits.Find([Move(@"C:\Docs\a.PDF"), Move(@"C:\Docs\b.pdf"), Move(@"C:\Docs\c.pdf"), Move(@"C:\Photos\d.png"), Move(@"C:\Photos\e.png")]);
        var habit = Assert.Single(found);
        Assert.Equal(new Habit(".pdf", @"C:\Docs", 3), habit);
    }

    [Fact]
    public void Undone_moves_copies_and_scattered_destinations_do_not_count()
    {
        Assert.Empty(Habits.Find([Move(@"C:\Docs\a.pdf"), Move(@"C:\Docs\b.pdf"), Move(@"C:\Docs\c.pdf", undone: true)]));
        Assert.Empty(Habits.Find([Move(@"C:\A\a.pdf"), Move(@"C:\B\b.pdf"), Move(@"C:\C\c.pdf")]));
        Assert.Empty(Habits.Find([Move(@"C:\Docs\a.pdf", kind: ChangeKind.Copy), Move(@"C:\Docs\b.pdf", kind: ChangeKind.Copy), Move(@"C:\Docs\c.pdf", kind: ChangeKind.Copy)]));
        Assert.Single(Habits.Find([Move(@"C:\Docs\a.pdf"), Move(@"C:\Docs\b.pdf")], minimum: 2));
    }
}
