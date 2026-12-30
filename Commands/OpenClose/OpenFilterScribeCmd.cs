namespace OneColumnEncoder.Commands.OpenClose;

/// <summary>
/// Opens the filter script scribe modal for editing AVS/Vpy filter scripts.
/// </summary>
public class OpenFilterScribeCmd(
    ModalNavS modalNavS,
    Func<string> getsrcPath,
    Func<ToolItemCardVM> getAvsItem,
    Func<ToolItemCardVM> getVpyItem,
    Func<SrcFileKind?> getPreferredScriptSrcKind,
    Func<string?> getSelectedUpstreamExeName,
    Action<ToolItemCardVM, SrcFileKind, string> afterImport, // File save & ItemCard write back
    Action<string?> applyFFmpegFilterArgs,
    Func<bool> hasSourceValidationError,
    Func<bool> hasSarRepairWarning,
    Func<string?> getSrcFFprobeJson,
    Func<SrcRevisionRequest, string?> sourceReviser,
    Func<bool> isOneLineShotSelected,
    Func<bool>? isQueueRoute = null,
    Func<string[]>? getQueueFilePaths = null,
    Func<bool>? isConcatRoute = null,
    Func<string[]>? getConcatFilePaths = null,
    Func<bool>? isRepartRoute = null,
    Action<string?, string?>? applyScriptFilters = null,
    Func<string?>? getVspipePath = null,
    Func<string?>? getVspipeY4mArg = null,
    Func<long>? getTotalFrames = null,
    Func<string?>? getAvs2yuvPath = null,
    Func<string?>? getAvs2pipemodPath = null,
    Func<string?>? getFfmpegPath = null,
    Func<string?>? getFFmpegFilterText = null,
    Func<string?>? getTextEditorPath = null) : OpenCloseBase(modalNavS)
{
    /// <summary>
    /// Shows a warning if a one-line shot is selected; otherwise brings an existing
    /// window to the front or shows the filter scribe modal.
    /// </summary>
    public override void Execute(object? parameter)
    {
        if (isOneLineShotSelected())
        {
            ConfirmationModal warnWindow = new();
            CloseModalCmd closeCmd = new(warnWindow.Close);
            ConfirmationVM warnVm = ConfirmationVM.CreateWarning(
                UICaptionProvider.Buttons.FilterScribe,
                UICaptionProvider.Hints.FilterScribeDisabled,
                closeCmd, closeCmd);

            ShowModal(warnWindow, warnVm, showDialog: true, closeOpenStack: true);
            return;
        }

        if (TryActivateExistingWindow<FilterScribeModal>())
            return;

        FilterScribeModal window = new();
        FilterScribeVM vm = new(
            ModalNavS,
            window.Close,
            getsrcPath,
            getAvsItem(), getVpyItem(),
            getPreferredScriptSrcKind,
            getSelectedUpstreamExeName,
            afterImport,
            applyFFmpegFilterArgs,
            hasSourceValidationError,
            hasSarRepairWarning,
            getSrcFFprobeJson(),
            sourceReviser,
            isQueueRoute,
            getQueueFilePaths,
            isConcatRoute,
            getConcatFilePaths,
            isRepartRoute,
            applyScriptFilters,
            getVspipePath,
            getVspipeY4mArg,
            getTotalFrames,
            getAvs2yuvPath,
            getAvs2pipemodPath,
            getFfmpegPath,
            getFFmpegFilterText,
            getTextEditorPath);
        ShowModal(window, vm, closeOpenStack: true);
    }
}
