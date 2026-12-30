using OneColumnEncoder.ChapterTool;
using System.IO;

namespace OneColumnEncoder.Commands.Browse;

public class BrowseSrcQueueCmd(
    ToolItemCardVM item,
    ModalNavS modalNavS,
    AppDataM appDataM,
    string browseKey,
    Action<ToolItemCardVM, string, string[]>? afterImport = null,
    Func<string>? getFfprobePath = null) : BrowseCmdBase(item)
{
    private readonly ModalNavS _modalNavS = modalNavS;
    private readonly AppDataM _appDataM = appDataM;
    private readonly string _browseKey = browseKey;
    private readonly Action<ToolItemCardVM, string, string[]>? _afterImport = afterImport;
    private readonly Func<string>? _getFfprobePath = getFfprobePath;

    public override async void Execute(object? parameter)
    {
        // Ask how the user wants to import: confirm = resolve a BluRay playlist
        // (MPLS), cancel = pick multiple video source files directly.
        bool importAsPlaylist = QueueChapterImportPrompt.Confirm(_modalNavS);

        string pathText;
        string[] filePaths;
        if (importAsPlaylist)
        {
            PlaylistImportResult? import = await PlaylistImportService.ImportAsync(
                _modalNavS,
                new PlaylistImportStrings(
                    UILangProvider.Current["SourceQueue.SelectPlaylistFolder"],
                    UILangProvider.Current["SourceQueue.ImportTitle"],
                    BuildPlaylistScanFailureMessage,
                    fileName => string.Format(UILangProvider.Current["SourceQueue.ChapterImportFailed"], fileName),
                    UILangProvider.Current["SourceQueue.ChapterSourcesMissing"],
                    fileName => string.Format(UILangProvider.Current["SourceQueue.DuplicateMediaWarning"], fileName)));
            if (import == null) return;

            pathText = import.PlaylistFolderPath;
            filePaths = import.srcPaths;
        }
        else
        {
            OpenFileDialog dialog = new()
            {
                Title = UILangProvider.Current["SourceQueue.SelectFilesTitle"],
                Filter = new SrcFilePickerLangProvider(UILangProvider.Current.LanguageCode).VideoFilter,
                InitialDirectory = BrowseHistory.ResolveInitialDirectory(_appDataM, _browseKey, _item.P2TextData),
                Multiselect = true,
                CheckFileExists = true,
                CheckPathExists = true
            };

            if (ShowDialog(dialog) != true) return;

            filePaths = dialog.FileNames;
            if (filePaths.Length == 0)
            {
                new OpenWarnModalCmd(
                    _modalNavS,
                    UICaptionProvider.SourceInspect.WarnTitle,
                    new SrcQueueLangProvider(UILangProvider.Current.LanguageCode)["SourceQueue.EmptyFolderWarnMessage"])
                    .Execute(null);
                return;
            }

            pathText = GetSelectedFolderPath(filePaths);
            if (string.IsNullOrWhiteSpace(pathText))
            {
                new OpenErrModalCmd(
                    _modalNavS,
                    UICaptionProvider.SourceInspect.ErrorTitle,
                    new SrcQueueLangProvider(UILangProvider.Current.LanguageCode)["SourceQueue.MixedFolderErrorMessage"])
                    .Execute(null);
                ActivateMainWindow();
                return;
            }
        }

        // ffprobe readability gate before the card state changes: unreadable files
        // are excluded with one summary, all unreadable refuses the whole import.
        SrcProbeVerdict verdict = await SrcProbeGate.RunAsync(
            _getFfprobePath?.Invoke() ?? string.Empty,
            filePaths);
        if (verdict.IsRefused)
        {
            new OpenErrModalCmd(
                _modalNavS,
                UICaptionProvider.SourceInspect.ErrorTitle,
                verdict.BuildRefusalMessage()).Execute(null);
            ActivateMainWindow();
            return;
        }

        if (verdict.HasFailures)
        {
            new OpenWarnModalCmd(
                _modalNavS,
                UICaptionProvider.SourceInspect.WarnTitle,
                verdict.BuildFailureSummary()).Execute(null);
            ActivateMainWindow();
        }

        filePaths = verdict.ReadablePaths;
        SetQueueCardText(pathText, filePaths);
        Remember(_appDataM, _browseKey, pathText);
        _afterImport?.Invoke(_item, pathText, filePaths);
        ActivateMainWindow();
    }

    private static string BuildPlaylistScanFailureMessage(string folderPath, IReadOnlyList<string> diagnostics)
    {
        List<string> lines = [string.Format(UILangProvider.Current["SourceQueue.ImportScanFailed"], folderPath)];
        lines.AddRange(diagnostics.Take(8));
        return string.Join(Environment.NewLine, lines);
    }

    private static string GetSelectedFolderPath(string[] filePaths)
    {
        if (filePaths.Length == 0) return string.Empty;

        string? firstDirectory = Path.GetDirectoryName(filePaths[0]);
        if (string.IsNullOrWhiteSpace(firstDirectory)) return string.Empty;

        foreach (string filePath in filePaths.Skip(1))
        {
            if (!string.Equals(firstDirectory, Path.GetDirectoryName(filePath), StringComparison.OrdinalIgnoreCase))
                return string.Empty;
        }

        return firstDirectory;
    }
}
