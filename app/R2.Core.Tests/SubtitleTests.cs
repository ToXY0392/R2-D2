using R2.Core;
using Xunit;

namespace R2.Core.Tests;

public sealed class SubtitleTests
{
    [Theory]
    [InlineData("Bip bip ! C’est fait.", "C’est fait.")]
    [InlineData("Bip-boup, bip… Voilà le dossier.", "Voilà le dossier.")]
    [InlineData("Fichier copié. Biiip boup !", "Fichier copié. ")]
    [InlineData("*bip joyeux*\nTout est rangé 😊 ✨", "Tout est rangé")]
    [InlineData("J’ai lu bip.txt dans C:\\bip\\notes.", "J’ai lu bip.txt dans C:\\bip\\notes.")]
    [InlineData("Il fait 20 °C → parfait.", "Il fait 20 °C → parfait.")]
    public void Only_words_are_written(string reply, string shown) => Assert.Equal(shown.TrimEnd(), Subtitle.Clean(reply));
}
