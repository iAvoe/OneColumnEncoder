using System.IO;

namespace OneColumnEncoder.ViewModels;

public class PreviewSourceItem(string fullPath)
{
    public string FullPath { get; } = fullPath;
    public string VideoFilename { get; } = Path.GetFileName(fullPath);
    public string Title => VideoFilename;
}

/// <summary>
/// Single view model behind FrameServerPreviewerPanel and FrameServerPreviewerDialog.
/// Only the frame server itself changes between VapourSynth, AviSynth and FFmpeg, that part
/// lives in the matching IFrameServerPreviewRunner, everything else here is shared.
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
        Custom,
    }

    private readonly ModalNavS _modalNavS;
    private readonly IFrameServerPreviewRunner _runner;
    private readonly SynchronizationContext? _uiContext;
    private CancellationTokenSource? _previewCts;
    private bool _isDisposed;
#pragma warning disable IDE0044 // Add readonly modifier, in case the user somehow launches multiple previews (should be impossible in current design)
    private bool _suppressSwitch;
#pragma warning restore IDE0044
    private bool _isReadyState;
    private PreviewTextState _statusState = PreviewTextState.Ready;
    private string? _statusDetail;

    private FrameServerPreviewerLangProvider _lang = new(UILangProvider.Current.LanguageCode);
    public FrameServerPreviewerLangProvider Lang
    {
        get => _lang;
        private set => SetProperty(ref _lang, value);
    }

    public FrameServerKind Kind => _runner.Kind;

    /// <summary>Window title, hardcoded in English on purpose, see LangProviderBase guidelines.</summary>
    public string WindowTitle => _runner.WindowTitle;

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

    private int _currentFrame;
    public int CurrentFrame
    {
        get => _currentFrame;
        set
        {
            int clamped = Math.Clamp(value, 0, TotalFrames - 1);
            if (SetProperty(ref _currentFrame, clamped))
                OnPropertyChanged(nameof(PreviewPositionSeconds));
        }
    }

    public int TotalFrames { get; }

    private bool _isBusy;
    public bool IsBusy
    {
        get => _isBusy;
        private set
        {
            if (!SetProperty(ref _isBusy, value)) return;
            OnPropertyChanged(nameof(IsIdle));
            UpdatePreviewButtonText();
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

    private int _zoomPercent = 100;
    public int ZoomPercent
    {
        get => _zoomPercent;
        private set => SetProperty(ref _zoomPercent, value);
    }

    public int PreviewPositionSeconds
    {
        get => CurrentFrame;
        set => CurrentFrame = value;
    }

    private int _maxPositionSeconds = 1;
    public int MaxPositionSeconds
    {
        get => _maxPositionSeconds;
        private set => SetProperty(ref _maxPositionSeconds, value);
    }

    public ObservableCollection<string> PositionTickLabels { get; } = [];

    public ActionCmd PreviewCommand { get; }
    public ActionCmd InspectFrameDataCommand { get; }

    private bool _isFitMode;
    public bool IsFitMode => _isFitMode;
    public void SetFitMode(bool isFitMode) => _isFitMode = isFitMode;
    public void SetZoomPercent(int percent) => ZoomPercent = Math.Max(1, percent);

    public int PreviewFrameWidth => _runner.FrameWidth;
    public int PreviewFrameHeight => _runner.FrameHeight;

    public FrameServerPreviewerVM(
        ModalNavS modalNavS,
        IFrameServerPreviewRunner runner,
        string srcPath,
        int totalFrames,
        IEnumerable<string>? queueFilePaths = null)
    {
        _modalNavS = modalNavS;
        _runner = runner;
        _uiContext = SynchronizationContext.Current;
        _videoFilename = Path.GetFileName(srcPath);

        TotalFrames = totalFrames > 0 ? totalFrames : 1;
        MaxPositionSeconds = TotalFrames - 1;
        _currentFrame = Math.Min(MaxPositionSeconds, Math.Max(0, MaxPositionSeconds / 2));
        BuildPositionTickLabels(MaxPositionSeconds);

        _suppressSwitch = true;
        foreach (string path in (queueFilePaths ?? [srcPath]).Where(path => !string.IsNullOrWhiteSpace(path)))
            PreviewSources.Add(new PreviewSourceItem(path));
        SelectedPreviewSource = PreviewSources.FirstOrDefault();
        _suppressSwitch = false;

        _runner.RefreshScripts(SelectedPreviewSource?.FullPath ?? srcPath);

        SetReadyTexts();
        PreviewCommand = new ActionCmd(_ => PreviewOrCancel());
        InspectFrameDataCommand = new ActionCmd(_ => ShowFrameDataDebug());
        UILangProvider.CurrentChanged += OnLanguageChanged;
    }

    private void BuildPositionTickLabels(int maxFrame)
    {
        PositionTickLabels.Clear();
        double safeMax = Math.Max(1d, maxFrame);
        for (int i = 0; i <= 4; i++)
            PositionTickLabels.Add(Math.Round(safeMax * i / 4d).ToString(CultureInfo.InvariantCulture));
    }

    private void PreviewOrCancel()
    {
        if (_isDisposed) return;

        if (IsBusy)
        {
            CancelPreview();
            return;
        }

        _ = GeneratePreviewAsync();
    }

    private async Task GeneratePreviewAsync()
    {
        if (_isDisposed) return;

        string? validationError = _runner.Validate();
        if (validationError != null)
        {
            SetStatus(PreviewTextState.Custom, validationError);
            return;
        }

        CancellationTokenSource? previousCts = _previewCts;
        CancellationTokenSource cts = new();
        _previewCts = cts;
        previousCts?.Dispose();
        CancellationToken token = cts.Token;

        try
        {
            _runner.RefreshScripts(SelectedPreviewSource?.FullPath ?? string.Empty);
            IsBusy = true;
            SetReadyState(false);

            SetStatus(PreviewTextState.ExtractingSource);
            FrameServerPreviewResult result = await _runner.RenderAsync(CurrentFrame, SetLogText, token);

            if (result.SourceImage == null || result.EncodedImage == null)
                throw new FileNotFoundException(Lang.PreviewFrameFileMissing);

            SourceImage = result.SourceImage;
            EncodedImage = result.EncodedImage;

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
    private string BuildLogText() =>
        _logSnapshot.Length > 0 || IsBusy ? _logSnapshot : Lang.LogEmpty;

    private void SwitchSource(string newPath)
    {
        CancelPreview();
        IsBusy = false;
        SourceImage = null;
        EncodedImage = null;
        CurrentFrame = 0;
        VideoFilename = Path.GetFileName(newPath);

        try
        {
            _runner.RefreshScripts(newPath);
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
        _runner.KillActiveProcess();
    }

    private void ShowFrameDataDebug()
    {
        StringBuilder sb = new();
        sb.AppendLine(string.Format(CultureInfo.CurrentCulture, Lang.DebugSourceVideo, SelectedPreviewSource?.FullPath ?? Lang.NoneText));
        sb.AppendLine(string.Format(CultureInfo.CurrentCulture, Lang.DebugTotalFrames, TotalFrames));
        sb.AppendLine(string.Format(CultureInfo.CurrentCulture, Lang.DebugMaxPositionSeconds, MaxPositionSeconds));
        sb.AppendLine();
        _runner.AppendDebugInfo(sb);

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
        PreviewTextState.Custom => _statusDetail ?? string.Empty,
        _ => Lang.StatusReady,
    };

    private void UpdatePreviewButtonText() => PreviewButtonText = IsBusy ? Lang["Cancel"] : Lang["Preview"];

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
        });
    }

    public override void Dispose()
    {
        if (_isDisposed) return;

        _isDisposed = true;
        UILangProvider.CurrentChanged -= OnLanguageChanged;
        CancelPreview();
        _runner.Dispose();

        base.Dispose();
        GC.SuppressFinalize(this);
    }
}
