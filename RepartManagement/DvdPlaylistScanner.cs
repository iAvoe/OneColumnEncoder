using ChapterTool.Core.Importing;
using ChapterTool.Core.Importing.Disc;
using ChapterTool.Core.Models;
using OneColumnEncoder.ChapterTool;
using System.IO;
using System.Text.RegularExpressions;

namespace OneColumnEncoder.RepartManagement;

/// <summary>
/// Scans a DVD VIDEO_TS folder (or its disc root) and exposes each IFO title
/// in the same cluster/playlist model used by the Blu-ray playlist selector.
/// </summary>
public static class DvdPlaylistScanner
{
    public static string? TryResolveVideoTsDirectory(string folderPath)
    {
        if (string.IsNullOrWhiteSpace(folderPath))
            return null;

        string fullPath = Path.GetFullPath(folderPath);
        if (!Directory.Exists(fullPath))
            return null;

        if (ContainsIfoFiles(fullPath))
            return fullPath;

        string videoTsPath = Path.Combine(fullPath, "VIDEO_TS");
        if (Directory.Exists(videoTsPath) && ContainsIfoFiles(videoTsPath))
            return videoTsPath;

        return null;
    }

    public static async Task<BdPlaylistScanResult> ScanAsync(
        string folderPath,
        CancellationToken cancellationToken = default)
    {
        string? videoTsDirectory = TryResolveVideoTsDirectory(folderPath);
        if (videoTsDirectory == null)
            return Failed([$"VIDEO_TS folder does not exist or contains no IFO files: {folderPath}"]);

        string videoTsIfo = Path.Combine(videoTsDirectory, "VIDEO_TS.IFO");
        List<string> diagnostics = [];
        List<BdPlaylistM> titles = [];

        if (File.Exists(videoTsIfo))
        {
            await ScanIfoFileAsync(videoTsIfo, titles, diagnostics, cancellationToken);
        }

        // Prefer VIDEO_TS.IFO because it carries disc-wide title numbers, but fall
        // back to individual title-set IFOs when it is missing or unusable.
        if (titles.Count == 0)
        {
            string[] titleSetIfos = Directory
                .EnumerateFiles(videoTsDirectory, "VTS_*_0.IFO", SearchOption.TopDirectoryOnly)
                .OrderBy(path => path, StringComparer.OrdinalIgnoreCase)
                .ToArray();
            if (titleSetIfos.Length == 0 && !File.Exists(videoTsIfo))
            {
                return Failed([$"No VIDEO_TS.IFO or VTS_xx_0.IFO files were found in: {videoTsDirectory}"]);
            }

            foreach (string titleSetIfo in titleSetIfos)
            {
                cancellationToken.ThrowIfCancellationRequested();
                await ScanIfoFileAsync(titleSetIfo, titles, diagnostics, cancellationToken);
            }
        }

        List<BdPlaylistClusterM> clusters = titles
            .GroupBy(BuildClusterKey)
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
            ? new BdPlaylistScanResult(true, clusters, diagnostics) { SourceKind = DiscSourceKind.Dvd }
            : Failed(diagnostics.Count > 0
                ? diagnostics
                : [$"No usable DVD titles were found in: {videoTsDirectory}"]);
    }

    private static async Task ScanIfoFileAsync(
        string ifoPath,
        List<BdPlaylistM> titles,
        List<string> diagnostics,
        CancellationToken cancellationToken)
    {
        try
        {
            var importer = new IfoChapterImporter();
            ChapterImportResult result = await importer.ImportAsync(new ChapterImportRequest(ifoPath), cancellationToken);
            if (result.Groups.Count == 0)
            {
                diagnostics.Add($"{Path.GetFileName(ifoPath)}: no DVD titles were discovered.");
                return;
            }

            foreach (ChapterImportSource source in result.Groups)
            {
                // Each IFO entry is an individual disc title, not a segment of
                // one playlist, so entries must stay separately selectable.
                foreach (ChapterImportEntry entry in source.Entries)
                {
                    BdPlaylistM? title = BuildTitle(ifoPath, entry, diagnostics);
                    if (title != null)
                        titles.Add(title);
                }
            }
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or NotSupportedException)
        {
            diagnostics.Add($"{Path.GetFileName(ifoPath)}: {exception.Message}");
        }
    }

