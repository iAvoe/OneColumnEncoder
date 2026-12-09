using OneColumnEncoder.ChapterTool;
using OneColumnEncoder.RepartManagement;

namespace OneColumnEncoder.Commands.OpenClose;

/// <summary>
/// Opens the Repart configuration modal. If a plan already exists, it is shown directly;
/// otherwise the sources are imported, analyzed, and passed to the modal for editing.
/// </summary>
public sealed class OpenRepartConfCmd(
    ModalNavS modalNavS,
    Func<string> getFfprobePath,
    Func<string?>? getFFmpegPath,
    Func<RepartPlanM?> getCurrentPlan,
    Action<RepartPlanM> applyPlan,
    Action<bool>? setMainOverlayVisible = null,
    bool forceReimport = false) : OpenCloseBase(modalNavS)
{
    private readonly Action<bool>? _setMainOverlayVisible = setMainOverlayVisible;

    /// <summary>
    /// Brings an already-open window to the front; otherwise imports and analyzes sources,
    /// or reuses the current plan, then shows the configuration modal.
    /// </summary>
    public override async void Execute(object? parameter)
    {
        if (TryActivateExistingWindow<RepartConfModal>()) return;

        RepartPlanM? initialPlan = forceReimport ? null : getCurrentPlan();
        if (initialPlan == null)
        {
            bool importAsChapterFile = RepartChapterImportPrompt.Confirm(ModalNavS);
            _setMainOverlayVisible?.Invoke(true);
            try
            {
                initialPlan = importAsChapterFile
                    ? await ImportChapterFolderAsync()
                    : await ImportFilesAsync();
            }
            finally
            {
                _setMainOverlayVisible?.Invoke(false);
            }

            if (initialPlan == null) return;
        }

        RepartConfModal window = new();
        RepartConfVM vm = new(
            ModalNavS,
            window.Close,
            applyPlan,
            getFFmpegPath?.Invoke(),
            getFfprobePath());
        ShowModal(window, vm, closeOpenStack: true);
        _ = vm.InitializeAsync(initialPlan);
    }

    /// <summary>
    /// Lets the user pick one or more source files, runs compatibility analysis, and shows an import summary.
    /// </summary>
    /// <returns>The analyzed plan, or null if cancelled or no plan could be produced.</returns>
    private async Task<RepartPlanM?> ImportFilesAsync()
    {
        OpenFileDialog dialog = new()
        {
            Title = UILangProvider.Current["SourceQueue.SelectFilesTitle"],
            Filter = new SrcFilePickerLangProvider(UILangProvider.Current.LanguageCode).VideoFilter,
            Multiselect = true,
            CheckFileExists = true,
            CheckPathExists = true
        };

        if (dialog.ShowDialog(Application.Current.MainWindow) != true) return null;

        string[] filePaths = dialog.FileNames;
        // Rejection is ffprobe-based: files that ffprobe cannot read are excluded
        // by the staged compatibility analysis, no extension pre-filter runs here.
        if (filePaths.Length == 0)
        {
            new OpenErrModalCmd(ModalNavS, RepartConfVM.WindowTitleText, RepartLangProvider.Current.SourceRequired)
                .Execute(null);
            return null;
        }

        RepartAnalysisResult? result = await RunAnalysisAsync(
            filePaths,
            requireMultipleSources: false,
            isSingleVideoImport: filePaths.Length == 1);
        if (result?.Plan == null) return null;

        new OpenSuccModalCmd(
            ModalNavS,
            RepartConfVM.WindowTitleText,
            string.Format(
                RepartLangProvider.Current["ImportSummary"],
                result.Plan.Sources.Count,
                result.Excluded.Count)).Execute(null);
        return result.Plan;
    }

    /// <summary>
    /// Imports a disc chapter/playlist folder and builds output segments and dividers from chapter markers.
    /// </summary>
    /// <returns>The analyzed plan with chapter-based segments, or null if cancelled or no plan was produced.</returns>
    private async Task<RepartPlanM?> ImportChapterFolderAsync()
    {
        PlaylistImportResult? import = await PlaylistImportService.ImportAsync(
            ModalNavS,
            new PlaylistImportStrings(
                RepartLangProvider.Current["SelectPlaylistFolder"],
                RepartConfVM.WindowTitleText,
                BuildPlaylistScanFailureMessage,
                fileName => string.Format(RepartLangProvider.Current["ChapterImportFailed"], fileName),
                RepartLangProvider.Current["ChapterSourcesMissing"]));
        if (import == null) return null;

        RepartAnalysisResult? result = await RunAnalysisAsync(import.srcPaths, requireMultipleSources: false);
        if (result?.Plan == null)
            return null;

        ApplyChapterDividers(result.Plan, import.Chapter);
        new OpenSuccModalCmd(
            ModalNavS,
            RepartConfVM.WindowTitleText,
            string.Format(
                RepartLangProvider.Current["ImportSummary"],
                result.Plan.Sources.Count,
                result.Excluded.Count)).Execute(null);
        return result.Plan;
    }

    /// <summary>
    /// Builds an error message for a scan with no usable MPLS playlists, listing the folder and diagnostics.
    /// </summary>
    private static string BuildPlaylistScanFailureMessage(string folderPath, IReadOnlyList<string> diagnostics)
    {
        List<string> lines = [$"No usable MPLS playlists were found in: {folderPath}"];
        lines.AddRange(diagnostics.Take(8));
        return string.Join(Environment.NewLine, lines);
    }

    /// <summary>
    /// Runs compatibility checks and filtering on the given files before the window opens,
    /// then reports excluded sources in a single summary.
    /// </summary>
    /// <param name="filePaths">The video files to analyze.</param>
    /// <param name="requireMultipleSources">If true, at least two sources must pass.</param>
    /// <returns>The analysis result, or null if cancelled, errored, or no plan could be formed.</returns>
    private async Task<RepartAnalysisResult?> RunAnalysisAsync(
        IReadOnlyList<string> filePaths,
        bool requireMultipleSources = true,
        bool isSingleVideoImport = false)
    {
        RepartAnalysisResult result;
        try
        {
            result = await RepartCompatibilityAnalyzer.AnalyzeAndFilterAsync(
                ffprobePath: getFfprobePath(),
                ffmpegPath: getFFmpegPath?.Invoke(),
                filePaths: filePaths,
                confirmKeepInterlacedSource: source => RepartInterlacedPrompt.Confirm(ModalNavS, RepartConfVM.WindowTitleText, source),
                confirmExpandFrameCountSearch: source => RepartFrameCountPrompt.Confirm(ModalNavS, RepartConfVM.WindowTitleText, source),
                onFileProgress: null,
                onExcluded: null,
                cancellationToken: default,
                requireMultipleSources: requireMultipleSources,
                isSingleVideoImport: isSingleVideoImport);
        }
        catch (OperationCanceledException) { return null; }
        catch (Exception ex)
        {
            new OpenErrModalCmd(ModalNavS, RepartConfVM.WindowTitleText, ex.Message).Execute(null);
            return null;
        }

        if (result.Plan == null)
        {
            if (result.Excluded.Count > 0)
            {
                new OpenErrModalCmd(
                    ModalNavS,
                    RepartConfVM.WindowTitleText,
                    BuildExcludedSummary(result.Excluded, result.FatalMessage)).Execute(null);
            }
            else
            {
                new OpenErrModalCmd(
                    ModalNavS,
                    RepartConfVM.WindowTitleText,
                    result.FatalMessage ?? RepartLangProvider.Current.SourceRequired).Execute(null);
            }
            return null;
        }

        return result;
    }

    /// <summary>
    /// Replaces the plan's segments and dividers with chapter-derived segments,
    /// converting chapter start times to frames using the plan's frame rate.
    /// </summary>
    //private static void ApplyChapterDividers(RepartPlanM plan, DiscChapterReadResult chapters)
    //{
    //    if (plan.FrameRate <= 0d || plan.TotalFrames <= 0) return;

    //    List<(long Frame, string Name)> chapterMarkers = [.. chapters.Chapters
    //        .Where(chapter => !chapter.IsSeparator)
    //        .Select(chapter => (
    //            Frame: (long)Math.Round(chapter.StartTime.TotalSeconds * plan.FrameRate),
    //            chapter.Name))
    //        .Where(marker => marker.Frame >= 0 && marker.Frame < plan.TotalFrames)
    //        .DistinctBy(marker => marker.Frame)
    //        .OrderBy(marker => marker.Frame)];

    //    if (chapterMarkers.Count == 0) return;

    //    List<RepartOutputSegmentM> outputs = [];
    //    long first = 0;
    //    for (int i = 0; i < chapterMarkers.Count; i++)
    //    {
    //        long nextFirst = i + 1 < chapterMarkers.Count
    //            ? chapterMarkers[i + 1].Frame
    //            : plan.TotalFrames;
    //        long last = nextFirst - 1;
    //        if (last < first)
    //        {
    //            first = nextFirst;
    //            continue;
    //        }

    //        outputs.Add(new RepartOutputSegmentM(
    //            Guid.NewGuid(),
    //            RepartConfVM.BuildEpisodeName(i + 1, chapterMarkers[i].Name),
    //            first,
    //            last));
    //        first = nextFirst;
    //    }

    //    plan.Outputs.Clear();
    //    plan.Outputs.AddRange(outputs);
    //    plan.Dividers.Clear();
    //    plan.Dividers.AddRange(outputs.Take(outputs.Count - 1)
    //        .Select(output => new RepartDividerM(Guid.NewGuid(), output.LastFrame, false)));
    //}
    /// <summary>
    /// Converts imported chapter starts into chapter markers. Chapter lines only
    /// annotate the timeline; they do not split or mask outputs by default.
    /// </summary>
    private static void ApplyChapterDividers(RepartPlanM plan, DiscChapterReadResult chapters)
    {
        if (plan.FrameRate <= 0d || plan.TotalFrames <= 0 || chapters == null) return;
        plan.Outputs.Clear();
        plan.Dividers.Clear();

        HashSet<long> dividerFrames = [];
        foreach (DiscChapterMarker chapter in chapters.Chapters)
        {
            if (chapter.IsSeparator) continue;

            // A divider stores the last frame on its left; a chapter that starts
            // at frame N is therefore marked at N - 1.
            long startFrame = (long)Math.Round(chapter.StartTime.TotalSeconds * plan.FrameRate);
            long dividerFrame = startFrame - 1;
            if (dividerFrame < 0 || dividerFrame >= plan.TotalFrames - 1) continue;
            dividerFrames.Add(dividerFrame);
        }

        plan.Dividers.AddRange(dividerFrames
            .OrderBy(frame => frame)
            .Select(frame => new RepartDividerM(Guid.NewGuid(), frame, false, RepartDividerKind.Chapter)));
    }

    /// <summary>
    /// Builds the no-plan error message, combining the excluded sources summary with any fatal message.
    /// </summary>
    private static string BuildExcludedSummary(
        IReadOnlyList<RepartExcludedSrcInfo> excludedItems,
        string? fatalMessage)
    {
        List<string> sections = [];
        if (excludedItems.Count > 0)
        {
            sections.Add(string.Format(RepartLangProvider.Current["ExcludedCount"], excludedItems.Count));
            sections.AddRange(excludedItems.Select(FormatExcludedSummaryLine));
        }

        if (!string.IsNullOrWhiteSpace(fatalMessage))
            sections.Add(fatalMessage.Trim());

        return string.Join(Environment.NewLine + Environment.NewLine, sections);
    }

    /// <summary>
    /// Formats an excluded source as its display name plus the localized exclusion reason.
    /// </summary>
    private static string FormatExcludedSummaryLine(RepartExcludedSrcInfo info) =>
        string.Join(
            Environment.NewLine,
            info.DisplayName,
            RepartExclusionMessages.FormatReason(info));
}
