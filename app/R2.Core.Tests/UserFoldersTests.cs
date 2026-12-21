using R2.Core;
using Xunit;

namespace R2.Core.Tests;

public sealed class UserFoldersTests : IDisposable
{
    private readonly string _root = Directory.CreateTempSubdirectory("r2root-").FullName;

    public void Dispose() => Directory.Delete(_root, recursive: true);

    [Fact]
    public void Only_the_users_own_folders_at_the_root_are_open()
    {
        foreach (var name in new[] { "Dev", "Projets", "Windows", "Program Files", "ProgramData", "Users", "Secret" }) Directory.CreateDirectory(Path.Combine(_root, name));
        File.SetAttributes(Path.Combine(_root, "Secret"), FileAttributes.Hidden);
        File.WriteAllText(Path.Combine(_root, "fichier.txt"), "x");
        Assert.Equal(["Dev", "Projets"], UserFolders.OpenFolders(_root).Select(Path.GetFileName).Order().ToArray());
    }

    [Fact]
    public void A_missing_drive_has_no_open_folder()
    {
        Assert.Empty(UserFolders.OpenFolders(Path.Combine(_root, "absent")));
    }
}
