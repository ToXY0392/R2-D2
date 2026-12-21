using System.Text.RegularExpressions;

namespace R2.Core;

/// <summary>What R2 writes under its voice: words only. The beeps are heard, not spelled out, and there is no emoji.</summary>
public static partial class Subtitle
{
    public static string Clean(string reply)
    {
        var text = Noise().Replace(Stage().Replace(reply, ""), "");
        text = Emoji().Replace(text, "").Replace("*", "").Replace("`", "");
        return string.Join('\n', text.Split('\n').Select(line => line.Trim()).Where(line => line.Any(char.IsLetterOrDigit)));
    }

    /// <summary>The mood R2 speaks the reply in. The model invents words of its own: an unknown or missing one is joy.</summary>
    public static string Mood(string reply)
    {
        var found = MoodLine().Match(reply);
        return (found.Success ? NameResolver.Flat(found.Groups[1].Value) : "") switch
        {
            "cri" => "cri",
            "colere" => "colere",
            "peur" => "peur",
            "fier" or "fiere" => "fier",
            "moqueur" => "moqueur",
            "curieux" or "curieuse" => "curieux",
            "triste" => "triste",
            "chuchote" => "chuchote",
            _ => "joie"
        };
    }

    [GeneratedRegex(@"HUMEUR\s*:\s*(\w+)")]
    private static partial Regex MoodLine();

    // A stage direction about its own sounds: *bip joyeux*.
    [GeneratedRegex(@"\*[^*\n]*\b(bip|boup|siffle|sifflement)[^*\n]*\*", RegexOptions.IgnoreCase)]
    private static partial Regex Stage();

    // Droid onomatopoeia. A name such as "bip.txt" or a path is left alone.
    [GeneratedRegex(@"(?<![\w\\/.«""'-])(?:(?:bi+p|bo+u+p|bo{2,}p|bee+p|bzz+t?|wou+iz+|pfiou+|biboup|bidibip)(?![\w\\/]|\.\w)(?:[ \t]*[-!,.…~]+)*[ \t]*)+", RegexOptions.IgnoreCase)]
    private static partial Regex Noise();

    [GeneratedRegex(@"[ \t]*(?:\p{Cs}|[\u2600-\u27BF\u2B00-\u2BFF\uFE0F\u200D])+")]
    private static partial Regex Emoji();
}
