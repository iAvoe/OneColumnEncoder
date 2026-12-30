using OneColumnEncoder.RepartManagement;
using System.IO;

namespace OneColumnEncoder.ChapterTool;

public sealed record PlaylistImportResult(
    DiscChapterReadResult Chapter,
    string PlaylistFolderPath,
    string[] srcPaths);

public sealed record PlaylistImportStrings(
    string FolderDialogTitle,
    string ErrorWindowTitle,
    Func<string, IReadOnlyList<string>, string> ScanFailureFormatter,
    Func<string, string> ChapterImportFailedFormatter,
    string ChapterSourcesMissing,
    Func<string, string> DuplicateMediaFormatter);

public static class PlaylistImportService
{
    // Shared disc import pipeline used by Repart, Queue and Concat modes:
    // folder picker -> Blu-ray playlist or DVD title scan -> selection modal
    // -> chapter read -> resolve referenced media file paths.
    // Returns null if the user cancels any step.
    public static async Task<PlaylistImportResult?> ImportAsync(
        ModalNavS modalNavS,
        PlaylistImportStrings strings,
        CancellationToken cancellationToken = default)
    {
        OpenFolderDialog dialog = new()
        {
            Title = strings.FolderDialogTitle,
            Multiselect = false
        };
        if (dialog.ShowDialog(Application.Current.MainWindow) != true) return null;

        string folderPath = dialog.FolderName;
        BdPlaylistScanResult playlistScan = await ScanDiscFolderAsync(folderPath, cancellationToken);
        if (playlistScan.Clusters.Count == 0)
        {
            new OpenErrModalCmd(
                modalNavS,
                strings.ErrorWindowTitle,
                strings.ScanFailureFormatter(folderPath, playlistScan.Diagnostics)).Execute(null);
            return null;
        }

        while (true)
        {
            IReadOnlyList<DiscTitleSelection>? selectedItems = SelectSelections(modalNavS, playlistScan);
            if (selectedItems == null || selectedItems.Count == 0) return null;

            if (playlistScan.SourceKind == DiscSourceKind.Dvd
                && TryFindDuplicateMedia(playlistScan, selectedItems, out List<string> duplicateMedia))
            {
                new OpenWarnModalCmd(
                    modalNavS,
                    strings.ErrorWindowTitle,
                    strings.DuplicateMediaFormatter(string.Join(", ", duplicateMedia))).Execute(null);
                return null;
            }

            DiscChapterReadResult chapterResult = await DiscChapterReader.TryReadCombinedAsync(selectedItems, cancellationToken);
            if ((!chapterResult.Success && !chapterResult.IsPartial) || chapterResult.Chapters.Count == 0)
            {
                string selectedNames = string.Join(", ", selectedItems.Select(item =>
                    string.IsNullOrWhiteSpace(item.DisplayName) ? Path.GetFileName(item.FilePath) : item.DisplayName));
                new OpenErrModalCmd(
                    modalNavS,
                    strings.ErrorWindowTitle,
                    strings.ChapterImportFailedFormatter(selectedNames)).Execute(null);
                continue;
            }

            string[] srcPaths = chapterResult.ReferencedFilePaths.ToArray();
            if (srcPaths.Length == 0)
            {
                new OpenErrModalCmd(
                    modalNavS,
                    strings.ErrorWindowTitle,
                    strings.ChapterSourcesMissing).Execute(null);
                continue;
            }

            return new PlaylistImportResult(chapterResult, folderPath, srcPaths);
        }
    }

    private static Task<BdPlaylistScanResult> ScanDiscFolderAsync(
        string folderPath,
        CancellationToken cancellationToken)
    {
        if (BdPlaylistScanner.IsBluRayFolder(folderPath))
            return BdPlaylistScanner.ScanAsync(folderPath, cancellationToken);

        if (DvdPlaylistScanner.TryResolveVideoTsDirectory(folderPath) != null)
            return DvdPlaylistScanner.ScanAsync(folderPath, cancellationToken);

        // Neither layout detected: keep the original Blu-ray scanner diagnostics.
        return BdPlaylistScanner.ScanAsync(folderPath, cancellationToken);
    }

    private static bool TryFindDuplicateMedia(
        BdPlaylistScanResult scan,
        IReadOnlyList<DiscTitleSelection> selectedItems,
        out List<string> duplicateMedia)
    {
        duplicateMedia = [];
        Dictionary<string, BdPlaylistM> scannedBySelectionKey = new(StringComparer.OrdinalIgnoreCase);
        foreach (BdPlaylistM item in scan.Clusters.SelectMany(cluster => cluster.Playlists))
            scannedBySelectionKey.TryAdd(item.SelectionKey, item);
        Dictionary<string, string> firstSelectionByMedia = new(StringComparer.OrdinalIgnoreCase);
        HashSet<string> duplicates = new(StringComparer.OrdinalIgnoreCase);

        foreach (DiscTitleSelection selection in selectedItems)
        {
            if (!scannedBySelectionKey.TryGetValue(selection.SelectionKey, out BdPlaylistM? item))
                continue;

            foreach (string mediaPath in item.ReferencedFiles.Distinct(StringComparer.OrdinalIgnoreCase))
            {
                if (firstSelectionByMedia.ContainsKey(mediaPath))
                    duplicates.Add(mediaPath);
                else
                    firstSelectionByMedia[mediaPath] = item.TitleText;
            }
        }

        duplicateMedia = [.. duplicates
            .OrderBy(path => path, StringComparer.OrdinalIgnoreCase)
            .Select(path => Path.GetFileName(path))];
        return duplicateMedia.Count > 0;
    }

    public static IReadOnlyList<string>? SelectPlaylistPaths(ModalNavS modalNavS, BdPlaylistScanResult scan) =>
        SelectSelections(modalNavS, scan)?.Select(selection => selection.FilePath).ToList();

    public static IReadOnlyList<DiscTitleSelection>? SelectSelections(ModalNavS modalNavS, BdPlaylistScanResult scan)
    {
        BdPlaylistSelectModal window = new();
        BdPlaylistSelectVM? vm = null;
        vm = new BdPlaylistSelectVM(
            scan,
            cancelAction: () =>
            {
                window.DialogResult = false;
                window.Close();
            },
            confirmAction: () =>
            {
                if (vm?.FinalSelections is { Count: > 0 })
                {
                    window.DialogResult = true;
                    window.Close();
                }
            });

        OpenCloseBase.ShowModal(modalNavS, window, vm, showDialog: true);
        return window.DialogResult == true ? vm?.FinalSelections : null;
    }
}
