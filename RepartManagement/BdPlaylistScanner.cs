using ChapterTool.Core.Editing;
using ChapterTool.Core.Importing;
using ChapterTool.Core.Importing.Disc;
using ChapterTool.Core.Models;
using OneColumnEncoder.ChapterTool;
using System.IO;

namespace OneColumnEncoder.RepartManagement;

public static class BDPlaylistScanner
{
    public static bool IsBluRayFolder(string folderPath)
    {
        if (string.IsNullOrWhiteSpace(folderPath))
            return false;

        string fullPath = Path.GetFullPath(folderPath);
        if (!Directory.Exists(fullPath))
            return false;

        if (string.Equals(Path.GetFileName(fullPath), "PLAYLIST", StringComparison.OrdinalIgnoreCase)
            || Directory.Exists(Path.Combine(fullPath, "PLAYLIST")))
            return true;

        return Directory.EnumerateFiles(fullPath, "*.mpls", SearchOption.TopDirectoryOnly).Any();
    }

    public static async Task<BdPlaylistScanResult> ScanAsync(
        string folderPath,
        CancellationToken cancellationToken = default)
    {
        string playlistDirectory = ResolvePlaylistDirectory(folderPath);
        if (!Directory.Exists(playlistDirectory))
            return BdPlaylistScanResult.Failed([$"PLAYLIST folder does not exist: {playlistDirectory}"]);

        string[] playlistPaths = Directory.EnumerateFiles(playlistDirectory, "*.mpls", SearchOption.TopDirectoryOnly)
            .OrderBy(path => path, StringComparer.OrdinalIgnoreCase)
            .ToArray();
        if (playlistPaths.Length == 0)
            return BdPlaylistScanResult.Failed([$"No MPLS playlist files were found in: {playlistDirectory}"]);

        var importer = new MplsChapterImporter();
        List<BDPlaylistM> playlists = [];
        List<string> diagnostics = [];

        foreach (string playlistPath in playlistPaths)
        {
            cancellationToken.ThrowIfCancellationRequested();

            try
            {
                ChapterImportResult result = await importer.ImportAsync(new ChapterImportRequest(playlistPath), cancellationToken);
                if (result.Groups.Count == 0)
                {
                    diagnostics.Add($"{Path.GetFileName(playlistPath)}: no chapter groups were discovered.");
                    continue;
                }

                foreach (ChapterImportSource source in result.Groups)
                {
                    BDPlaylistM? playlist = BuildPlaylist(playlistPath, source, diagnostics);
                    if (playlist != null)
                        playlists.Add(playlist);
                }
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or NotSupportedException)
            {
                diagnostics.Add($"{Path.GetFileName(playlistPath)}: {exception.Message}");
            }
        }

        List<BdPlaylistClusterM> clusters = playlists
            .GroupBy(playlist => BuildClusterKey(playlist))
            .Select(group => new BdPlaylistClusterM(
                group.Key,
                group.First().Duration,
                [.. group.OrderBy(playlist => playlist.Id, StringComparer.OrdinalIgnoreCase)]))
            .OrderByDescending(cluster => cluster.Duration)
            .ThenByDescending(cluster => cluster.ClipCount)
            .ThenByDescending(cluster => cluster.ChapterCount)
            .ThenBy(cluster => cluster.Key, StringComparer.OrdinalIgnoreCase)
            .ToList();

        return clusters.Count > 0
            ? new BdPlaylistScanResult(true, clusters, diagnostics)
            : BdPlaylistScanResult.Failed(diagnostics.Count > 0 ? diagnostics : [$"No usable playlists were found in: {playlistDirectory}"]);
    }

