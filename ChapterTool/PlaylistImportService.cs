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
    string ChapterSourcesMissing);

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
