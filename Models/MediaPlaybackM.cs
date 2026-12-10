using System.IO;

namespace OneColumnEncoder.Models;

/// <summary>
/// Media a view can offer "play in the system default player" for: a playlist
/// that resolves to a media file, or a source entry that is itself media.
/// </summary>
public interface IPlayableMediaM
{
    /// <summary>File the play affordance opens, or null when nothing resolves.</summary>
    string? PlayableMediaPath { get; }

    bool CanOpenMedia { get; }
}

/// <summary>
/// Shared launch helper behind every play button, so the playlist selector and
/// the repart timeline open media the same way and stay silent on failures the
/// same way.
/// </summary>
public static class MediaPlaybackM
{
    /// <summary>
    /// True when the path points at an existing file. Missing files disable the
    /// button instead of failing at click time.
    /// </summary>
    public static bool CanOpenMedia(string? filePath) =>
        !string.IsNullOrWhiteSpace(filePath) && File.Exists(filePath);

    /// <summary>
    /// Opens the file with its default player. Launch failures (no associated
    /// player, no shell) are swallowed: callers have no error surface for them.
    /// </summary>
    public static void OpenMedia(string? filePath)
    {
        if (!CanOpenMedia(filePath)) return;

        try
        {
            Process.Start(new ProcessStartInfo(filePath!) { UseShellExecute = true });
        }
        catch (Exception exception) when (exception is Win32Exception or InvalidOperationException)
        {
            // No default player may be associated; ignore launch failures.
        }
    }
}
