using System.IO;

namespace OneColumnEncoder.Models;

/// <summary>
/// Disc source type used by the playlist/title selector.
/// </summary>
public enum DiscSourceKind
{
    BluRay,
    Dvd
}

/// <summary>
/// One selected disc item to read chapters from. For Blu-ray playlists only
/// <see cref="FilePath"/> is used; for DVD IFO titles <see cref="EntryId"/> and
/// <see cref="DiscTitleNumber"/> identify the specific title inside the IFO.
/// </summary>
public sealed record DiscTitleSelection(
    string FilePath,
    string? EntryId = null,
    int? DiscTitleNumber = null,
    string? DisplayName = null)
{
    public string SelectionKey => !string.IsNullOrWhiteSpace(EntryId)
        ? $"{FilePath}|{EntryId}"
        : DiscTitleNumber is int discTitleNumber
            ? $"{FilePath}|Title:{discTitleNumber}"
            : FilePath;
}

/// <summary>
/// BDMV playlist or DVD title entry shown in the disc selector.
/// </summary>
public sealed record BDPlaylistM(
    string Id,
    string FilePath,
    TimeSpan Duration,
    IReadOnlyList<string> Clips,
    IReadOnlyList<TimeSpan> Chapters,
    IReadOnlyList<string>? ReferencedFilePaths = null) : IPlayableMediaM
{
    public string? DisplayTitle { get; init; }
    public string? EntryId { get; init; }
    public int? DiscTitleNumber { get; init; }
    public DiscSourceKind SourceKind { get; init; } = DiscSourceKind.BluRay;

    public string FileName => Path.GetFileName(FilePath);
    public string TitleText => string.IsNullOrWhiteSpace(DisplayTitle) ? $"{Id}.mpls" : DisplayTitle;
    public string SelectionKey => !string.IsNullOrWhiteSpace(EntryId)
        ? $"{FilePath}|{EntryId}"
        : DiscTitleNumber is int discTitleNumber
            ? $"{FilePath}|Title:{discTitleNumber}"
            : FilePath;

    public DiscTitleSelection ToSelection() =>
        new(FilePath, EntryId, DiscTitleNumber, TitleText);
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
    IReadOnlyList<BDPlaylistM> Playlists)
{
    public int PlaylistCount => Playlists.Count;
    public int ClipCount => Playlists.Count > 0 ? Playlists[0].ClipCount : 0;
    public int ChapterCount => Playlists.Count > 0 ? Playlists[0].ChapterCount : 0;
    public DiscSourceKind SourceKind => Playlists.Count > 0 ? Playlists[0].SourceKind : DiscSourceKind.BluRay;
    public string DurationText => FormatTimeSpan(Duration);
    public string ClipSequenceText => Playlists.Count > 0 ? Playlists[0].ClipSequenceText : string.Empty;
    public string SamplePlaylistIdsText => BuildSamplePlaylistIds();
    public string PlaylistIdsText => string.Join(", ", Playlists.Select(playlist => playlist.Id));
    public string ItemCountText => SourceKind == DiscSourceKind.Dvd
        ? $"{PlaylistCount} title(s)"
        : $"{PlaylistCount} playlist(s)";
    public string SampleItemsText => SourceKind == DiscSourceKind.Dvd
        ? $"Titles: {SamplePlaylistIdsText}"
        : $"Playlists: {SamplePlaylistIdsText}";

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
    public DiscSourceKind SourceKind { get; init; } = DiscSourceKind.BluRay;

    public static BdPlaylistScanResult Failed(IReadOnlyList<string> diagnostics) =>
        new(false, [], diagnostics);
}
