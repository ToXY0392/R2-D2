using System.ComponentModel;
using System.Diagnostics;
using Windows.Media.Control;

namespace R2.Core;

public enum MusicCommand { Play, Pause, Next, Previous }

/// <summary>The music player of the PC, as R2 is allowed to drive it.</summary>
public interface IMusic
{
    /// <summary>"Title — Artist", or null when no player is open.</summary>
    string? NowPlaying();

    /// <returns>False when no player is open, or it refused.</returns>
    bool Send(MusicCommand command);

    /// <summary>Opens the player on a search; the user picks what to play.</summary>
    bool Search(string text);
}

/// <summary>
/// The Spotify app, through the media controls of Windows (those of a keyboard's media keys):
/// no Spotify account, key or web API. Other players are never touched.
/// </summary>
public sealed class SpotifyMusic : IMusic
{
    public string? NowPlaying() => Wait(async () =>
    {
        if (await SessionAsync() is not { } session) return null;
        var track = await session.TryGetMediaPropertiesAsync();
        return track.Artist.Length > 0 ? track.Title + " — " + track.Artist : track.Title;
    });

    public bool Send(MusicCommand command) => Wait(async () =>
    {
        if (await SessionAsync() is not { } session) return false;
        return await (command switch
        {
            MusicCommand.Play => session.TryPlayAsync(),
            MusicCommand.Pause => session.TryPauseAsync(),
            MusicCommand.Next => session.TrySkipNextAsync(),
            _ => session.TrySkipPreviousAsync()
        });
    });

    public bool Search(string text)
    {
        try
        {
            Process.Start(new ProcessStartInfo("spotify:search:" + Uri.EscapeDataString(text)) { UseShellExecute = true })?.Dispose();
            return true;
        }
        catch (Win32Exception) { return false; } // Spotify is not installed
    }

    private static async Task<GlobalSystemMediaTransportControlsSession?> SessionAsync()
    {
        var manager = await GlobalSystemMediaTransportControlsSessionManager.RequestAsync();
        return manager.GetSessions().FirstOrDefault(s => s.SourceAppUserModelId.Contains("Spotify", StringComparison.OrdinalIgnoreCase));
    }

    // Tools run synchronously; the thread pool avoids waiting on the window's own thread.
    private static T Wait<T>(Func<Task<T>> work) => Task.Run(work).GetAwaiter().GetResult();
}