    private static BdPlaylistM? BuildTitle(
        string ifoPath,
        ChapterImportEntry entry,
        ICollection<string> diagnostics)
    {
        ChapterSet? chapterSet = entry.ChapterSet;
        if (chapterSet == null)
            return null;

        try
        {
            IReadOnlyList<ReferencedMediaFile> mediaFiles = entry.ReferencedMediaFiles ?? [];
            IReadOnlyList<string> referencedFilePaths = DiscChapterReader.ResolveReferencedPaths(mediaFiles, ifoPath);
            if (referencedFilePaths.Count == 0)
                referencedFilePaths = ProbeVobFiles(ifoPath, entry, chapterSet);

            List<string> clips = [.. referencedFilePaths
                .Select(Path.GetFileName)
                .Where(name => !string.IsNullOrWhiteSpace(name))
                .Select(name => name!)];
            if (clips.Count == 0)
            {
                string? sourceName = chapterSet.SourceName;
                clips.Add(!string.IsNullOrWhiteSpace(sourceName) ? sourceName.Trim() : entry.Id);
            }

            List<TimeSpan> chapters = [.. chapterSet.Chapters.Select(chapter => chapter.StartTime)];
            string titleId = entry.DiscTitleNumber is int discTitleNumber
                ? $"Title {discTitleNumber}"
                : !string.IsNullOrWhiteSpace(chapterSet.SourceName)
                    ? chapterSet.SourceName.Trim()
                    : !string.IsNullOrWhiteSpace(entry.Id)
                        ? entry.Id
                        : Path.GetFileNameWithoutExtension(ifoPath);
            string displayTitle = !string.IsNullOrWhiteSpace(entry.DisplayName)
                ? entry.DisplayName.Trim()
                : $"{chapterSet.Title ?? titleId} ({FormatTimeSpan(chapterSet.Duration)})";

            return new BdPlaylistM(
                titleId,
                Path.GetFullPath(ifoPath),
                chapterSet.Duration,
                clips,
                chapters,
                referencedFilePaths)
            {
                DisplayTitle = displayTitle,
                EntryId = entry.Id,
                DiscTitleNumber = entry.DiscTitleNumber,
                SourceKind = DiscSourceKind.Dvd
            };
        }
        catch (Exception exception)
        {
            diagnostics.Add($"{Path.GetFileName(ifoPath)} {entry.Id}: {exception.Message}");
            return null;
        }
    }

    // Fallback when the IFO parser exposes no resolvable paths: look for the
    // referenced VOB names in the VIDEO_TS folder itself, then by title set.
    private static IReadOnlyList<string> ProbeVobFiles(
        string ifoPath,
        ChapterImportEntry entry,
        ChapterSet chapterSet)
    {
        string? directory = Path.GetDirectoryName(Path.GetFullPath(ifoPath));
        if (string.IsNullOrWhiteSpace(directory) || !Directory.Exists(directory))
            return [];

        List<string> paths = [];
        foreach (ReferencedMediaFile media in entry.ReferencedMediaFiles ?? [])
        {
            string? name = !string.IsNullOrWhiteSpace(media.RelativePath)
                ? Path.GetFileName(media.RelativePath)
                : Path.GetFileName(media.DisplayName);
            if (string.IsNullOrWhiteSpace(name))
                continue;

            string candidate = Path.GetFullPath(Path.Combine(directory, name));
            if (File.Exists(candidate) && !paths.Contains(candidate, StringComparer.OrdinalIgnoreCase))
                paths.Add(candidate);
        }

        if (paths.Count > 0)
            return paths;

        Match match = Regex.Match(
            chapterSet.SourceName ?? string.Empty,
            @"^VTS_(\d{2})_\d+$",
            RegexOptions.IgnoreCase);
        if (!match.Success)
            return paths;

        string prefix = $"VTS_{match.Groups[1].Value}_";
        foreach (string vob in Directory
                     .EnumerateFiles(directory, prefix + "*.VOB", SearchOption.TopDirectoryOnly)
                     .OrderBy(GetVobIndex)
                     .ThenBy(path => path, StringComparer.OrdinalIgnoreCase))
        {
            if (Path.GetFileNameWithoutExtension(vob).EndsWith("_0", StringComparison.OrdinalIgnoreCase))
                continue;

            string fullPath = Path.GetFullPath(vob);
            if (!paths.Contains(fullPath, StringComparer.OrdinalIgnoreCase))
                paths.Add(fullPath);
        }

        return paths;
    }

    private static int GetVobIndex(string vobPath)
    {
        string stem = Path.GetFileNameWithoutExtension(vobPath);
        int separator = stem.LastIndexOf('_');
        return separator >= 0 && int.TryParse(stem[(separator + 1)..], out int index)
            ? index
            : int.MaxValue;
    }

    private static bool ContainsIfoFiles(string directoryPath) =>
        File.Exists(Path.Combine(directoryPath, "VIDEO_TS.IFO")) ||
        Directory.EnumerateFiles(directoryPath, "VTS_*_0.IFO", SearchOption.TopDirectoryOnly).Any();

    private static string BuildClusterKey(BdPlaylistM playlist)
    {
        long durationSeconds = (long)Math.Round(playlist.Duration.TotalSeconds);
        return string.Join("|", [
            durationSeconds.ToString(CultureInfo.InvariantCulture),
            playlist.ClipCount.ToString(CultureInfo.InvariantCulture),
            playlist.ChapterCount.ToString(CultureInfo.InvariantCulture),
            playlist.ClipSequenceText]);
    }

    private static string FormatTimeSpan(TimeSpan value) => value.ToString(@"hh\:mm\:ss\.fff");

    private static BdPlaylistScanResult Failed(IReadOnlyList<string> diagnostics) =>
        new(false, [], diagnostics) { SourceKind = DiscSourceKind.Dvd };
}
