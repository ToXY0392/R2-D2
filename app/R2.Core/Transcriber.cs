using System.Text;
using System.Text.RegularExpressions;
using Whisper.net;

namespace R2.Core;

/// <summary>French speech to text on this PC, with Whisper. The sound never leaves the machine.</summary>
public sealed partial class Transcriber : IDisposable
{
    public static string DefaultModel { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "R2", "models", "ggml-large-v3-turbo-q5_0.bin");

    /// <summary>A small model, many times faster, only to show a sentence while it is spoken. Optional.</summary>
    public static string PreviewModel { get; } = Path.Combine(Path.GetDirectoryName(DefaultModel)!, "ggml-base-q5_1.bin");

    private readonly WhisperFactory _factory;

    public Transcriber(string model)
    {
        if (!File.Exists(model)) throw new FileNotFoundException("Modèle de transcription absent : " + model);
        // On the processor: the graphics card belongs to the language model.
        _factory = WhisperFactory.FromPath(model, new WhisperFactoryOptions { UseGpu = false });
    }

    /// <returns>The sentence heard, or an empty string for noise.</returns>
    public async Task<string> TranscribeAsync(float[] samples, CancellationToken cancel = default)
    {
        // Whisper listens to 30 s by default. A window fitted to the sentence is about four times faster on the
        // processor; too tight a window makes it repeat itself, hence the floor and the margin (50 units = 1 s).
        var window = Math.Clamp(samples.Length * 50 / VoiceSegmenter.Rate + 256, 512, 1500);
        await using var processor = _factory.CreateBuilder().WithLanguage("fr").WithAudioContextSize(window)
            .WithThreads(Math.Max(1, Environment.ProcessorCount - 2)).Build();
        var text = new StringBuilder();
        await foreach (var segment in processor.ProcessAsync(samples, cancel)) text.Append(segment.Text);
        return Meaningful(text.ToString());
    }

    /// <summary>Drops what Whisper writes on silence or background noise.</summary>
    public static string Meaningful(string heard)
    {
        var text = heard.Trim();
        var flat = NameResolver.Flat(text);
        var noise = text.StartsWith('[') || text.StartsWith('(') || text.StartsWith('*')
            || flat.Contains("sous-titr") || flat.Contains("merci d'avoir regarde") || !text.Any(char.IsLetter);
        // On a poor recording Whisper sometimes loops on one sentence: once is enough.
        return noise ? "" : Loop().Replace(text, "$1");
    }

    [GeneratedRegex(@"(\S.{6,}?)(?:[\s""«»]+\1){2,}")]
    private static partial Regex Loop();

    public void Dispose() => _factory.Dispose();
}
