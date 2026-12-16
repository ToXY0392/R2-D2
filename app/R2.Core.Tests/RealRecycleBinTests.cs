using R2.Core;
using Xunit;

namespace R2.Core.Tests;

public class RealRecycleBinTests
{
    // Touches the real Windows Recycle Bin: runs only when R2_REAL_BIN=1.
    [Fact]
    public void Sends_a_temporary_file_to_the_real_recycle_bin()
    {
        if (Environment.GetEnvironmentVariable("R2_REAL_BIN") != "1") return;
        var file = Path.Combine(Path.GetTempPath(), "r2-corbeille-" + Guid.NewGuid().ToString("N") + ".txt");
        File.WriteAllText(file, "test R2");
        new WindowsRecycleBin().Send(file);
        Assert.False(File.Exists(file));
    }
}
