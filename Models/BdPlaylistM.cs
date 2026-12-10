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
    /// Every clip this playlist resolves to, numbered in clip order, so the play
    /// affordance can offer a choice when the playlist spans more than one clip.
    /// </summary>
    public IReadOnlyList<BdClipOptionM> ClipPlayOptions =>
        [.. ReferencedFiles.Select((filePath, index) => new BdClipOptionM(index + 1, filePath))];

    /// <summary>
    /// True when the playlist resolves to more than one clip, i.e. the play
    /// affordance has to ask which clip to open instead of opening one directly.
    /// </summary>
    public bool HasMultipleClips => ReferencedFiles.Count > 1;

    /// <summary>
    /// Directory containing the playlist (.mpls) file itself.
    /// </summary>
    public string ContainingDirectoryPath => Path.GetDirectoryName(FilePath) ?? string.Empty;

    public bool CanOpenContainingDirectory =>
        !string.IsNullOrWhiteSpace(ContainingDirectoryPath) && Directory.Exists(ContainingDirectoryPath);

    public bool CanOpenVideo => ClipPlayOptions.Any(option => option.CanOpenMedia);

    // Play affordance shared with the repart timeline: the playlist itself is not
    // playable, its first referenced media file is.
    string? IPlayableMediaM.PlayableMediaPath => FirstVideoPath;

    bool IPlayableMediaM.CanOpenMedia => CanOpenVideo;

    public bool CanCopyPath => !string.IsNullOrWhiteSpace(FilePath);

    private static string FormatTimeSpan(TimeSpan value) => value.ToString(@"hh\:mm\:ss\.fff");
}

/// <summary>
/// One clip a playlist can be played from, as offered by the play menu.
/// </summary>
/// <param name="Index">One-based position of the clip in the playlist's clip sequence.</param>
/// <param name="FilePath">Existing media file behind that clip (usually STREAM/*.m2ts).</param>
public sealed record BdClipOptionM(int Index, string FilePath)
{
    public string FileName => Path.GetFileName(FilePath);

    /// <summary>
    /// Menu label: clip position plus file name, e.g. "2. 00002.m2ts". The number
    /// keeps the playlist's clip order readable when several files share a name.
    /// </summary>
    public string HeaderText => $"{Index}. {FileName}";

    public bool CanOpenMedia => MediaPlaybackM.CanOpenMedia(FilePath);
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
