using R2.Core;
using Xunit;

namespace R2.Core.Tests;

public class TrialMessageTests
{
    [Fact]
    public void A_sentence_is_shown_as_understood()
    {
        var shown = TrialMessage.Next("Liste mon Bureau", null);
        Assert.Contains("J’ai compris : « Liste mon Bureau »", shown);
    }

    [Fact]
    public void A_later_empty_sound_does_not_hide_what_was_understood()
    {
        var understood = TrialMessage.Next("Liste mon Bureau", null);
        Assert.Equal(understood, TrialMessage.Next("", understood));
    }

    [Fact]
    public void An_empty_sound_alone_says_it_was_not_understood()
    {
        Assert.Equal(TrialMessage.Heard, TrialMessage.Next("", null));
    }
}
