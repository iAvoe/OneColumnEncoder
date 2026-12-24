using System.IO;

namespace OneColumnEncoder.ViewModels;

public class PreviewSourceItem(string fullPath)
{
    public string FullPath { get; } = fullPath;
    public string VideoFilename { get; } = Path.GetFileName(fullPath);
    public string Title => VideoFilename;
}

/// <summary>
/// A frame server executable the preview of the selected tab can run through. The shared
/// RoundedDropdownMenu style greys out separator entries through an IsSeparator trigger, so the
/// item carries it too, even though this list never holds a separator.
/// </summary>
public class FrameServerToolItem(string fullPath)
{
    public string FullPath { get; } = fullPath;
    public string Title { get; } = Path.GetFileName(fullPath);
    public bool IsSeparator { get; } = false;
}

/// <summary>
/// One render's worth of frame server state, rebuilt from the current script on every preview,
/// so the previewer never renders a stale version of the filters.
/// </summary>
public sealed record FrameServerPreviewRequest(
    IFrameServerPreviewRunner Runner,
    string SrcPath,
    int FrameCount,
    IReadOnlyList<string> QueueFilePaths);

/// <summary>
/// Single view model behind the preview column of the FilterScribeModal window: the frame server
/// preview itself, the frame slider, the frame server executable dropdown and the view controls.
/// Only the frame server changes between VapourSynth, AviSynth and FFmpeg, that part lives in the
/// IFrameServerPreviewRunner, everything else here is shared. The window's confirm buttons stay
/// with the window's own view model, this one only carries what the preview itself needs.
/// </summary>
public class FrameServerPreviewerVM : BaseVM, IPreviewViewModel
{
    private enum PreviewTextState
    {
        Ready,
        ExtractingSource,
        ExtractingFiltered,
        FrameRendered,
        Cancelled,
        ScriptError,
        PreviewUnavailable,
        Custom,
    }

    private readonly ModalNavS _modalNavS;
    private readonly FrameServerKind _kind;
    private readonly SynchronizationContext? _uiContext;
    private readonly Func<string?, FrameServerPreviewRequest?> _createRequest;
    private readonly Func<bool>? _canPreview;
    private readonly Func<IReadOnlyList<string>> _getToolPaths;
    private readonly Func<IReadOnlyList<string>, string?>? _getPreferredToolPath;
    /// <summary>Total frames of the current source as the host knows it, 0 while still unknown.</summary>
    private readonly Func<long> _getFrameCount;
    /// <summary>Frame range and frame position, shared with the previewers of the other frame servers.</summary>
    private readonly PreviewFramePositionVM _framePosition;
    /// <summary>Built from the current script right before every preview, null until the first one.</summary>
    private IFrameServerPreviewRunner? _runner;
    /// <summary>Source the current runner was built for, the fallback when the source list is empty.</summary>
    private string _requestSourcePath = string.Empty;
    private CancellationTokenSource? _previewCts;
    private bool _isDisposed;
#pragma warning disable IDE0044 // Add readonly modifier, in case the user somehow launches multiple previews (should be impossible in current design)
    private bool _suppressSwitch;
#pragma warning restore IDE0044
    private bool _suppressToolChange;
    private bool _isReadyState;
    private PreviewTextState _statusState = PreviewTextState.Ready;
    private string? _statusDetail;

    private FrameServerPreviewerLangProvider _lang = new(UILangProvider.Current.LanguageCode);
    public FrameServerPreviewerLangProvider Lang
    {
        get => _lang;
        private set => SetProperty(ref _lang, value);
    }

    public FrameServerKind Kind => _kind;

    /// <summary>Window title, hardcoded in English on purpose, see LangProviderBase guidelines.</summary>
    public string WindowTitle => FrameServerTitles.For(_kind);

    /// <summary>Every executable the selected tab can serve the preview through, vspipe.exe for example.</summary>
    public ObservableCollection<FrameServerToolItem> FrameServerTools { get; } = [];

    private FrameServerToolItem? _selectedPreviewTool;
    /// <summary>The executable the next preview of this tab runs through.</summary>
    public FrameServerToolItem? SelectedPreviewTool
    {
        get => _selectedPreviewTool;
        set
        {
            if (!SetProperty(ref _selectedPreviewTool, value) || _suppressToolChange) return;

            // The frame still on screen was rendered by the previously selected executable
            InvalidateRenderedFrame();
        }
    }

