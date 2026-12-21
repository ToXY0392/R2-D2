namespace R2.Core;

/// <summary>What the microphone trial says after each sentence it heard.</summary>
public static class TrialMessage
{
    public const string Heard = "J’ai entendu un son, sans comprendre. Réessaie.";

    /// <param name="text">What was transcribed; empty when nothing was understood.</param>
    /// <param name="previous">The last "understood" message shown, or null.</param>
    /// <returns>An empty result never replaces a sentence that was already understood.</returns>
    public static string Next(string text, string? previous) =>
        text.Length > 0 ? "J’ai compris : « " + text + " »\nSi c’est juste, clique sur Enregistrer." : previous ?? Heard;

}
