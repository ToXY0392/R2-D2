using R2.Core;
using Xunit;

namespace R2.Core.Tests;

public sealed class VoiceSegmenterTests
{
    private static short[] Sound(double seconds, short level) =>
        Enumerable.Range(0, (int)(seconds * VoiceSegmenter.Rate)).Select(i => (short)(i % 2 == 0 ? level : -level)).ToArray();

    [Fact]
    public void An_utterance_ends_on_silence()
    {
        var segmenter = new VoiceSegmenter();
        Assert.Empty(segmenter.Feed(Sound(1, 0)));
        Assert.Empty(segmenter.Feed(Sound(1, 6000)));
        var heard = Assert.Single(segmenter.Feed(Sound(2, 0)));
        Assert.InRange(heard.Length / (double)VoiceSegmenter.Rate, 2.5, 3);
    }

    [Fact]
    public void Only_the_spoken_part_of_a_take_is_kept()
    {
        float[] take = [.. new float[VoiceSegmenter.Rate * 3], .. Sound(1, 6000).Select(s => s / 32768f), .. new float[VoiceSegmenter.Rate * 3]];
        Assert.InRange(VoiceSegmenter.Spoken(take, .006).Length / (double)VoiceSegmenter.Rate, 1.5, 1.7);
        Assert.Empty(VoiceSegmenter.Spoken(new float[VoiceSegmenter.Rate], .006));
    }

    [Fact]
    public void A_looping_transcript_is_said_once() => Assert.Equal("Bonjour R2, comment tu vas ?",
        Transcriber.Meaningful(string.Join(' ', Enumerable.Repeat("Bonjour R2, comment tu vas ?", 12))));

    [Fact]
    public void A_click_is_not_an_utterance()
    {
        var segmenter = new VoiceSegmenter();
        segmenter.Feed(Sound(.1, 6000));
        Assert.Empty(segmenter.Feed(Sound(2, 0)));
    }

    [Theory]
    [InlineData(" [Musique] ", "")]
    [InlineData("Sous-titrage Société Radio-Canada", "")]
    [InlineData("...", "")]
    [InlineData(" Range la note. ", "Range la note.")]
    public void Noise_transcripts_are_dropped(string heard, string expected) => Assert.Equal(expected, Transcriber.Meaningful(heard));
}