    /// <summary>
    /// Rebuilds the executable list from the paths the host knows right now, keeping the current
    /// selection when it is still available. Called when the window opens and on every tab switch.
    /// </summary>
    public void RefreshTools()
    {
        string? previousPath = _selectedPreviewTool?.FullPath;
        string[] paths = [.. _getToolPaths()];

        bool sameTools = paths.Length == FrameServerTools.Count;
        for (int i = 0; sameTools && i < paths.Length; i++)
            sameTools = FrameServerTools[i].FullPath.Equals(paths[i], StringComparison.OrdinalIgnoreCase);

        if (!sameTools)
        {
            _suppressToolChange = true;
            try
            {
                FrameServerTools.Clear();
                foreach (string path in paths)
                    FrameServerTools.Add(new FrameServerToolItem(path));

                SelectedPreviewTool = ResolveTool(previousPath, paths);
            }
            finally
            {
                _suppressToolChange = false;
            }
        }
        else if (_selectedPreviewTool == null)
        {
            SelectedPreviewTool = ResolveTool(null, paths);
        }

        if (previousPath != null &&
            !string.Equals(previousPath, _selectedPreviewTool?.FullPath, StringComparison.OrdinalIgnoreCase))
            InvalidateRenderedFrame();
    }

    /// <summary>
    /// Seeds the frame range from the host before the first preview, so the frame slider already
    /// carries the source's total frames when the window opens. After a preview the frame count the
    /// request reported is the authoritative one, a running preview is left alone.
    /// </summary>
    public void RefreshFrameRange()
    {
        // A running preview owns its own frame, and once a preview reported a frame count that count
        // outranks what the host believes, so the slider keeps the range the frame server produced.
        if (_isBusy || _framePosition.IsRangeAuthoritative) return;

        long hostTotal = _getFrameCount();
        if (hostTotal <= 0) return;
        _framePosition.ApplyFrameCount((int)Math.Clamp(hostTotal, 1, int.MaxValue));
    }

    /// <summary>Keeps the selection, otherwise takes the host's preferred executable, otherwise the first one.</summary>
    private FrameServerToolItem? ResolveTool(string? preferredPath, IReadOnlyList<string> paths)
    {
        FrameServerToolItem? match = FrameServerTools.FirstOrDefault(tool =>
            tool.FullPath.Equals(preferredPath, StringComparison.OrdinalIgnoreCase));
        if (match != null) return match;

        string? hostPreferredPath = _getPreferredToolPath?.Invoke(paths);
        return FrameServerTools.FirstOrDefault(tool =>
                   tool.FullPath.Equals(hostPreferredPath, StringComparison.OrdinalIgnoreCase))
               ?? FrameServerTools.FirstOrDefault();
    }

    private void InvalidateRenderedFrame()
    {
        CancelPreview();
        _renderedFrame = null;
        IsBusy = false;
        SourceImage = null;
        EncodedImage = null;
        SetReadyTexts();
        RefreshFrameStepState();
    }

    private string _videoFilename;
    public string VideoFilename
    {
        get => _videoFilename;
        private set => SetProperty(ref _videoFilename, value);
    }

    public ObservableCollection<PreviewSourceItem> PreviewSources { get; } = [];

    private PreviewSourceItem? _selectedPreviewSource;
    public PreviewSourceItem? SelectedPreviewSource
    {
        get => _selectedPreviewSource;
        set
        {
            if (SetProperty(ref _selectedPreviewSource, value) && value != null && !_suppressSwitch)
                SwitchSource(value.FullPath);
        }
    }

    private ImageSource? _sourceImage;
    public ImageSource? SourceImage
    {
        get => _sourceImage;
        private set => SetProperty(ref _sourceImage, value);
    }

    private ImageSource? _encodedImage;
    public ImageSource? EncodedImage
    {
        get => _encodedImage;
        private set => SetProperty(ref _encodedImage, value);
    }

    /// <summary>The frame the next preview renders, shared with the frame slider and the other tabs.</summary>
    public int CurrentFrame
    {
        get => _framePosition.CurrentFrame;
        set => _framePosition.MoveTo(value);
    }

    public int TotalFrames => _framePosition.TotalFrames;

    private bool _isBusy;
    /// <summary>Frame currently shown by SourceImage/EncodedImage, null before the first successful preview.</summary>
    private int? _renderedFrame;
    public bool IsBusy
    {
        get => _isBusy;
        private set
        {
            if (!SetProperty(ref _isBusy, value)) return;
            OnPropertyChanged(nameof(IsIdle));
            UpdatePreviewButtonText();
            PreviewCommand?.OnCanExecuteChanged();
            RefreshFrameStepState();
        }
    }