    private static BDPlaylistM? BuildPlaylist(
        string playlistPath,
        ChapterImportSource source,
        ICollection<string> diagnostics)
    {
        if (source.Entries.Count == 0)
            return null;

        try
        {
            bool combinable = source.Entries.Count > 1 && source.Entries.Any(entry => entry.CanCombine);
            ChapterSet chapterSet = combinable
                ? ChapterSegmentService.Combine(source).ChapterSet
                : source.Entries[Math.Clamp(source.DefaultEntryIndex, 0, source.Entries.Count - 1)].ChapterSet;

            List<string> clips = source.Entries
                .Select(GetClipId)
                .Where(clip => !string.IsNullOrWhiteSpace(clip))
                .ToList();
            if (clips.Count == 0)
                clips.Add(Path.GetFileNameWithoutExtension(playlistPath));

            List<TimeSpan> chapters = chapterSet.Chapters
                .Select(chapter => chapter.StartTime)
                .ToList();

            // Resolve the media files this playlist actually points at (usually
            // STREAM/*.m2ts) the same way DiscChapterReader does for the final
            // import, so the selector can offer to open the underlying video.
            // A combinable multi-entry source contributes every entry's files;
            // otherwise only the default entry is used.
            List<ReferencedMediaFile> mediaFiles = [];
            if (combinable)
            {
                foreach (ChapterImportEntry entry in source.Entries)
                {
                    if (entry.ReferencedMediaFiles != null)
                        mediaFiles.AddRange(entry.ReferencedMediaFiles);
                }
            }
            else
            {
                ChapterImportEntry entry = source.Entries[Math.Clamp(source.DefaultEntryIndex, 0, source.Entries.Count - 1)];
                if (entry.ReferencedMediaFiles != null)
                    mediaFiles.AddRange(entry.ReferencedMediaFiles);
            }

            IReadOnlyList<string> referencedFilePaths = DiscChapterReader.ResolveReferencedPaths(mediaFiles, playlistPath);
            if (referencedFilePaths.Count == 0)
                referencedFilePaths = ProbeStreamFiles(playlistPath, clips);

            return new BDPlaylistM(
                Path.GetFileNameWithoutExtension(playlistPath),
                Path.GetFullPath(playlistPath),
                chapterSet.Duration,
                clips,
                chapters,
                referencedFilePaths);
        }
        catch (Exception exception)
        {
            diagnostics.Add($"{Path.GetFileName(playlistPath)}: {exception.Message}");
            return null;
        }
    }

    // Fallback when the parser exposes no resolvable referenced paths: look for
    // each clip id next to the PLAYLIST folder, i.e. in the sibling STREAM folder
    // (BDMV/STREAM/<clip>.m2ts), which is the standard Blu-ray layout.
    private static IReadOnlyList<string> ProbeStreamFiles(string playlistPath, IReadOnlyList<string> clips)
    {
        string? playlistDirectory = Path.GetDirectoryName(Path.GetFullPath(playlistPath));
        string? parentDirectory = playlistDirectory != null ? Path.GetDirectoryName(playlistDirectory) : null;
        if (string.IsNullOrWhiteSpace(parentDirectory))
            return [];

        string streamDirectory = Path.Combine(parentDirectory, "STREAM");
        if (!Directory.Exists(streamDirectory))
            return [];

        string[] extensions = [".m2ts", ".mts", ".m2t", ".ts"];
        List<string> paths = [];
        foreach (string clip in clips)
        {
            string clipName = Path.GetFileNameWithoutExtension(clip.Trim());
            if (string.IsNullOrWhiteSpace(clipName))
                continue;

            foreach (string extension in extensions)
            {
                string candidate = Path.GetFullPath(Path.Combine(streamDirectory, clipName + extension));
                if (File.Exists(candidate) && !paths.Contains(candidate, StringComparer.OrdinalIgnoreCase))
                {
                    paths.Add(candidate);
                    break;
                }
            }
        }

        return paths;
    }

    private static string GetClipId(ChapterImportEntry entry)
    {
        string? sourceName = entry.ChapterSet.SourceName;
        if (!string.IsNullOrWhiteSpace(sourceName))
            return sourceName.Trim();

        string? referenced = entry.ReferencedMediaFiles?.FirstOrDefault()?.DisplayName;
        if (!string.IsNullOrWhiteSpace(referenced))
            return Path.GetFileNameWithoutExtension(referenced);

        return entry.Id;
    }

    private static string BuildClusterKey(BDPlaylistM playlist)
    {
        long durationSeconds = (long)Math.Round(playlist.Duration.TotalSeconds);
        return string.Join("|", [
            durationSeconds.ToString(CultureInfo.InvariantCulture),
            playlist.ClipCount.ToString(CultureInfo.InvariantCulture),
            playlist.ChapterCount.ToString(CultureInfo.InvariantCulture),
            playlist.ClipSequenceText]);
    }

    private static string ResolvePlaylistDirectory(string folderPath)
    {
        string fullPath = Path.GetFullPath(folderPath);
        if (string.Equals(Path.GetFileName(fullPath), "PLAYLIST", StringComparison.OrdinalIgnoreCase))
            return fullPath;

        string playlistPath = Path.Combine(fullPath, "PLAYLIST");
        if (Directory.Exists(playlistPath))
            return playlistPath;

        return fullPath;
    }
}
