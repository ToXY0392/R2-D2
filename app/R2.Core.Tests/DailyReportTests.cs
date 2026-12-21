using R2.Core;
using Xunit;

namespace R2.Core.Tests;

public class DailyReportTests
{
    private static readonly DateTimeOffset Noon = new(2026, 12, 20, 12, 0, 0, TimeZoneInfo.Local.GetUtcOffset(new DateTime(2026, 12, 20)));

    private static Change C(ChangeKind kind, string source, string? destination = null, bool undone = false, int days = 0) =>
        new(Guid.NewGuid(), Noon.AddDays(days), kind, source, destination, undone);

    [Fact]
    public void A_day_without_changes_says_so()
    {
        var report = DailyReport.Build([C(ChangeKind.Move, @"C:\a.txt", @"C:\b\a.txt", days: -1)], new DateOnly(2026, 12, 20));
        Assert.Contains("rien changé", report);
    }

    [Fact]
    public void Each_kind_has_its_section_and_only_that_day_counts()
    {
        var report = DailyReport.Build(
        [
            C(ChangeKind.Move, @"C:\Téléchargements\facture.pdf", @"C:\Docs\facture.pdf"),
            C(ChangeKind.Copy, @"C:\x\photo.png", @"D:\photo.png"),
            C(ChangeKind.CreateFolder, @"C:\Docs\2026"),
            C(ChangeKind.Recycle, @"C:\vieux.txt"),
            C(ChangeKind.Move, @"C:\hier.txt", @"C:\d\hier.txt", days: -1)
        ], new DateOnly(2026, 12, 20));
        Assert.Contains("## Rangé (1)", report);
        Assert.Contains("- facture.pdf → C:\\Docs\\facture.pdf", report);
        Assert.Contains("## Copié (1)", report);
        Assert.Contains("## Créé (1)", report);
        Assert.Contains("## Mis à la Corbeille (1)", report);
        Assert.Contains("1 élément(s) dans la Corbeille", report);
        Assert.DoesNotContain("hier.txt", report);
    }

    [Fact]
    public void An_undone_change_is_listed_as_cancelled_not_as_done()
    {
        var report = DailyReport.Build([C(ChangeKind.Recycle, @"C:\vieux.txt", undone: true)], new DateOnly(2026, 12, 20));
        Assert.Contains("## Annulé (1)", report);
        Assert.DoesNotContain("## Mis à la Corbeille", report);
        Assert.Contains("Rien n’attend.", report);
    }
}