    public bool IsIdle => !IsBusy;

    private string _statusText = string.Empty;
    public string StatusText
    {
        get => _statusText;
        private set => SetProperty(ref _statusText, value);
    }

    private string _frameServerLogText = string.Empty;
    public string FrameServerLogText
    {
        get => _frameServerLogText;
        private set => SetProperty(ref _frameServerLogText, value);
    }

    private string _previewButtonText = string.Empty;
    public string PreviewButtonText
    {
        get => _previewButtonText;
        private set => SetProperty(ref _previewButtonText, value);
    }

    private string _inspectButtonText = string.Empty;
    public string InspectButtonText
    {
        get => _inspectButtonText;
        private set => SetProperty(ref _inspectButtonText, value);
    }

    private int _zoomPercent = 100;
    public int ZoomPercent
    {
        get => _zoomPercent;
        private set => SetProperty(ref _zoomPercent, value);
    }

    public int PreviewPositionSeconds
    {
        get => _framePosition.CurrentFrame;
        set => _framePosition.MoveTo(value);
    }

    public int MaxPositionSeconds => _framePosition.MaxPositionSeconds;

    public ObservableCollection<string> PositionTickLabels => _framePosition.PositionTickLabels;

    public ActionCmd PreviewCommand { get; }
    public ActionCmd InspectFrameDataCommand { get; }
    public ActionCmd PreviousFrameCommand { get; }
    public ActionCmd NextFrameCommand { get; }
    /// <summary>Previous frame, preview/cancel and next frame buttons of the preview column.</summary>
    public ButtonGroupVM PreviewButtons { get; }

    private bool _isFitMode;
    public bool IsFitMode => _isFitMode;
    public void SetFitMode(bool isFitMode) => _isFitMode = isFitMode;
    public void SetZoomPercent(int percent) => ZoomPercent = Math.Max(1, percent);

    public int PreviewFrameWidth => _runner?.FrameWidth ?? 0;
    public int PreviewFrameHeight => _runner?.FrameHeight ?? 0;

    // Frame server preview: source frame against the filtered result frame, no encode involved,
    // so the right watermark says RESULT instead of the encoder preview's ENCODE.
    // Watermark words are constants, uppercase English in every language, never translated
    public const string WatermarkSourceText = "SOURCE";
    public const string WatermarkResultText = "RESULT";
    public string LeftWatermarkText => WatermarkSourceText;
    public string RightWatermarkText => WatermarkResultText;
    public string ScreenBrightnessUnsupportedHint => Lang.ScreenBrightnessUnsupported;

    public FrameServerPreviewerVM(
        ModalNavS modalNavS,
        FrameServerKind kind,
        Func<string?, FrameServerPreviewRequest?> createRequest,
        Func<bool>? canPreview = null,
        Func<IReadOnlyList<string>>? getToolPaths = null,
        Func<IReadOnlyList<string>, string?>? getPreferredToolPath = null,
        Func<long>? getFrameCount = null,
        PreviewFramePositionVM? framePosition = null)
    {
        _modalNavS = modalNavS;
        _kind = kind;
        _createRequest = createRequest;
        _canPreview = canPreview;
        _getToolPaths = getToolPaths ?? (() => []);
        _getPreferredToolPath = getPreferredToolPath;
        _getFrameCount = getFrameCount ?? (() => 0);
        _framePosition = framePosition ?? new PreviewFramePositionVM();
        _uiContext = SynchronizationContext.Current;
        _videoFilename = string.Empty;

        PreviewCommand = new ActionCmd(_ => PreviewOrCancel(), _ => IsBusy || _canPreview?.Invoke() != false);
        InspectFrameDataCommand = new ActionCmd(_ => ShowFrameDataDebug());
        PreviousFrameCommand = new ActionCmd(_ => StepFrame(-1), _ => CanStepFrame(-1));
        NextFrameCommand = new ActionCmd(_ => StepFrame(1), _ => CanStepFrame(1));
        PreviewButtons = ButtonGroupVM.CreateThreeButton(
            Lang.PreviousFrameButtonText,
            Lang["Preview"],
            Lang.NextFrameButtonText,
            PreviousFrameCommand,
            PreviewCommand,
            NextFrameCommand);
        PreviewButtons.B3_1Icon = SvgIconProvider.GamePrevFrame;
        PreviewButtons.B3_2Icon = SvgIconProvider.GamePlay;
        PreviewButtons.B3_3Icon = SvgIconProvider.GameNextFrame;

        _framePosition.PropertyChanged += OnFramePositionPropertyChanged;

        SetReadyTexts();
        RefreshTools();
        RefreshFrameStepState();
        UILangProvider.CurrentChanged += OnLanguageChanged;
    }

