using System.Text.Json;

namespace R2.Core;

/// <summary>The choices kept on this PC.</summary>
/// <param name="Microphone">Name of the chosen input, null for the first one.</param>
/// <param name="Threshold">Loudness from which R2 considers that someone speaks.</param>
/// <param name="Read">The model may list, search and read files.</param>
/// <param name="Write">The model may create, move, rename and copy.</param>
/// <param name="Recycle">The model may ask to send to the Recycle Bin.</param>
/// <param name="Music">The model may pause, skip and search in the Spotify app. Off by default.</param>
/// <param name="Confirmed">The user has saved the first-run screen.</param>
/// <param name="WatchDownloads">R2 proposes where to put new files in Downloads; nothing is moved. Off by default.</param>
public sealed record Settings(string? Microphone = null, double Threshold = .006, bool Read = true, bool Write = false, bool Recycle = false, bool Confirmed = false, bool WatchDownloads = false, bool Music = false)
{
    public const double MinThreshold = .002, MaxThreshold = .03;

    public static string DefaultFile { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "R2", "settings.json");

    /// <returns>Null when nothing was saved yet, or when the file cannot be read.</returns>
    public static Settings? Load(string file)
    {
        try
        {
            var read = JsonSerializer.Deserialize<Settings>(File.ReadAllText(file));
            return read is null ? null : read with { Threshold = Math.Clamp(read.Threshold, MinThreshold, MaxThreshold) };
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException)
        {
            return null;
        }
    }

    public void Save(string file)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        File.WriteAllText(file, JsonSerializer.Serialize(this));
    }

    /// <summary>A threshold fitted to a trial: well above the room, well below the voice.</summary>
    /// <param name="levels">Loudness of each block heard while the user spoke a sentence.</param>
    public static double Calibrate(IReadOnlyList<double> levels)
    {
        if (levels.Count == 0) return new Settings().Threshold;
        var sorted = levels.Order().ToList();
        var room = sorted[sorted.Count / 5];
        var voice = sorted[(int)(sorted.Count * .95)];
        return Math.Clamp(Math.Max(room * 3, voice * .2), MinThreshold, MaxThreshold);
    }
}
