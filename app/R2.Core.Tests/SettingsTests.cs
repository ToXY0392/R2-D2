using R2.Core;
using Xunit;

namespace R2.Core.Tests;

public sealed class SettingsTests : IDisposable
{
    private readonly string _zone = Directory.CreateTempSubdirectory("r2settings-").FullName;

    public void Dispose() => Directory.Delete(_zone, recursive: true);

    [Fact]
    public void Choices_are_kept()
    {
        var file = Path.Combine(_zone, "s", "settings.json");
        Assert.Null(Settings.Load(file));
        new Settings("Casque", .01).Save(file);
        Assert.Equal(new Settings("Casque", .01), Settings.Load(file));
        File.WriteAllText(file, """{"Microphone":"Casque","Threshold":0.01}""");
        var old = Settings.Load(file)!;
        Assert.True(old is { Read: true, Write: false, Recycle: false, Confirmed: false });
        File.WriteAllText(file, "abîmé");
        Assert.Null(Settings.Load(file));
    }

    [Theory]
    [InlineData(.0005, .02, .004)] // a quiet microphone
    [InlineData(.001, .5, .03)] // a loud one
    [InlineData(.0001, .001, .002)] // almost silent
    public void The_threshold_follows_the_voice(double room, double voice, double expected) =>
        Assert.Equal(expected, Settings.Calibrate([.. Enumerable.Repeat(room, 50), .. Enumerable.Repeat(voice, 50)]), 4);
}