    private bool CanStepFrame(int delta)
    {
        if (_isDisposed || IsBusy || _renderedFrame != CurrentFrame || _canPreview?.Invoke() == false) return false;

        int target = CurrentFrame + delta;
        return target >= 0 && target < TotalFrames;
    }

    private void StepFrame(int delta)
    {
        if (!CanStepFrame(delta)) return;

        // Move the frame slider first, then run the ordinary preview for the new frame.
        CurrentFrame += delta;
        OnPropertyChanged(nameof(CurrentFrame));
        OnPropertyChanged(nameof(PreviewPositionSeconds));
        PreviewOrCancel();
    }

    private void OnFramePositionPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(PreviewFramePositionVM.CurrentFrame)
            or nameof(PreviewFramePositionVM.TotalFrames)
            or nameof(PreviewFramePositionVM.MaxPositionSeconds))
            RunOnUi(RefreshFrameStepState);
    }

    private void RefreshFrameStepState()
    {
        bool canInteract = !_isDisposed
            && !IsBusy
            && _renderedFrame == CurrentFrame
            && _canPreview?.Invoke() != false;
        PreviewButtons.B3_1IsEnabled = canInteract && CurrentFrame > 0;
        PreviewButtons.B3_3IsEnabled = canInteract && CurrentFrame < MaxPositionSeconds;
        PreviousFrameCommand.OnCanExecuteChanged();
        NextFrameCommand.OnCanExecuteChanged();
    }

    /// <summary>Re-checks the preview and frame step buttons after the preview prerequisites change.</summary>
    public void RefreshCommandStates()
    {
        PreviewCommand.OnCanExecuteChanged();
        RefreshFrameStepState();
    }

    private void PreviewOrCancel()
    {
        if (_isDisposed) return;

        if (IsBusy)
        {
            CancelPreview();
            return;
        }

        // The dropdown can end up without a selection, the executable list being rebuilt around it
        // for example, then the host has nothing to build a frame server from. Ask for the paths again.
        if (SelectedPreviewTool == null) RefreshTools();

        FrameServerPreviewRequest? request = _createRequest(SelectedPreviewTool?.FullPath);
        if (request == null)
        {
            // The window shows the frame server log, not the status line, so put the reason there,
            // otherwise pressing the button would look like nothing happened at all.
            SetStatus(PreviewTextState.PreviewUnavailable);
            SetReadyState(false);
            AppendLogLine(Lang.StatusPreviewUnavailable);
            return;
        }

        ApplyRequest(request);
        _ = GeneratePreviewAsync();
    }

    /// <summary>
    /// Takes the frame server the host just built from the current script, plus the source list it
    /// was built for, so the cached previewer follows tab switches and queue/concat changes.
    /// </summary>
    private void ApplyRequest(FrameServerPreviewRequest request)
    {
        if (!ReferenceEquals(_runner, request.Runner))
        {
            IFrameServerPreviewRunner? previous = _runner;
            _runner = request.Runner;
            previous?.Dispose();
        }

        // The frame count of the frame server that was just built outranks the host's, the position
        // the user or an earlier preview picked is kept and only clamped to the new range.
        _framePosition.ApplyFrameCount(request.FrameCount, authoritative: true);

        string selectedPath = SelectedPreviewSource?.FullPath ?? request.SrcPath;
        _requestSourcePath = request.SrcPath;
        _suppressSwitch = true;
        PreviewSources.Clear();
        foreach (string path in request.QueueFilePaths.Count > 0 ? request.QueueFilePaths : [request.SrcPath])
            if (!string.IsNullOrWhiteSpace(path))
                PreviewSources.Add(new PreviewSourceItem(path));
        SelectedPreviewSource =
            PreviewSources.FirstOrDefault(source => source.FullPath.Equals(selectedPath, StringComparison.OrdinalIgnoreCase))
            ?? PreviewSources.FirstOrDefault();
        _suppressSwitch = false;
        VideoFilename = Path.GetFileName(SelectedPreviewSource?.FullPath ?? request.SrcPath);

        OnPropertyChanged(nameof(PreviewFrameWidth));
        OnPropertyChanged(nameof(PreviewFrameHeight));
    }

    private async Task GeneratePreviewAsync()
    {
        if (_isDisposed) return;

        IFrameServerPreviewRunner? runner = _runner;
        if (runner == null) return;

        CancellationTokenSource? previousCts = _previewCts;
        CancellationTokenSource cts = new();
        _previewCts = cts;
        previousCts?.Dispose();
        CancellationToken token = cts.Token;

        try
        {
            // The runner validates the source it is about to render, so hand the scripts over first:
            // the FFmpeg runner only learns its source path from here, validating before this call
            // reported !source on every first preview.
            runner.RefreshScripts(SelectedPreviewSource?.FullPath ?? _requestSourcePath);

            string? validationError = runner.Validate();
            if (validationError != null)
            {
                SetStatus(PreviewTextState.Custom, validationError);
                AppendLogLine($"{Lang.LogErrorPrefix}{validationError}");
                return;
            }

            IsBusy = true;
            SetReadyState(false);

            SetStatus(PreviewTextState.ExtractingSource);
            int renderedFrame = CurrentFrame;
            FrameServerPreviewResult result = await runner.RenderAsync(renderedFrame, SetLogText, token);

            if (result.SourceImage == null || result.EncodedImage == null)
                throw new FileNotFoundException(Lang.PreviewFrameFileMissing);

            SourceImage = result.SourceImage;
            EncodedImage = result.EncodedImage;
            _renderedFrame = renderedFrame;

            SetStatus(PreviewTextState.FrameRendered);
        }
        catch (OperationCanceledException)
        {
            if (!_isDisposed)
            {
                SetStatus(PreviewTextState.Cancelled);
                AppendLogLine(Lang.StatusCancelled);
            }
        }
        catch (ObjectDisposedException) when (_isDisposed) { }
        catch (FrameServerProcessException ex)
        {
            if (!_isDisposed)
            {
                string message = string.Format(CultureInfo.CurrentCulture, Lang.LogExitCode, ex.ToolName, ex.ExitCode);
                AppendLogLine(message);
                SetStatus(PreviewTextState.Custom, message);
            }
        }
        catch (Exception ex)
        {
            if (!_isDisposed)
            {
                SetStatus(PreviewTextState.Custom, ex.Message);
                AppendLogLine($"{Lang.LogErrorPrefix}{ex.Message}");
            }
        }
        finally
        {
            if (ReferenceEquals(_previewCts, cts))
                _previewCts = null;
            cts.Dispose();

            if (!_isDisposed)
            {
                IsBusy = false;
                // Let the empty log placeholder appear once no more output can arrive.
                RunOnUi(() => FrameServerLogText = BuildLogText());
            }
        }
    }

    /// <summary>Frame server output as-is, the runner buffers its own log; the displayed text is built from it.</summary>
    private string _logSnapshot = string.Empty;

    /// <summary>Receives the frame server log snapshot, the runner buffers its own output.</summary>
    private void SetLogText(string snapshot) => RunOnUi(() =>
    {
        _logSnapshot = snapshot;
        FrameServerLogText = BuildLogText();
    });

    /// <summary>Appends a view model generated line below the frame server output.</summary>
    private void AppendLogLine(string line) => RunOnUi(() =>
    {
        _logSnapshot = _logSnapshot.Length == 0
            ? line
            : $"{_logSnapshot}{Environment.NewLine}{line}";
        FrameServerLogText = BuildLogText();
    });

    /// <summary>
    /// A frame server that works fine can stay completely silent (ffmpeg does),
    /// an empty panel would then read as a failure, so say what happened instead.
    /// Silent while extracting, progress lines may still arrive.
    /// </summary>
    private string BuildLogText()
    {
        if (_logSnapshot.Length > 0 || IsBusy) return _logSnapshot;

        // A preview that never started leaves no frame server output behind, so show the reason
        // the view model has instead of an empty panel.
        return _statusState switch
        {
            PreviewTextState.Ready => Lang.LogEmpty,
            PreviewTextState.PreviewUnavailable => Lang.StatusPreviewUnavailable,
            _ => BuildStatusText(),
        };
    }

    private void SwitchSource(string newPath)
    {
        CancelPreview();
        _renderedFrame = null;
        IsBusy = false;
        SourceImage = null;
        EncodedImage = null;
        CurrentFrame = 0;
        VideoFilename = Path.GetFileName(newPath);
        RefreshFrameStepState();

        try
        {
            _runner?.RefreshScripts(newPath);
        }
        catch (Exception ex)
        {
            SetStatus(PreviewTextState.ScriptError, ex.Message);
            AppendLogLine($"{Lang.LogErrorPrefix}{string.Format(CultureInfo.CurrentCulture, Lang.StatusScriptError, ex.Message)}");
            return;
        }

        SetReadyTexts();
    }

    private void CancelPreview()
    {
        try { _previewCts?.Cancel(); }
        catch (ObjectDisposedException) { }
        _runner?.KillActiveProcess();
    }

    private void ShowFrameDataDebug()
    {
        StringBuilder sb = new();
        // Full command line first, no header, so it can be copied straight out of the modal.
        string? commandPreview = _runner?.GetCommandLinePreview(CurrentFrame);
        if (!string.IsNullOrWhiteSpace(commandPreview))
            sb.AppendLine(commandPreview).AppendLine();
        sb.AppendLine(string.Format(CultureInfo.CurrentCulture, Lang.DebugSourceVideo, SelectedPreviewSource?.FullPath ?? Lang.NoneText));
        sb.AppendLine(string.Format(CultureInfo.CurrentCulture, Lang.DebugTotalFrames, TotalFrames));
        sb.AppendLine(string.Format(CultureInfo.CurrentCulture, Lang.DebugMaxPositionSeconds, MaxPositionSeconds));
        sb.AppendLine();
        _runner?.AppendDebugInfo(sb);

        new OpenDebugModalCmd(_modalNavS, $"{WindowTitle} frame data", sb.ToString()).Execute(null);
    }

    private void SetReadyTexts()
    {
        SetStatus(PreviewTextState.Ready);
        SetReadyState(true);
        UpdatePreviewButtonText();
    }

    private void SetReadyState(bool isReady)
    {
        _isReadyState = isReady;
        _logSnapshot = string.Empty;
        RunOnUi(() => FrameServerLogText = isReady ? Lang.StatusReady : BuildLogText());
    }

    private void SetStatus(PreviewTextState state, string? detail = null)
    {
        _statusState = state;
        _statusDetail = detail;
        RunOnUi(() => StatusText = BuildStatusText());
    }

    private string BuildStatusText() => _statusState switch
    {
        PreviewTextState.Ready => Lang.StatusReady,
        PreviewTextState.ExtractingSource => Lang.StatusExtractingSource,
        PreviewTextState.ExtractingFiltered => Lang.StatusExtractingFiltered,
        PreviewTextState.FrameRendered => string.Format(CultureInfo.CurrentCulture, Lang.StatusFrameRendered, CurrentFrame),
        PreviewTextState.Cancelled => Lang.StatusCancelled,
        PreviewTextState.ScriptError => string.Format(CultureInfo.CurrentCulture, Lang.StatusScriptError, _statusDetail ?? string.Empty),
        PreviewTextState.PreviewUnavailable => Lang.StatusPreviewUnavailable,
        PreviewTextState.Custom => _statusDetail ?? string.Empty,
        _ => Lang.StatusReady,
    };

    private void UpdatePreviewButtonText()
    {
        PreviewButtonText = IsBusy ? Lang["Cancel"] : Lang["Preview"];
        InspectButtonText = Lang.InspectButtonText;
        PreviewButtons.B3_1Text = Lang.PreviousFrameButtonText;
        PreviewButtons.B3_2Text = PreviewButtonText;
        PreviewButtons.B3_3Text = Lang.NextFrameButtonText;
    }

    private void RunOnUi(Action action)
    {
        if (_uiContext == null || SynchronizationContext.Current == _uiContext)
        {
            action();
            return;
        }

        _uiContext.Post(static state => ((Action)state!).Invoke(), action);
    }

    private void OnLanguageChanged()
    {
        Lang = new FrameServerPreviewerLangProvider(UILangProvider.Current.LanguageCode);
        UpdatePreviewButtonText();
        RunOnUi(() =>
        {
            StatusText = BuildStatusText();
            FrameServerLogText = _isReadyState ? Lang.StatusReady : BuildLogText();
            OnPropertyChanged(nameof(ScreenBrightnessUnsupportedHint));
        });
    }

    public override void Dispose()
    {
        if (_isDisposed) return;

        _isDisposed = true;
        UILangProvider.CurrentChanged -= OnLanguageChanged;
        _framePosition.PropertyChanged -= OnFramePositionPropertyChanged;
        CancelPreview();
        _runner?.Dispose();

        base.Dispose();
        GC.SuppressFinalize(this);
    }
}
