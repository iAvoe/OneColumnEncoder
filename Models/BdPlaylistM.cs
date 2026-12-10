using System.IO;

namespace OneColumnEncoder.Models;

/// <summary>
/// BDMV playlist scan result for one playlist.
/// </summary>
public sealed record BdPlaylistM(
    string Id,
    string FilePath,
    TimeSpan Duration,
    IReadOnlyList<string> Clips,
    IReadOnlyList<TimeSpan> Chapters,
    IReadOnlyList<string>? ReferencedFilePaths = null) : IPlayableMediaM
{
    public string FileName => Path.GetFileName(FilePath);
    public string TitleText => $"{Id}.mpls";
    public int ClipCount => Clips.Count;
    public int ChapterCount => Chapters.Count;
    public string DurationText => FormatTimeSpan(Duration);
    public string ClipSequenceText => string.Join(" > ", Clips);
    public string ChapterTimestampsText => string.Join(", ", Chapters.Select(FormatTimeSpan));

    /// <summary>
    /// Existing media files (usually STREAM/*.m2ts) referenced by this playlist, in clip order.
    /// </summary>
    public IReadOnlyList<string> ReferencedFiles => ReferencedFilePaths ?? [];

    /// <summary>
    /// First referenced media file, or null when the playlist resolves to none.
    /// </summary>
    public string? FirstVideoPath => ReferencedFiles.FirstOrDefault();

    /// <summary>
    /// Directory containing the playlist (.mpls) file itself.
    /// </summary>
    public string ContainingDirectoryPath => Path.GetDirectoryName(FilePath) ?? string.Empty;

    public bool CanOpenContainingDirectory =>
        !string.IsNullOrWhiteSpace(ContainingDirectoryPath) && Directory.Exists(ContainingDirectoryPath);

    public bool CanOpenVideo => MediaPlaybackM.CanOpenMedia(FirstVideoPath);

    // Play affordance shared with the repart timeline: the playlist itself is not
    // playable, its first referenced media file is.
    string? IPlayableMediaM.PlayableMediaPath => FirstVideoPath;

    bool IPlayableMediaM.CanOpenMedia => CanOpenVideo;

    public bool CanCopyPath => !string.IsNullOrWhiteSpace(FilePath);

    private static string FormatTimeSpan(TimeSpan value) => value.ToString(@"hh\:mm\:ss\.fff");
}

/// <summary>
/// Playlist cluster with shared clip sequence.
/// </summary>
public sealed record BdPlaylistClusterM(
    string Key,
    TimeSpan Duration,
    IReadOnlyList<BdPlaylistM> Playlists)
{
    public int PlaylistCount => Playlists.Count;
    public int ClipCount => Playlists.Count > 0 ? Playlists[0].ClipCount : 0;
    public int ChapterCount => Playlists.Count > 0 ? Playlists[0].ChapterCount : 0;
    public string DurationText => FormatTimeSpan(Duration);
    public string ClipSequenceText => Playlists.Count > 0 ? Playlists[0].ClipSequenceText : string.Empty;
    public string SamplePlaylistIdsText => BuildSamplePlaylistIds();
    public string PlaylistIdsText => string.Join(", ", Playlists.Select(playlist => playlist.Id));

    private string BuildSamplePlaylistIds()
    {
        if (Playlists.Count == 0)
            return string.Empty;

        string[] sample = Playlists.Take(3).Select(playlist => playlist.Id).ToArray();
        if (Playlists.Count <= sample.Length)
            return string.Join(", ", sample);

        return string.Join(", ", sample) + $" (+{Playlists.Count - sample.Length})";
    }

    private static string FormatTimeSpan(TimeSpan value) => value.ToString(@"hh\:mm\:ss\.fff");
}

/// <summary>
/// Result of a BDMV playlist scan.
/// </summary>
public sealed record BdPlaylistScanResult(
    bool Success,
    IReadOnlyList<BdPlaylistClusterM> Clusters,
    IReadOnlyList<string> Diagnostics)
{
    public static BdPlaylistScanResult Failed(IReadOnlyList<string> diagnostics) =>
        new(false, [], diagnostics);
}
