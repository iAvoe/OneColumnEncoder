using OneColumnEncoder.RepartManagement;
using OneColumnEncoder.Validation;
using System.IO;

namespace OneColumnEncoder.ViewModels;

public sealed class RepartConfVM : BaseVM, IClipRangeSelectorDragAware
{
    // Modal navigation, close callback, and plan commit callback
    private readonly ModalNavS _modalNavS;
    private readonly Action _closeAction;
    private readonly Action<RepartPlanM> _applyPlan;

    private readonly RepartDividerPreviewService _dividerPreviewService;

    private RepartPlanM? _analysis;
    private RepartOutputItemVM? _selectedOutput;
    private List<RepartOutputItemVM> _selectedOutputs = [];
    private string _outputNameText = string.Empty;
    private string _startTimeText = "00:00:00.000";
    private string _endTimeText = "00:00:00.000";
    private string _firstFrameText = "0";
    private string _lastFrameText = "0";
    private string _segmentDurationText = "00:00:00.000";
    private string _frameCountText = "0";
    private string _statusText = string.Empty;
    private double _selectionStart;
    private double _selectionEnd = 1d;
    private List<RepartDividerM> _dividers = [];
    private List<RepartSourceM> _initialSources = [];
    private List<RepartDividerM> _initialDividers = [];
    private List<RepartDividerItemVM> _selectedDividers = [];
    private RepartDividerItemVM? _selectedDivider;
    private string _dividerTimestampText = string.Empty;
    private string _dividerFrameText = string.Empty;
    private string _newDividerTimestampText = "00:00:00.000";
    private string _newDividerFrameText = "0";
    private CancellationTokenSource? _dividerPreviewCts;
    private readonly ObservableCollection<RepartPreviewSlotVM> _dividerPreviewFrames = [];
    private bool _suppressDividerPreviewRefresh;
    private bool _isDraggingDivider;
    private long? _dividerPreviewRenderedFrame;
    private IReadOnlyList<RepartDividerPreviewFrame> _renderedPreviewFrames = [];
    private long _dividerPreviewRequestVersion;
    private int _dividerPreviewRefreshPending;

    // Undo/Redo and the history list share one bounded stack of committed states.
    // Records are immutable, so each state is a cheap deep-by-reference list copy.
    // A state is recorded AFTER each committed edit; _editCursor points at the current state.
    private const int MaxUndoDepth = 2048;
    private readonly ObservableCollection<RepartEditHistoryEntryVM> _editHistory = [];
    private int _editCursor = -1;
    private RepartEditHistoryEntryVM? _currentEditHistoryEntry;
    private bool _dragEditPending;
    private RepartDividerKind? _dragDividerKind;
    private long? _dragStartFrame;
    private long? _dragEndFrame;

    // Reentrancy guards: prevent cascading property-change loops during time<->frame sync
    private bool _syncingNewDivider;
    private bool _isBusy;
    private bool _syncingRange;
    private bool _syncingDivider;

    // Timeline editor state (view and active divider tool).
    private RepartTimelineResolution _timelineResolution = RepartTimelineResolution.Empty;
    private long _timelineRevision;
    private RepartDividerKind _currentDividerKind = RepartDividerKind.Split;
    private int _zoomLevel = 1;
    private double _viewStart;

    public RepartConfVM(
        ModalNavS modalNavS,
        Action closeAction,
        Action<RepartPlanM> applyPlan,
        string? ffmpegPath,
        string? ffprobePath)
    {
        _modalNavS = modalNavS;
        _closeAction = closeAction;
        _applyPlan = applyPlan;
        _dividerPreviewService = new RepartDividerPreviewService(ffmpegPath, ffprobePath);

        AddEpisodeCommand = new ActionCmd(_ => AddDivider());
        ApplyCommand = new ActionCmd(_ => ApplyAndClose());
        CancelCommand = new ActionCmd(_ => CancelAndClose());
        RemoveSourceCommand = new ActionCmd(item => RemoveSource(item as RepartSrcItemVM));
        MoveSourceUpCommand = new ActionCmd(item => MoveSource(item as RepartSrcItemVM, -1));
        MoveSourceDownCommand = new ActionCmd(item => MoveSource(item as RepartSrcItemVM, 1));
        SortSourceByTotalFramesCommand = new ActionCmd(_ => SortSourcesByTotalFrames());
        SortSourceByFilenameCommand = new ActionCmd(_ => SortSourcesByFilename());
        RemoveOutputCommand = new ActionCmd(item => RemoveOutput(item as RepartOutputItemVM));
        MoveOutputUpCommand = new ActionCmd(item => MoveOutput(item as RepartOutputItemVM, -1));
        MoveOutputDownCommand = new ActionCmd(item => MoveOutput(item as RepartOutputItemVM, 1));
        SortOutputByTotalFramesCommand = new ActionCmd(_ => SortOutputsByTotalFrames());
        SortOutputByFilenameCommand = new ActionCmd(_ => SortOutputsByFilename());
        DeleteSelectedDividerCommand = new ActionCmd(_ => DeleteSelectedDividers());
        DeleteLeftDividerCommand = new ActionCmd(_ => DeleteAdjacentDivider(-1));
        DeleteRightDividerCommand = new ActionCmd(_ => DeleteAdjacentDivider(1));
        ClearOutputsCommand = new ActionCmd(_ => ClearOutputs());
        UndoEditCommand = new ActionCmd(_ => UndoEdit());
        RedoEditCommand = new ActionCmd(_ => RedoEdit());
        JumpEditHistoryCommand = new ActionCmd(item => JumpToEditHistory(item as RepartEditHistoryEntryVM));

        // Button groups: B3 = 3-button group, B2 = 2-button group
        DividerDeleteButtons = ButtonGroupVM.CreateThreeButton(
            DeleteEpisodeText,
            DeleteLeftDividerText,
            DeleteRightDividerText,
            DeleteSelectedDividerCommand,
            DeleteLeftDividerCommand,
            DeleteRightDividerCommand);
        SourceSortButtons = ButtonGroupVM.CreateTwoButton(
            QueueEditorLangProvider.Current["QueueEditor.SortByTotalFrames"],
            QueueEditorLangProvider.Current["QueueEditor.SortByFilename"],
            SortSourceByTotalFramesCommand,
            SortSourceByFilenameCommand);
        SourceSortButtons.B2_1Icon = SvgIconProvider.GameSort;
        SourceSortButtons.B2_2Icon = SvgIconProvider.GameSort;
        OutputSortButtons = ButtonGroupVM.CreateTwoButton(
            QueueEditorLangProvider.Current["QueueEditor.SortByTotalFrames"],
            QueueEditorLangProvider.Current["QueueEditor.SortByFilename"],
            SortOutputByTotalFramesCommand,
            SortOutputByFilenameCommand);
        OutputSortButtons.B2_1Icon = SvgIconProvider.GameSort;
        OutputSortButtons.B2_2Icon = SvgIconProvider.GameSort;
        UndoRedoButtons = ButtonGroupVM.CreateTwoButton(UndoEditText, RedoEditText, UndoEditCommand, RedoEditCommand);
        UndoRedoButtons.B2_1Icon = SvgIconProvider.GameUndo;
        UndoRedoButtons.B2_2Icon = SvgIconProvider.GameRedo;
        FinishButtons = ButtonGroupVM.CreateTwoButton(CancelText, ApplyText, CancelCommand, ApplyCommand);
        RefreshDraftAvailability();

        UILangProvider.CurrentChanged += OnLanguageChanged;
    }

    public const string WindowTitleText = RepartLangProvider.WindowTitle;

    public static string WindowTitle => WindowTitleText;
    public static string InputSourcesTitle => RepartLangProvider.Current["InputSources"];
    public static string OutputEpisodesText => RepartLangProvider.Current["OutputEpisodes"];
    public static string EditHistoryTitle => RepartLangProvider.Current["EditHistory"];
    public static string ViewZoomTitle => RepartLangProvider.Current["ViewZoom"];
    public static string TimelineControlTitle => RepartLangProvider.Current["TimelineControl"];
    public static string DividerControlTitle => RepartLangProvider.Current["DividerControl"];
    public static string AddNewDividerTitle => RepartLangProvider.Current["AddNewDivider"];
    public static string DividerOpsTitle => RepartLangProvider.Current["ManageDividers"];
    public static string OutputNameLabel => RepartLangProvider.Current["OutputName"];
    public static string StartTimeLabel => RepartLangProvider.Current["StartTime"];
    public static string SegmentDurationLabel => RepartLangProvider.Current["SegmentDuration"];
    public static string EndTimeLabel => RepartLangProvider.Current["EndTime"];
    public static string FirstFrameLabel => RepartLangProvider.Current["FirstFrame"];
    public static string FrameCountLabel => RepartLangProvider.Current["FrameCount"];
    public static string LastFrameLabel => RepartLangProvider.Current["LastFrame"];
    public static string TimeFormatText => RepartLangProvider.TimeFormat;
    public static string FrameFormatText => RepartLangProvider.Current["FrameFormat"];
    public static string AddDividerText => RepartLangProvider.Current["AddDivider"];
    public static string DeleteEpisodeText => RepartLangProvider.Current["DeleteDivider"];
    public static string FrameChangingFiltersWarning => RepartLangProvider.Current["FrameChangingFiltersWarning"];
    public static string ApplyText => RepartLangProvider.Current["Confirm"];
    public static string CancelText => RepartLangProvider.Current["Cancel"];
    public static string DividerTimestampLabel => RepartLangProvider.Current["DividerTimestampLabel"];
    public static string DividerFrameLabel => RepartLangProvider.Current["Frame"];
    public static string DeleteSelectedDividerText => RepartLangProvider.Current["DeleteSelectedDivider"];
    public static string DeleteLeftDividerText => RepartLangProvider.Current["DeleteLeftDivider"];
    public static string DeleteRightDividerText => RepartLangProvider.Current["DeleteRightDivider"];
    public static string ClearDividersText => RepartLangProvider.Current["ClearDividers"];
    public static string UndoEditText => RepartLangProvider.Current["Undo"];
    public static string RedoEditText => RepartLangProvider.Current["Redo"];
    public static string TimelineHintText => RepartLangProvider.Current["TimelineHintDetailed"];
    public static string RemoveSourceText => LangProviderBase.RemoveText;
    public static string MoveUpText => LangProviderBase.MoveUpText;
    public static string MoveDownText => LangProviderBase.MoveDownText;
    public static string ToolSplitText => RepartLangProvider.Current["DividerToolSplit"];
    public static string ToolRippleRightText => RepartLangProvider.Current["DividerToolRippleRight"];
    public static string ToolRippleLeftText => RepartLangProvider.Current["DividerToolRippleLeft"];
    public static string ToolChapterText => RepartLangProvider.Current["DividerToolChapter"];
    public static string MaskedAreaText => RepartLangProvider.Current["MaskedArea"];

    // Labels backed by their own language keys (no duplicates).
    public static string SortFramesShortLabel => RepartLangProvider.Current["SortFramesShort"];
    public static string SortNameShortLabel => RepartLangProvider.Current["SortNameShort"];
    public static string TimelineZoomLabel => RepartLangProvider.Current["TimelineZoom"];
    public static string ClearDividersShortLabel => RepartLangProvider.Current["ClearDividersShort"];

    // Instance property: WPF bindings cannot read static members, and this label
    // sits next to the divider tool buttons in the track editor toolbar.
    public static string DividerTypeLabelText => RepartLangProvider.Current["DividerTypeLabel"];
    public static string TimelineStartText => "00:00:00.000";
    public string TimelineEndText => _analysis == null
        ? "00:00:00.000"
        : EncodingPipeline.FormatTimestamp(TimeSpan.FromSeconds(_analysis.TotalSeconds));
    // The preview strip replaces the old thumbnail size slider: slot sizes follow the
    // fixed weight ramp in RepartPreviewSlotVM and scale with the panel width.
    public static string PreviewHintText => RepartLangProvider.Current["DividerPreviewSelectDivider"];
    public bool HasPreviewContent => SelectedDivider != null && _dividerPreviewFrames.Count > 0;

    // History rows are bound straight to the undo/redo stack, so the list always
    // mirrors what the toolbar buttons walk through.
    public ObservableCollection<RepartEditHistoryEntryVM> EditHistoryEntries => _editHistory;
    public RepartEditHistoryEntryVM? CurrentEditHistoryEntry
    {
        get => _currentEditHistoryEntry;
        private set => SetProperty(ref _currentEditHistoryEntry, value);
    }

    public ObservableCollection<RepartSrcItemVM> Sources { get; } = [];
    public ObservableCollection<RepartOutputItemVM> Outputs { get; } = [];
    public ObservableCollection<RepartDividerItemVM> DividerItems { get; } = [];
    public ObservableCollection<string> AxisLabels { get; } = [];
    public ObservableCollection<RepartPreviewSlotVM> DividerPreviewFrames
    {
        get => _dividerPreviewFrames;
    }
    public ButtonGroupVM DividerDeleteButtons { get; }
    public ButtonGroupVM SourceSortButtons { get; }
    public ButtonGroupVM OutputSortButtons { get; }
    public ButtonGroupVM UndoRedoButtons { get; }
    public ButtonGroupVM FinishButtons { get; }
    public ICommand AddEpisodeCommand { get; }
    public ICommand ApplyCommand { get; }
    public ICommand CancelCommand { get; }
    public ICommand RemoveSourceCommand { get; }
    public ICommand MoveSourceUpCommand { get; }
    public ICommand MoveSourceDownCommand { get; }
    public ICommand SortSourceByTotalFramesCommand { get; }
    public ICommand SortSourceByFilenameCommand { get; }
    public ICommand RemoveOutputCommand { get; }
    public ICommand MoveOutputUpCommand { get; }
    public ICommand MoveOutputDownCommand { get; }
    public ICommand SortOutputByTotalFramesCommand { get; }
    public ICommand SortOutputByFilenameCommand { get; }
    public ICommand DeleteSelectedDividerCommand { get; }
    public ICommand DeleteLeftDividerCommand { get; }
    public ICommand DeleteRightDividerCommand { get; }
    public ICommand ClearOutputsCommand { get; }
    public ICommand UndoEditCommand { get; }
    public ICommand RedoEditCommand { get; }
    public ICommand JumpEditHistoryCommand { get; }

    public bool IsBusy
    {
        get => _isBusy;
        private set
        {
            if (SetProperty(ref _isBusy, value))
            {
                OnPropertyChanged(nameof(CanEdit));
                OnPropertyChanged(nameof(CanApply));
            }
        }
    }

    public bool CanEdit => !IsBusy && _analysis != null;
    public bool CanApply => CanEdit && Outputs.Count > 0;
    public bool CanRemoveSource => CanEdit && Sources.Count > 1;
    public bool CanRemoveOutput => CanEdit && Outputs.Count > 1;
    public bool CanAddEpisode => CanEdit && _analysis is { TotalFrames: > 1 };
    public long TotalFrames => _analysis?.TotalFrames ?? 0;
    public double FrameRate => _analysis?.FrameRate ?? 0d;
    public long TimelineRevision => _timelineRevision;
    public IReadOnlyList<RepartResolvedDividerM> ResolvedDividers => _timelineResolution.Dividers;
    public IReadOnlyList<RepartMaskRangeM> MaskRanges => _timelineResolution.MaskRanges;
    public IReadOnlyList<RepartFrameRangeM> OutputRanges => _timelineResolution.OutputRanges;
    public RepartDividerKind CurrentDividerKind
    {
        get => _currentDividerKind;
        set
        {
            if (!Enum.IsDefined(value) || !SetProperty(ref _currentDividerKind, value)) return;
            OnPropertyChanged(nameof(CurrentDividerKindSymbol));
        }
    }
    public string CurrentDividerKindSymbol => CurrentDividerKind switch
    {
        RepartDividerKind.RippleRightDelete => RepartLangProvider.DividerToolRippleRightShort,
        RepartDividerKind.RippleLeftDelete => RepartLangProvider.DividerToolRippleLeftShort,
        RepartDividerKind.Chapter => RepartLangProvider.DividerToolChapterShort,
        _ => RepartLangProvider.DividerToolSplitShort
    };
    public int ZoomLevel
    {
        get => _zoomLevel;
        set
        {
            int clamped = Math.Max(1, Math.Min(20, value));
            int oldZoom = _zoomLevel;
            if (!SetProperty(ref _zoomLevel, clamped)) return;

            if (_analysis != null && TotalFrames > 0)
            {
                double oldWidth = 1d / oldZoom;
                double newWidth = 1d / clamped;
                double anchorRatio = 0.5d;
                if (SelectedDivider != null)
                {
                    double anchor = (SelectedDivider.Frame + 1d) / TotalFrames;
                    if (anchor >= _viewStart && anchor <= _viewStart + oldWidth)
                        anchorRatio = (anchor - _viewStart) / oldWidth;
                }

                double absoluteAnchor = _viewStart + anchorRatio * oldWidth;
                _viewStart = Clamp(absoluteAnchor - anchorRatio * newWidth, 0d, Math.Max(0d, 1d - newWidth));
                OnPropertyChanged(nameof(ViewStart));
            }

            OnPropertyChanged(nameof(ViewWidth));
            OnPropertyChanged(nameof(ZoomLevelText));
        }
    }
    public double ViewStart
    {
        get => _viewStart;
        set
        {
            double clamped = Clamp(value, 0d, Math.Max(0d, 1d - ViewWidth));
            if (SetProperty(ref _viewStart, clamped))
                OnPropertyChanged(nameof(ViewEnd));
        }
    }
    public double ViewWidth => 1d / Math.Max(1, _zoomLevel);
    public double ViewEnd => _viewStart + ViewWidth;
    public string ZoomLevelText => $"×{_zoomLevel}";
    public bool CanDeleteSelectedDivider => CanEdit && _selectedDividers.Any(item => !item.IsLocked);
    public bool CanDeleteLeftDivider => CanEdit && SelectedDivider != null
        && _dividers.Any(divider => divider.Frame < SelectedDivider.Frame && !divider.IsLocked);
    public bool CanDeleteRightDivider => CanEdit && SelectedDivider != null
        && _dividers.Any(divider => divider.Frame > SelectedDivider.Frame && !divider.IsLocked);
    public bool CanNudgeDivider => CanEdit && SelectedDivider is { IsLocked: false };
    public bool CanClearOutputs => CanEdit && _dividers.Count > 0;
    public bool CanUndo => _editCursor > 0;
    public bool CanRedo => _editCursor < _editHistory.Count - 1;
    public string SummaryText => _analysis == null
        ? string.Empty
        : string.Format(
            RepartLangProvider.Current["SourceSummary"],
            _analysis.Sources.Count,
            _analysis.TotalFrames,
            _analysis.FrameRateNumerator,
            _analysis.FrameRateDenominator,
            EncodingPipeline.FormatTimestamp(TimeSpan.FromSeconds(_analysis.TotalSeconds)));

    public string StatusText
    {
        get => _statusText;
        private set => SetProperty(ref _statusText, value);
    }

    // Output/Divider selection are mutually exclusive: selecting an output deselects all dividers,
    // and selecting a divider deselects all outputs (via SelectDividerForInteraction).
    public RepartOutputItemVM? SelectedOutput
    {
        get => _selectedOutput;
        set
        {
            if (!SetProperty(ref _selectedOutput, value)) return;
            if (value != null)
            {
                SelectOnlyDivider(null);
                LoadDraft(value.Model);
            }
            else if (SelectedDivider == null)
            {
                SetDraft(NewEpisodeName(), 0, 0);
            }
            RefreshDraftAvailability();
        }
    }

    public RepartDividerItemVM? SelectedDivider
    {
        get => _selectedDivider;
        private set
        {
            if (!SetProperty(ref _selectedDivider, value)) return;
            SetDividerTexts(value?.Model.Frame);
            if (value != null)
            {
                SetNewDividerFrame(value.Frame);
                SetNewDividerTimestamp(value.Frame);
            }
            RefreshDividerAvailability();
            OnPropertyChanged(nameof(HasPreviewContent));
            if (!_suppressDividerPreviewRefresh)
                RefreshDividerPreview();
        }
    }

    public string DividerTimestampText
    {
        get => _dividerTimestampText;
        set
        {
            if (!SetProperty(ref _dividerTimestampText, value) || _syncingDivider) return;
            if (_analysis == null || SelectedDivider == null) return;
            try
            {
                MoveSelectedDivider(EncodingPipeline.TimestampToLastFrame(value, _analysis.FrameRate));
            }
            catch { }
        }
    }

    public string DividerFrameText
    {
        get => _dividerFrameText;
        set
        {
            if (!SetProperty(ref _dividerFrameText, value) || _syncingDivider) return;
            if (long.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out long frame))
                MoveSelectedDivider(frame);
        }
    }

    public string NewDividerTimestampText
    {
        get => _newDividerTimestampText;
        set
        {
            if (!SetProperty(ref _newDividerTimestampText, value) || _syncingNewDivider || _analysis == null) return;
            try
            {
                SetNewDividerFrame(EncodingPipeline.TimestampToLastFrame(value, _analysis.FrameRate));
            }
            catch { }
        }
    }

    public string NewDividerFrameText
    {
        get => _newDividerFrameText;
        set
        {
            if (!SetProperty(ref _newDividerFrameText, value) || _syncingNewDivider || _analysis == null) return;
            if (!long.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out long frame)) return;
            SetNewDividerTimestamp(frame);
        }
    }

    public string OutputNameText
    {
        get => _outputNameText;
        set
        {
            if (SetProperty(ref _outputNameText, value))
                RefreshDraftAvailability();
        }
    }

    // Bidirectional sync group: time <-> frame <-> selection.
    // _syncingRange prevents infinite loops.
    public string StartTimeText
    {
        get => _startTimeText;
        set
        {
            if (!SetProperty(ref _startTimeText, value) || _syncingRange) return;
            SyncFramesFromTimes();
            RefreshDraftAvailability();
        }
    }

    public string SegmentDurationText
    {
        get => _segmentDurationText;
        private set => SetProperty(ref _segmentDurationText, value);
    }

    public string EndTimeText
    {
        get => _endTimeText;
        set
        {
            if (!SetProperty(ref _endTimeText, value) || _syncingRange) return;
            SyncFramesFromTimes();
            RefreshDraftAvailability();
        }
    }

    public string FirstFrameText
    {
        get => _firstFrameText;
        set
        {
            if (!SetProperty(ref _firstFrameText, value) || _syncingRange) return;
            SyncTimesFromFrames();
            RefreshDraftAvailability();
        }
    }

    public string FrameCountText
    {
        get => _frameCountText;
        private set => SetProperty(ref _frameCountText, value);
    }

    public string LastFrameText
    {
        get => _lastFrameText;
        set
        {
            if (!SetProperty(ref _lastFrameText, value) || _syncingRange) return;
            SyncTimesFromFrames();
            RefreshDraftAvailability();
        }
    }

    public double SelectionStart
    {
        get => _selectionStart;
        set
        {
            if (!SetProperty(ref _selectionStart, value) || _syncingRange) return;
            SyncDraftFromSelection();
        }
    }

    public double SelectionEnd
    {
        get => _selectionEnd;
        set
        {
            if (!SetProperty(ref _selectionEnd, value) || _syncingRange) return;
            SyncDraftFromSelection();
        }
    }

    // Entry point: bootstrap VM from a RepartPlanM. Stale sources are fatal (plan references changed files).
    public Task InitializeAsync(RepartPlanM? currentPlan)
    {
        if (currentPlan == null)
        {
            ShowError(RepartLangProvider.Current.SourceRequired);
            _closeAction();
            return Task.CompletedTask;
        }

        // Stale source check: if any source file has changed since plan creation, abort
        if (currentPlan.Sources.Any(source => !source.MatchesCurrentFile()))
        {
            OpenWarnModalCmd cmd = new(
                _modalNavS,
                WindowTitleText,
                RepartLangProvider.Current["StalePlanSourceChanged"]);
            cmd.Execute(null);
            _closeAction();
            return Task.CompletedTask;
        }

        _analysis = currentPlan.Clone();
        LoadSources();
        BuildAxisLabels();
        _dividers = GetPlanDividers(currentPlan);
        _initialSources = [.. _analysis.Sources];
        _initialDividers = [.. _dividers];
        _zoomLevel = 1;
        _viewStart = 0d;

        // Plans with ripple/chapter lines must derive outputs from the new
        // semantics even if they already carry output segments.
        bool rebuildOutputs = currentPlan.Outputs.Count == 0
            || currentPlan.Dividers.Any(divider => divider.Kind != RepartDividerKind.Split);
        List<RepartOutputSegmentM> initialOutputs = rebuildOutputs
            ? BuildDividerOutputs(forceRebuild: true)
            : [.. currentPlan.Outputs];
        _analysis.Outputs.Clear();
        _analysis.Outputs.AddRange(initialOutputs);
        ReplaceOutputs(initialOutputs);
        ResetEditHistory();
        StatusText = RepartLangProvider.Current["Ready"];
        PrepareNextDraft();
        SetSuggestedNewDividerTexts();
        RefreshAnalysisProperties();

        return Task.CompletedTask;
    }

    public void SetSelectedOutputs(IEnumerable<RepartOutputItemVM> items)
    {
        _selectedOutputs = [.. items.OrderBy(item => item.Model.FirstFrame)];
        foreach (RepartOutputItemVM output in Outputs)
            output.IsSelected = _selectedOutputs.Contains(output);
        SelectedOutput = _selectedOutputs.LastOrDefault();
    }

    private void RemoveSource(RepartSrcItemVM? item)
    {
        if (!CanRemoveSource || item == null) return;
        ApplySourceOrder(
            Sources.Where(source => !ReferenceEquals(source, item)),
            RepartEditOperation.RemoveSource);
    }

    private void MoveSource(RepartSrcItemVM? item, int offset)
    {
        if (item == null) return;
        int oldIndex = Sources.IndexOf(item);
        int newIndex = oldIndex + offset;
        if (oldIndex < 0 || newIndex < 0 || newIndex >= Sources.Count) return;

        List<RepartSrcItemVM> ordered = [.. Sources];
        (ordered[oldIndex], ordered[newIndex]) = (ordered[newIndex], ordered[oldIndex]);
        ApplySourceOrder(ordered, RepartEditOperation.MoveSource);
    }

    private void SortSourcesByTotalFrames()
    {
        if (Sources.Count < 2) return;
        bool ascending = !IsAscending(Sources, source => source.FrameCount, Comparer<long>.Default);
        ApplySourceOrder(ascending
            ? Sources.OrderBy(source => source.FrameCount)
            : Sources.OrderByDescending(source => source.FrameCount),
            RepartEditOperation.SortSource);
    }

    private void SortSourcesByFilename()
    {
        if (Sources.Count < 2) return;
        bool ascending = !IsAscending(Sources, source => source.Name, NaturalFileNameComparer.Instance);
        ApplySourceOrder(ascending
            ? Sources.OrderBy(source => source.Name, NaturalFileNameComparer.Instance)
            : Sources.OrderByDescending(source => source.Name, NaturalFileNameComparer.Instance),
            RepartEditOperation.SortSource);
    }

    private void RemoveOutput(RepartOutputItemVM? item)
    {
        if (!CanRemoveOutput || item == null || !Outputs.Remove(item)) return;
        item.Dispose();
        SelectedOutput = null;
        RefreshQueueItemStates();
    }

    private void MoveOutput(RepartOutputItemVM? item, int offset)
    {
        if (item == null) return;
        int oldIndex = Outputs.IndexOf(item);
        int newIndex = oldIndex + offset;
        if (oldIndex < 0 || newIndex < 0 || newIndex >= Outputs.Count) return;
        Outputs.Move(oldIndex, newIndex);
        RefreshQueueItemStates();
    }

    private void SortOutputsByTotalFrames()
    {
        if (Outputs.Count < 2) return;
        bool ascending = !IsAscending(Outputs, output => output.Model.FrameCount, Comparer<long>.Default);
        ApplyOutputOrder(ascending
            ? Outputs.OrderBy(output => output.Model.FrameCount)
            : Outputs.OrderByDescending(output => output.Model.FrameCount));
    }

    private void SortOutputsByFilename()
    {
        if (Outputs.Count < 2) return;
        bool ascending = !IsAscending(Outputs, output => output.Name, NaturalFileNameComparer.Instance);
        ApplyOutputOrder(ascending
            ? Outputs.OrderBy(output => output.Name, NaturalFileNameComparer.Instance)
            : Outputs.OrderByDescending(output => output.Name, NaturalFileNameComparer.Instance));
    }

    private void ApplyOutputOrder(IEnumerable<RepartOutputItemVM> orderedItems)
    {
        RepartOutputItemVM[] ordered = [.. orderedItems];
        for (int i = 0; i < ordered.Length; i++)
        {
            int currentIndex = Outputs.IndexOf(ordered[i]);
            if (currentIndex != i) Outputs.Move(currentIndex, i);
        }
        RefreshQueueItemStates();
    }

    private void ApplySourceOrder(
        IEnumerable<RepartSrcItemVM> orderedItems,
        RepartEditOperation operation = RepartEditOperation.MoveSource)
    {
        if (_analysis == null) return;
        RepartSourceM[] sourceModels = [.. orderedItems
            .Select(item => _analysis.Sources.FirstOrDefault(source =>
                string.Equals(source.FilePath, item.FilePath, StringComparison.OrdinalIgnoreCase)))
            .Where(source => source != null)
            .Select(source => source!)];
        if (sourceModels.Length == 0) return;
        if (sourceModels.SequenceEqual(_analysis.Sources)) return;

        List<RepartSourceM> previousSources = [.. _analysis.Sources];
        List<RepartSourceM> updatedSources = RepartTimelineRules.RebuildSourceRanges(sourceModels);
        long totalFrames = updatedSources.Count == 0
            ? 0
            : updatedSources[^1].LastFrame + 1;
        List<RepartDividerM> updatedDividers = RepartTimelineRules.RemapDividersForSourceOrder(
            previousSources,
            updatedSources,
            _dividers);

        _analysis = ClonePlan(_analysis, updatedSources, _analysis.Outputs, updatedDividers, totalFrames);
        _dividers = updatedDividers;
        LoadSources();
        BuildAxisLabels();
        ReplaceOutputs(BuildDividerOutputs());
        OnPropertyChanged(nameof(CanRemoveSource));
        OnPropertyChanged(nameof(SummaryText));
        OnPropertyChanged(nameof(TimelineEndText));
        RefreshAnalysisProperties();
        PushEditState(operation);
    }

    private void RefreshQueueItemStates()
    {
        for (int i = 0; i < Sources.Count; i++)
        {
            Sources[i].CanMoveUp = CanEdit && i > 0;
            Sources[i].CanMoveDown = CanEdit && i < Sources.Count - 1;
            Sources[i].CanRemove = CanRemoveSource;
        }

        for (int i = 0; i < Outputs.Count; i++)
        {
            Outputs[i].CanMoveUp = CanEdit && i > 0;
            Outputs[i].CanMoveDown = CanEdit && i < Outputs.Count - 1;
            Outputs[i].CanRemove = CanRemoveOutput;
        }

        bool canSort = CanEdit && Sources.Count > 1;
        SourceSortButtons.B2_1IsEnabled = canSort;
        SourceSortButtons.B2_2IsEnabled = canSort;
        canSort = CanEdit && Outputs.Count > 1;
        OutputSortButtons.B2_1IsEnabled = canSort;
        OutputSortButtons.B2_2IsEnabled = canSort;
        OnPropertyChanged(nameof(CanRemoveSource));
        OnPropertyChanged(nameof(CanRemoveOutput));
        OnPropertyChanged(nameof(CanApply));
    }

    private static RepartPlanM ClonePlan(
        RepartPlanM source,
        IEnumerable<RepartSourceM> sources,
        IEnumerable<RepartOutputSegmentM> outputs,
        IEnumerable<RepartDividerM> dividers,
        long totalFrames) => new()
        {
            PlanId = source.PlanId,
            FfprobePath = source.FfprobePath,
            ReferenceRawJson = source.ReferenceRawJson,
            FormatSignature = source.FormatSignature,
            FrameRateNumerator = source.FrameRateNumerator,
            FrameRateDenominator = source.FrameRateDenominator,
            TotalFrames = totalFrames,
            IsSingleVideoImport = source.IsSingleVideoImport,
            Sources = [.. sources],
            Outputs = [.. outputs],
            Dividers = [.. dividers]
        };

    private static bool IsAscending<TItem, TKey>(
        IReadOnlyList<TItem> items,
        Func<TItem, TKey> keySelector,
        IComparer<TKey> comparer)
    {
        for (int i = 1; i < items.Count; i++)
        {
            if (comparer.Compare(keySelector(items[i - 1]), keySelector(items[i])) > 0)
                return false;
        }
        return true;
    }

    public void SetDraggingSelection(bool isDraggingSelection)
    {
        _isDraggingDivider = isDraggingSelection;
        _suppressDividerPreviewRefresh = isDraggingSelection;
        if (isDraggingSelection)
        {
            _dragEditPending = false;
            _dragDividerKind = null;
            _dragStartFrame = null;
            _dragEndFrame = null;
        }
        else if (_dragEditPending)
        {
            // Commit the coalesced drag as a single history entry at gesture end.
            PushEditState(
                RepartEditOperation.Move,
                _dragDividerKind,
                frame: _dragEndFrame,
                previousFrame: _dragStartFrame);
        }
    }

    public void SelectDividerForInteraction(RepartDividerItemVM? item)
    {
        if (item == null) return;
        SelectOnlyDivider(item.Model.Id);
        SelectedOutput = null;
        EnsureDividerPreviewUpToDate();
    }

    public void EnsureDividerPreviewUpToDate()
    {
        if (_isDraggingDivider) return;
        if (_analysis == null || SelectedDivider == null) return;
        if (_dividerPreviewCts != null) return;

        if (DividerPreviewFrames.Count == 0 || _dividerPreviewRenderedFrame != SelectedDivider.Frame)
            RefreshDividerPreview();
    }

    // Convert normalized 0..1 position to frame number. -1 offset because dividers cannot be placed at the very last frame.
    public void MoveDividerToPosition(RepartDividerItemVM? item, double position)
    {
        if (item == null || _analysis == null || _analysis.TotalFrames < 2) return;
        double clampedPosition = Clamp(position, 0d, 1d);
        long frame = (long)Math.Ceiling(clampedPosition * _analysis.TotalFrames) - 1;
        MoveDivider(item.Model.Id, frame);
    }

    // Convert normalized 0..1 position to frame number for new divider.
    // Clamped to [0, TotalFrames-2] because last valid divider is one frame before end.
    public void AddDividerAtPosition(double position)
    {
        if (_analysis == null || !CanAddEpisode) return;

        double clampedPosition = Clamp(position, 0d, 1d);
        long frame = (long)Math.Ceiling(clampedPosition * _analysis.TotalFrames) - 1;
        frame = Math.Min(_analysis.TotalFrames - 2, Math.Max(0, frame));

        SetNewDividerFrame(frame);
        SetNewDividerTimestamp(frame);
        AddDivider();
    }

    // Get dividers from plan, or synthesize from output boundaries (legacy compat path).
    // Filters out dividers at last frame (meaningless for empty trailing segment).
    private static List<RepartDividerM> GetPlanDividers(RepartPlanM plan)
    {
        if (plan.Dividers.Count > 0)
            return [.. plan.Dividers.OrderBy(divider => divider.Frame)];

        return [.. plan.Outputs
            .Select(output => new RepartDividerM(Guid.NewGuid(), output.LastFrame, false))
            .Where(divider => divider.Frame >= 0 && divider.Frame < plan.TotalFrames - 1)
            .OrderBy(divider => divider.Frame)];
    }

    private void LoadSources()
    {
        Sources.Clear();
        if (_analysis == null) return;
        for (int i = 0; i < _analysis.Sources.Count; i++)
        {
            RepartSourceM source = _analysis.Sources[i];
            Sources.Add(new RepartSrcItemVM(
                source.FilePath,
                source.FirstFrame,
                source.LastFrame));
        }
    }

    // Add a divider at the suggested position. Deduplication: select existing if frame matches.
    private void AddDivider()
    {
        if (_analysis == null || !CanAddEpisode) return;

        if (!TryGetNewDividerFrame(out long nextDivider))
        {
            ShowError(RepartLangProvider.Current["InvalidRange"]);
            return;
        }
        // Deduplication: if a divider already exists at this frame, select it instead of adding a duplicate
        if (_dividers.Any(divider => divider.Frame == nextDivider))
        {
            SelectOnlyDivider(_dividers.First(divider => divider.Frame == nextDivider).Id);
            return;
        }

        // Suppress preview refresh during batch update (ReplaceOutputs -> RefreshTimeline would fire redundant render)
        _suppressDividerPreviewRefresh = true;
        try
        {
            _dividers = [.. _dividers
                .Append(new RepartDividerM(Guid.NewGuid(), nextDivider, false, CurrentDividerKind))
                .OrderBy(divider => divider.Frame)
                .ThenBy(divider => divider.Id)];
            ReplaceOutputs(BuildDividerOutputs());
            SetSuggestedNewDividerTexts();
            SelectOnlyDivider(_dividers.First(divider => divider.Frame == nextDivider).Id);
            RefreshDividerAvailability();
        }
        finally
        {
            _suppressDividerPreviewRefresh = false;
        }

        PushEditState(RepartEditOperation.Insert, CurrentDividerKind, frame: nextDivider);
        RefreshDividerPreview();
    }

    /// <summary>
    /// Commits the toolbar frame/timestamp input by moving the selected divider.
    /// Enter in either input invokes this; plain input changes do not move lines.
    /// </summary>
    public void CommitDividerInput()
    {
        if (SelectedDivider is not { IsLocked: false }) return;
        if (!TryGetNewDividerFrame(out long frame)) return;
        MoveSelectedDivider(frame);
    }

    // Select a single divider by ID. _selectedDividers (plural) holds batch operations set,
    // SelectedDivider (singular) holds the "primary" for text display.
    private void SelectOnlyDivider(Guid? id)
    {
        foreach (RepartDividerItemVM item in DividerItems)
            item.IsSelected = id.HasValue && item.Model.Id == id.Value;

        _selectedDividers = [.. DividerItems.Where(item => item.IsSelected)];
        SelectedDivider = _selectedDividers.LastOrDefault();
        if (SelectedDivider == null)
            SetSuggestedNewDividerTexts();
    }

    private void DeleteSelectedDividers()
    {
        if (!CanEdit) return;
        HashSet<Guid> ids = [.. _selectedDividers
            .Where(item => !item.IsLocked)
            .Select(item => item.Model.Id)];
        if (ids.Count == 0) return;
        List<RepartDividerM> removed = [.. _dividers.Where(divider => ids.Contains(divider.Id))];
        _suppressDividerPreviewRefresh = true;
        try
        {
            _dividers = [.. _dividers.Where(divider => !ids.Contains(divider.Id))];
            ReplaceOutputs(BuildDividerOutputs());
            SetSuggestedNewDividerTexts();
            SelectOnlyDivider(null);
            RefreshDividerAvailability();
        }
        finally
        {
            _suppressDividerPreviewRefresh = false;
        }
        PushEditState(
            RepartEditOperation.Delete,
            removed.Count == 1 ? removed[0].Kind : null,
            frame: removed.Count == 1 ? removed[0].Frame : null,
            affectedCount: removed.Count);
        RefreshDividerPreview();
    }

    // Delete every unlocked divider on the requested side of the selected divider,
    // keeping the selected one as the anchor boundary.
    private void DeleteAdjacentDivider(int direction)
    {
        if (SelectedDivider == null) return;
        long anchorFrame = SelectedDivider.Frame;
        Guid anchorId = SelectedDivider.Model.Id;
        HashSet<Guid> ids = [.. _dividers
            .Where(divider => !divider.IsLocked
                && (direction < 0 ? divider.Frame < anchorFrame : divider.Frame > anchorFrame))
            .Select(divider => divider.Id)];
        if (ids.Count == 0) return;
        List<RepartDividerM> removed = [.. _dividers.Where(divider => ids.Contains(divider.Id))];
        _suppressDividerPreviewRefresh = true;
        try
        {
            _dividers = [.. _dividers.Where(divider => !ids.Contains(divider.Id))];
            ReplaceOutputs(BuildDividerOutputs());
            SetSuggestedNewDividerTexts();
            SelectOnlyDivider(anchorId);
            RefreshDividerAvailability();
        }
        finally
        {
            _suppressDividerPreviewRefresh = false;
        }
        PushEditState(
            direction < 0 ? RepartEditOperation.DeleteLeft : RepartEditOperation.DeleteRight,
            removed.Count == 1 ? removed[0].Kind : null,
            frame: removed.Count == 1 ? removed[0].Frame : null,
            affectedCount: removed.Count);
        EnsureDividerPreviewUpToDate();
    }

    // Line-kind edits for the selected divider. A kind that the line already
    // has is reported as unavailable so the caller can disable it.
    public bool CanChangeSelectedDividerKind(RepartDividerKind kind) =>
        CanEdit && SelectedDivider is { IsLocked: false } divider && divider.Kind != kind;

    public void ChangeSelectedDividerKind(RepartDividerKind kind)
    {
        if (_analysis == null || SelectedDivider is not { IsLocked: false } selected) return;
        if (!Enum.IsDefined(kind) || selected.Kind == kind) return;

        int index = _dividers.FindIndex(divider => divider.Id == selected.Model.Id);
        if (index < 0 || _dividers[index].IsLocked) return;

        RepartDividerKind previousKind = _dividers[index].Kind;
        _suppressDividerPreviewRefresh = true;
        try
        {
            _dividers[index] = _dividers[index] with { Kind = kind };
            ReplaceOutputs(BuildDividerOutputs());
            RefreshDividerAvailability();
        }
        finally
        {
            _suppressDividerPreviewRefresh = false;
        }

        // The line keeps its frame, so the rendered preview window is unchanged:
        // no preview refresh here, only the undo snapshot.
        PushEditState(RepartEditOperation.ChangeKind, kind, previousKind, frame: selected.Frame);
    }

    private void MoveSelectedDivider(long requestedFrame)
    {
        if (SelectedDivider is not { IsLocked: false } selected) return;
        MoveDivider(selected.Model.Id, requestedFrame);
    }

    // Move a divider to requested frame, clamped to [prev+1, next-1] to prevent overlap.
    // Domain invariant: dividers cannot touch the timeline edges (TotalFrames-2 is max).
    private void MoveDivider(Guid id, long requestedFrame)
    {
        if (_analysis == null) return;
        int index = _dividers.FindIndex(divider => divider.Id == id);
        if (index < 0 || _dividers[index].IsLocked) return;

        RepartDividerM selected = _dividers[index];
        long minimum = index == 0 ? 0 : _dividers[index - 1].Frame + 1;
        long maximum = index == _dividers.Count - 1
            ? _analysis.TotalFrames - 2  // Last valid divider is one frame before end
            : _dividers[index + 1].Frame - 1;
        long frame = Math.Max(minimum, Math.Min(maximum, requestedFrame));
        if (frame == selected.Frame) return;

        long previousFrame = selected.Frame;
        RepartDividerM updated = selected with { Frame = frame };
        _dividers[index] = updated;
        _dividers = [.. _dividers.OrderBy(divider => divider.Frame)];
        ReplaceOutputs(BuildDividerOutputs(), refreshTimeline: false);
        RefreshDividerItem(updated);
        SetDividerTexts(updated.Frame);
        SetSuggestedNewDividerTexts();
        SelectOnlyDivider(updated.Id);

        // Record the post-move state. A drag gesture is coalesced into a single
        // entry committed when the drag ends; text-edit moves push per commit.
        if (_isDraggingDivider)
        {
            _dragEditPending = true;
            _dragDividerKind = updated.Kind;
            _dragStartFrame ??= previousFrame;
            _dragEndFrame = frame;
        }
        else
            PushEditState(RepartEditOperation.Move, updated.Kind, frame: frame, previousFrame: previousFrame);

        RequestDividerPreviewRefresh();
    }

    private void RequestDividerPreviewRefresh()
    {
        if (_isDraggingDivider || SelectedDivider == null) return;
        RefreshDividerPreview();
    }

    private bool TryGetNewDividerFrame(out long frame)
    {
        frame = 0;
        if (_analysis == null
            || !long.TryParse(NewDividerFrameText, NumberStyles.Integer, CultureInfo.InvariantCulture, out long parsed)
            || parsed < 0
            || parsed >= _analysis.TotalFrames - 1)
        {
            return false;
        }

        frame = parsed;
        return true;
    }

    private bool TryGetSuggestedNewDividerFrame(out long frame)
    {
        frame = 0;
        if (_analysis == null) return false;

        long lastDividerFrame = _dividers.Count == 0 ? -1 : _dividers.Max(divider => divider.Frame);
        long remainingFrames = _analysis.TotalFrames - lastDividerFrame - 1;
        if (remainingFrames < 2) return false;

        frame = lastDividerFrame + (remainingFrames / 2);
        return frame >= 0 && frame < _analysis.TotalFrames - 1;
    }

    private void SetSuggestedNewDividerTexts()
    {
        // The toolbar inputs double as the selected-line position display.
        if (SelectedDivider != null)
        {
            SetNewDividerFrame(SelectedDivider.Frame);
            SetNewDividerTimestamp(SelectedDivider.Frame);
            return;
        }

        if (!TryGetSuggestedNewDividerFrame(out long frame))
        {
            SetNewDividerTexts(string.Empty, string.Empty);
            return;
        }
        SetNewDividerFrame(frame);
        SetNewDividerTimestamp(frame);
    }

    private void SetNewDividerTexts(string frameText, string timestampText)
    {
        _syncingNewDivider = true;
        _newDividerFrameText = frameText;
        _newDividerTimestampText = timestampText;
        OnPropertyChanged(nameof(NewDividerFrameText));
        OnPropertyChanged(nameof(NewDividerTimestampText));
        _syncingNewDivider = false;
    }

    private void SetNewDividerFrame(long frame)
    {
        _syncingNewDivider = true;
        _newDividerFrameText = frame.ToString(CultureInfo.InvariantCulture);
        OnPropertyChanged(nameof(NewDividerFrameText));
        _syncingNewDivider = false;
    }

    private void SetNewDividerTimestamp(long frame)
    {
        if (_analysis == null) return;
        _syncingNewDivider = true;
        _newDividerTimestampText = EncodingPipeline.FormatTimestamp(
            TimeSpan.FromSeconds((double)(frame + 1) / _analysis.FrameRate));
        OnPropertyChanged(nameof(NewDividerTimestampText));
        _syncingNewDivider = false;
    }

    private void SetDividerTexts(long? frame)
    {
        _syncingDivider = true;
        if (frame is null || _analysis == null)
        {
            _dividerFrameText = string.Empty;
            _dividerTimestampText = string.Empty;
        }
        else
        {
            _dividerFrameText = frame.Value.ToString(CultureInfo.InvariantCulture);
            _dividerTimestampText = EncodingPipeline.FormatTimestamp(
                TimeSpan.FromSeconds((double)(frame.Value + 1) / _analysis.FrameRate));
        }
        OnPropertyChanged(nameof(DividerFrameText));
        OnPropertyChanged(nameof(DividerTimestampText));
        _syncingDivider = false;
    }

    private void ClearOutputs()
    {
        if (!CanEdit || _dividers.Count == 0) return;
        int clearedCount = _dividers.Count;
        _suppressDividerPreviewRefresh = true;
        try
        {
            _dividers = [];
            ReplaceOutputs(BuildDividerOutputs());
            SetSuggestedNewDividerTexts();
            SelectOnlyDivider(null);
        }
        finally
        {
            _suppressDividerPreviewRefresh = false;
        }
        PushEditState(RepartEditOperation.Clear, affectedCount: clearedCount);
        RefreshDividerPreview();
    }

    // Seed history with the initial plan state so undo can never exceed the baseline.
    private void ResetEditHistory()
    {
        _editHistory.Clear();
        _editHistory.Add(new RepartEditHistoryEntryVM(
            RepartEditOperation.Baseline,
            _analysis == null ? [] : [.. _analysis.Sources],
            [.. _dividers]));
        _editCursor = 0;
        RefreshHistoryEntryStates();
    }

    // Record the current state after a committed edit, together with the short
    // description the history list shows. Truncates any redo tail, then bounds
    // history depth to MaxUndoDepth by dropping the oldest state.
    private void PushEditState(
        RepartEditOperation operation,
        RepartDividerKind? kind = null,
        RepartDividerKind? previousKind = null,
        long? frame = null,
        long? previousFrame = null,
        int affectedCount = 1)
    {
        for (int index = _editHistory.Count - 1; index > _editCursor; index--)
            _editHistory.RemoveAt(index);

        _editHistory.Add(new RepartEditHistoryEntryVM(
            operation,
            _analysis == null ? [] : [.. _analysis.Sources],
            [.. _dividers],
            kind,
            previousKind,
            frame,
            previousFrame,
            affectedCount));

        while (_editHistory.Count > MaxUndoDepth)
            _editHistory.RemoveAt(0);

        _editCursor = _editHistory.Count - 1;
        RefreshHistoryEntryStates();
    }

    private void UndoEdit()
    {
        if (!CanUndo) return;
        _editCursor--;
        ApplyHistoryEntry(_editHistory[_editCursor]);
    }

    private void RedoEdit()
    {
        if (!CanRedo) return;
        _editCursor++;
        ApplyHistoryEntry(_editHistory[_editCursor]);
    }

    // Jump straight to a listed state. The list and the undo/redo stack are the
    // same store, so the cursor simply moves to the clicked row's index.
    private void JumpToEditHistory(RepartEditHistoryEntryVM? entry)
    {
        if (entry == null || !CanEdit) return;
        int index = _editHistory.IndexOf(entry);
        if (index < 0 || index == _editCursor) return;

        _editCursor = index;
        ApplyHistoryEntry(entry);
    }

    // Keep the list's current/future marks in step with the cursor.
    private void RefreshHistoryEntryStates()
    {
        for (int index = 0; index < _editHistory.Count; index++)
        {
            RepartEditHistoryEntryVM entry = _editHistory[index];
            entry.IsCurrent = index == _editCursor;
            entry.IsFuture = index > _editCursor;
        }

        CurrentEditHistoryEntry = _editCursor >= 0 && _editCursor < _editHistory.Count
            ? _editHistory[_editCursor]
            : null;
        OnPropertyChanged(nameof(CanUndo));
        OnPropertyChanged(nameof(CanRedo));
        // ButtonGroupVM does not auto-bind enable states, so push them here.
        UndoRedoButtons.B2_1IsEnabled = CanUndo;
        UndoRedoButtons.B2_2IsEnabled = CanRedo;
    }

    // Restore a saved source/divider state: rebuild outputs/timeline without
    // carrying selection. Undo/redo should not change the active selection.
    private void ApplyHistoryEntry(RepartEditHistoryEntryVM entry)
    {
        _suppressDividerPreviewRefresh = true;
        try
        {
            if (_analysis != null)
            {
                long totalFrames = entry.Sources.Count == 0
                    ? 0
                    : entry.Sources[^1].LastFrame + 1;
                _analysis = ClonePlan(
                    _analysis,
                    entry.Sources,
                    _analysis.Outputs,
                    entry.Dividers,
                    totalFrames);
            }

            _dividers = [.. entry.Dividers];
            LoadSources();
            BuildAxisLabels();
            ReplaceOutputs(BuildDividerOutputs());
            SetSuggestedNewDividerTexts();
            SelectOnlyDivider(null);
            RefreshDividerAvailability();
            OnPropertyChanged(nameof(CanRemoveSource));
            OnPropertyChanged(nameof(SummaryText));
            OnPropertyChanged(nameof(TimelineEndText));
        }
        finally
        {
            _suppressDividerPreviewRefresh = false;
        }

        RefreshHistoryEntryStates();
    }

    private void ReplaceOutputs(
        IEnumerable<RepartOutputSegmentM> models,
        bool refreshTimeline = true,
        bool sortByTimeline = true)
    {
        RecalculateTimeline();
        Outputs.Clear();
        List<RepartOutputSegmentM> orderedModels = sortByTimeline
            ? [.. models.OrderBy(model => model.FirstFrame)]
            : [.. models];
        if (_analysis != null)
        {
            foreach (RepartOutputSegmentM model in orderedModels)
                Outputs.Add(new RepartOutputItemVM(model, _analysis.FrameRateNumerator, _analysis.FrameRateDenominator));
        }
        _selectedOutputs = [];
        SelectedOutput = null;
        if (refreshTimeline) RefreshTimeline();
        OnPropertyChanged(nameof(CanApply));
        RefreshDraftAvailability();
        RefreshDividerAvailability();
        RefreshQueueItemStates();
    }

    /// <summary>
    /// Recomputes mask ranges, divider validity, and output ranges from the
    /// current divider list. The rendered tracks and generated outputs share
    /// this single resolution so the view can never drift from the plan.
    /// </summary>
    private void RecalculateTimeline()
    {
        _timelineResolution = RepartTimelineRules.Resolve(_dividers, TotalFrames);
        Dictionary<Guid, bool> validById = _timelineResolution.Dividers
            .ToDictionary(item => item.Divider.Id, item => item.IsValid);
        foreach (RepartDividerItemVM item in DividerItems)
            item.SetValidity(validById.TryGetValue(item.Model.Id, out bool valid) && valid);

        _timelineRevision++;
        OnPropertyChanged(nameof(TimelineRevision));
        OnPropertyChanged(nameof(ResolvedDividers));
        OnPropertyChanged(nameof(MaskRanges));
        OnPropertyChanged(nameof(OutputRanges));
    }

    // Build output segments from dividers in timeline order. Split lines divide
    // kept ranges; ripple lines remove masked ranges; chapter lines never split.
    private List<RepartOutputSegmentM> BuildDividerOutputs(bool forceRebuild = false)
    {
        List<RepartOutputSegmentM> outputs = [];
        if (_analysis == null || _analysis.TotalFrames <= 0) return outputs;

        RecalculateTimeline();

        // Output Queue edits may intentionally remove tasks while the timeline remains
        // unchanged. Keep that subset until the user changes a source or divider here.
        if (!forceRebuild && _analysis.Outputs.Count > 0 && HasOriginalDividerState())
            return [.. _analysis.Outputs];

        int index = 1;
        foreach (RepartFrameRangeM range in _timelineResolution.OutputRanges)
        {
            outputs.Add(new RepartOutputSegmentM(
                Guid.NewGuid(),
                BuildEpisodeName(index++),
                range.FirstFrame,
                range.LastFrame));
        }

        return outputs;
    }

    private bool HasOriginalDividerState()
    {
        if (_analysis == null
            || _initialDividers.Count != _dividers.Count
            || _initialSources.Count != _analysis.Sources.Count)
        {
            return false;
        }

        for (int i = 0; i < _initialSources.Count; i++)
        {
            RepartSourceM expectedSource = _initialSources[i];
            RepartSourceM currentSource = _analysis.Sources[i];
            if (expectedSource.FilePath != currentSource.FilePath
                || expectedSource.FirstFrame != currentSource.FirstFrame
                || expectedSource.LastFrame != currentSource.LastFrame)
            {
                return false;
            }
        }

        RepartDividerM[] expected = [.. _initialDividers.OrderBy(divider => divider.Frame)];
        RepartDividerM[] current = [.. _dividers.OrderBy(divider => divider.Frame)];
        return expected.Zip(current).All(pair =>
            pair.First.Id == pair.Second.Id
            && pair.First.Frame == pair.Second.Frame
            && pair.First.Kind == pair.Second.Kind
            && pair.First.IsLocked == pair.Second.IsLocked);
    }

    // Rebuild timeline UI from divider models, preserving selection state.
    private void RefreshTimeline()
    {
        DividerItems.Clear();
        if (_analysis == null || _analysis.TotalFrames <= 0) return;
        Guid? selectedId = _selectedDivider?.Model.Id;
        Dictionary<Guid, bool> validById = _timelineResolution.Dividers
            .ToDictionary(item => item.Divider.Id, item => item.IsValid);
        foreach (RepartDividerM divider in _dividers
            .OrderBy(divider => divider.Frame)
            .ThenBy(divider => divider.Id))
        {
            RepartDividerItemVM item = new(divider, _analysis.TotalFrames)
            {
                IsSelected = selectedId == divider.Id
            };
            item.SetValidity(validById.TryGetValue(divider.Id, out bool valid) && valid);
            DividerItems.Add(item);
        }
        _selectedDividers = [.. DividerItems.Where(item => item.IsSelected)];
        _selectedDivider = DividerItems.FirstOrDefault(item => item.IsSelected);
        OnPropertyChanged(nameof(SelectedDivider));
        SetDividerTexts(_selectedDivider?.Frame);
        if (_selectedDivider != null)
        {
            SetNewDividerFrame(_selectedDivider.Frame);
            SetNewDividerTimestamp(_selectedDivider.Frame);
        }
        if (!_suppressDividerPreviewRefresh)
            RefreshDividerPreview();
    }

    private void RefreshDividerItem(RepartDividerM divider)
    {
        if (_analysis == null) return;
        RepartDividerItemVM? item = DividerItems.FirstOrDefault(item => item.Model.Id == divider.Id);
        item?.Update(divider, _analysis.TotalFrames);
    }

    private void BuildAxisLabels()
    {
        AxisLabels.Clear();
        if (_analysis == null || _analysis.TotalSeconds <= 0d) return;
        for (int i = 0; i <= 4; i++)
        {
            double seconds = _analysis.TotalSeconds * i / 4d;
            AxisLabels.Add(SampleClip.FormatAxisTimestamp(seconds));
        }
    }

    // Pre-fill draft editor with first unallocated gap, or select everything if no gap exists.
    private void PrepareNextDraft()
    {
        if (_analysis == null) return;
        RepartTimelineRangeM? gap = _analysis.BuildTimelineRanges(
            Outputs.Select(output => output.Model),
            _analysis.TotalFrames)
            .FirstOrDefault(slice => slice.IsUnallocated);
        if (gap != null) SetDraft(NewEpisodeName(), gap.FirstFrame, gap.LastFrame);
        else SetDraft(NewEpisodeName(), 0, Math.Max(0, _analysis.TotalFrames - 1));
    }

    private string NewEpisodeName()
    {
        int index = 1;
        string name;
        do { name = BuildEpisodeName(index++); }
        while (Outputs.Any(output => output.Model.BaseName.Equals(name, StringComparison.OrdinalIgnoreCase)));
        return name;
    }

    public static string BuildEpisodeName(int index, string? chapterName = null)
    {
        string rawName = $"1cenc_rp_E{index:00}_{DateTime.Now:yyyy-MM-dd}";
        string name = FilenameValidation.ToCompatibleFileName(rawName);
        if (string.IsNullOrWhiteSpace(chapterName)) return name;

        string chapterSuffix = FilenameValidation.ToCompatibleFileName(chapterName);
        return string.IsNullOrWhiteSpace(chapterSuffix) ? name : $"{name}_{chapterSuffix}";
    }

    private void LoadDraft(RepartOutputSegmentM model) => SetDraft(model.BaseName, model.FirstFrame, model.LastFrame);

    private void SetDraft(string name, long first, long last)
    {
        _syncingRange = true;
        OutputNameText = name;
        _firstFrameText = first.ToString(CultureInfo.InvariantCulture);
        _lastFrameText = last.ToString(CultureInfo.InvariantCulture);
        OnPropertyChanged(nameof(FirstFrameText));
        OnPropertyChanged(nameof(LastFrameText));
        SetTimeTexts(first, last);
        UpdateSelectionFromFrames(first, last);
        UpdateRangeDerivedTexts(first, last);
        _syncingRange = false;
        RefreshDraftAvailability();
    }

    private void SyncFramesFromTimes()
    {
        if (_analysis == null) return;
        try
        {
            long first = EncodingPipeline.TimestampToFirstFrame(StartTimeText, _analysis.FrameRate);
            long last = EncodingPipeline.TimestampToLastFrame(EndTimeText, _analysis.FrameRate);
            _syncingRange = true;
            _firstFrameText = first.ToString(CultureInfo.InvariantCulture);
            _lastFrameText = last.ToString(CultureInfo.InvariantCulture);
            OnPropertyChanged(nameof(FirstFrameText));
            OnPropertyChanged(nameof(LastFrameText));
            UpdateSelectionFromFrames(first, last);
            UpdateRangeDerivedTexts(first, last);
        }
        catch { }
        finally { _syncingRange = false; }
        RefreshDraftAvailability();
    }

    private void SyncTimesFromFrames()
    {
        if (_analysis == null
            || !long.TryParse(FirstFrameText, NumberStyles.Integer, CultureInfo.InvariantCulture, out long first)
            || !long.TryParse(LastFrameText, NumberStyles.Integer, CultureInfo.InvariantCulture, out long last)
            || first < 0
            || last < first) return;
        _syncingRange = true;
        SetTimeTexts(first, last);
        UpdateSelectionFromFrames(first, last);
        UpdateRangeDerivedTexts(first, last);
        _syncingRange = false;
        RefreshDraftAvailability();
    }

    private void SetTimeTexts(long first, long last)
    {
        if (_analysis == null) return;
        _startTimeText = EncodingPipeline.FormatTimestamp(TimeSpan.FromSeconds((double)first / _analysis.FrameRate));
        _endTimeText = EncodingPipeline.FormatTimestamp(TimeSpan.FromSeconds((double)(last + 1) / _analysis.FrameRate));
        OnPropertyChanged(nameof(StartTimeText));
        OnPropertyChanged(nameof(EndTimeText));
    }

    // Sync draft from timeline selection. Handles right-to-left drag (swap on line 1128)
    // and ensures minimum segment size of 1 frame (line 1129).
    private void SyncDraftFromSelection()
    {
        if (_analysis == null || _analysis.TotalFrames <= 0 || _syncingRange) return;

        double start = Clamp(SelectionStart, 0d, 1d);
        double end = Clamp(SelectionEnd, 0d, 1d);
        if (end < start) (start, end) = (end, start);
        if (end <= start) end = Math.Min(1d, start + (1d / _analysis.TotalFrames));

        long first = Math.Min(_analysis.TotalFrames - 1, Math.Max(0, (long)Math.Floor(start * _analysis.TotalFrames)));
        long last = Math.Min(_analysis.TotalFrames - 1, Math.Max(first, (long)Math.Ceiling(end * _analysis.TotalFrames) - 1));

        _syncingRange = true;
        _firstFrameText = first.ToString(CultureInfo.InvariantCulture);
        _lastFrameText = last.ToString(CultureInfo.InvariantCulture);
        OnPropertyChanged(nameof(FirstFrameText));
        OnPropertyChanged(nameof(LastFrameText));
        SetTimeTexts(first, last);
        UpdateRangeDerivedTexts(first, last);
        _syncingRange = false;
        RefreshDraftAvailability();
    }

    private void UpdateSelectionFromFrames(long first, long last)
    {
        if (_analysis == null || _analysis.TotalFrames <= 0) return;
        long clampedFirst = Math.Min(_analysis.TotalFrames - 1, Math.Max(0, first));
        long clampedLast = Math.Min(_analysis.TotalFrames - 1, Math.Max(clampedFirst, last));
        SelectionStart = (double)clampedFirst / _analysis.TotalFrames;
        SelectionEnd = (double)(clampedLast + 1) / _analysis.TotalFrames;
    }

    private void UpdateRangeDerivedTexts(long first, long last)
    {
        if (_analysis == null || first < 0 || last < first)
        {
            SegmentDurationText = "00:00:00.000";
            FrameCountText = "0";
            return;
        }

        long frameCount = last - first + 1;
        SegmentDurationText = EncodingPipeline.FormatTimestamp(TimeSpan.FromSeconds(frameCount / _analysis.FrameRate));
        FrameCountText = frameCount.ToString(CultureInfo.InvariantCulture);
    }

    private static double Clamp(double value, double min, double max) =>
        Math.Max(min, Math.Min(max, value));

    private void ApplyAndClose()
    {
        if (_analysis == null || Outputs.Count == 0)
        {
            ShowError(RepartLangProvider.Current["OutputsRequired"]);
            return;
        }
        RepartPlanM committed = _analysis.Clone();
        committed.Outputs.Clear();
        committed.Outputs.AddRange(Outputs.Select(output => output.Model));
        committed.Dividers.Clear();
        committed.Dividers.AddRange(_dividers.OrderBy(divider => divider.Frame));
        InterruptWindowWork();
        _applyPlan(committed);
        _closeAction();
    }

    private void CancelAndClose()
    {
        InterruptWindowWork();
        _closeAction();
    }

    // Atomically cancel in-flight preview work. Interlocked.Exchange prevents race conditions
    // where two threads cancel the same CTS. Bare catch blocks handle expected ObjectDisposedException during shutdown.
    public void InterruptWindowWork()
    {
        CancellationTokenSource? dividerPreviewCts = Interlocked.Exchange(ref _dividerPreviewCts, null);
        Interlocked.Exchange(ref _dividerPreviewRefreshPending, 0);

        try { dividerPreviewCts?.Cancel(); }
        catch { }

    }

    private void RefreshAnalysisProperties()
    {
        OnPropertyChanged(nameof(SummaryText));
        OnPropertyChanged(nameof(CanEdit));
        OnPropertyChanged(nameof(CanApply));
        OnPropertyChanged(nameof(TimelineEndText));
        RefreshDraftAvailability();
        RefreshDividerAvailability();
        RefreshQueueItemStates();
    }

    private void RefreshDividerPreview()
    {
        // Skip the ffmpeg pass when the already rendered window is the same frame the
        // selection points at now: kind edits and timeline rebuilds re-select the same
        // line, and re-running ffmpeg for an unchanged frame is wasted work. The strip is
        // still rebuilt from the cached frames, so its split color follows the new kind.
        if (_dividerPreviewCts == null
            && SelectedDivider != null
            && _analysis != null
            && _dividerPreviewRenderedFrame == SelectedDivider.Frame)
        {
            BuildPreviewSlots(_analysis, SelectedDivider, _renderedPreviewFrames);
            Interlocked.Exchange(ref _dividerPreviewRefreshPending, 0);
            return;
        }

        long requestVersion = Interlocked.Increment(ref _dividerPreviewRequestVersion);

        if (_analysis == null || SelectedDivider == null)
        {
            if (_dividerPreviewCts != null)
                Interlocked.Exchange(ref _dividerPreviewRefreshPending, 1);
            else
            {
                Interlocked.Exchange(ref _dividerPreviewRefreshPending, 0);
                ClearPreviewSlots();
                StatusText = RepartLangProvider.Current["DividerPreviewSelectDivider"];
            }
            return;
        }

        if (_dividerPreviewCts != null)
        {
            Interlocked.Exchange(ref _dividerPreviewRefreshPending, 1);
            return;
        }

        Interlocked.Exchange(ref _dividerPreviewRefreshPending, 0);
        CancellationTokenSource cts = new();
        _dividerPreviewCts = cts;
        _ = RefreshDividerPreviewAsync(cts, requestVersion);
    }

    private async Task RefreshDividerPreviewAsync(CancellationTokenSource cts, long requestVersion)
    {
        try
        {
            RepartPlanM? analysis = _analysis;
            RepartDividerItemVM? divider = SelectedDivider;

            if (analysis == null || divider == null)
                return;

            RunOnUi(() =>
                {
                    ClearPreviewSlots();
                    StatusText = string.Format(
                        RepartLangProvider.Current["DividerPreviewReadingWindow"],
                        divider.Frame);
                });

            RepartDividerPreviewResult result = await _dividerPreviewService
                .BuildAsync(analysis, divider.Frame, cts.Token)
                .ConfigureAwait(false);

            if (cts.IsCancellationRequested) return;
            if (requestVersion != Volatile.Read(ref _dividerPreviewRequestVersion)) return;

            RunOnUi(() =>
            {
                if (requestVersion != Volatile.Read(ref _dividerPreviewRequestVersion))
                    return;
                BuildPreviewSlots(analysis, divider, result.Frames);
                StatusText = result.StatusText;
            });
        }
        catch (OperationCanceledException)
        {
            if (!cts.IsCancellationRequested && requestVersion == Volatile.Read(ref _dividerPreviewRequestVersion))
                RunOnUi(() => StatusText = RepartLangProvider.Current["DividerPreviewCancelled"]);
        }
        catch (Exception ex)
        {
            if (requestVersion == Volatile.Read(ref _dividerPreviewRequestVersion))
            {
                RunOnUi(() =>
                {
                    ClearPreviewSlots();
                    StatusText = ex.Message;
                });
            }
        }
        finally
        {
            if (ReferenceEquals(_dividerPreviewCts, cts))
                _dividerPreviewCts = null;
            cts.Dispose();

            if (Interlocked.Exchange(ref _dividerPreviewRefreshPending, 0) == 1)
                RefreshDividerPreview();
        }
    }
    private void ClearPreviewSlots()
    {
        _dividerPreviewFrames.Clear();
        _renderedPreviewFrames = [];
        OnPropertyChanged(nameof(HasPreviewContent));
    }

    // The strip always shows the same number of slots so the selected frame stays in the
    // middle: positions outside the timeline stay empty, and frames ffmpeg could not
    // deliver keep their labels only, instead of collapsing the layout.
    private void BuildPreviewSlots(
        RepartPlanM analysis,
        RepartDividerItemVM divider,
        IReadOnlyList<RepartDividerPreviewFrame> rendered)
    {
        DividerPreviewFrames.Clear();

        long anchor = divider.Frame;
        int half = RepartPreviewSlotVM.PreviewHalfWindow;
        Dictionary<long, ImageSource> images = [];
        foreach (RepartDividerPreviewFrame frame in rendered)
            images[frame.Frame] = frame.FrameImage;

        // The position drawn between the selected frame and the next one takes the
        // selected line's own color.
        Brush splitBrush = Components.RepartTrackTheme.ColorFor(divider.Kind, divider.IsValid);
        double frameRate = analysis.FrameRate;

        for (int offset = -half; offset <= half; offset++)
        {
            long frame = anchor + offset;
            bool inside = frame >= 0 && frame < analysis.TotalFrames;
            images.TryGetValue(frame, out ImageSource? image);

            DividerPreviewFrames.Add(new RepartPreviewSlotVM(
                frame,
                isPlaceholder: !inside,
                frameImage: inside ? image : null,
                isSelected: offset == 0,
                isSplitAnchor: offset == 0,
                timestampText: inside && frameRate > 0d
                    ? EncodingPipeline.FormatTimestamp(TimeSpan.FromSeconds(frame / frameRate))
                    : string.Empty,
                sourceNameText: inside
                    ? PreviewSourceSwitchName(analysis, frame, offset == -half)
                    : string.Empty,
                previewWeight: RepartPreviewSlotVM.WeightForDistance(offset),
                splitBrush: offset == 0 ? splitBrush : null));
        }

        _dividerPreviewRenderedFrame = anchor;
        _renderedPreviewFrames = rendered;
        OnPropertyChanged(nameof(HasPreviewContent));
    }

    // A source file name is only written where the strip crosses into another source:
    // on that source's first frame, or on the leftmost slot when the strip starts inside
    // a source the selected frame does not belong to.
    private static string PreviewSourceSwitchName(RepartPlanM analysis, long frame, bool isFirstSlot)
    {
        RepartSourceM? source = FindPreviewSource(analysis, frame);
        if (source == null) return string.Empty;
        if (frame > source.FirstFrame && !isFirstSlot) return string.Empty;
        if (isFirstSlot && FindPreviewSource(analysis, frame + 1) == source) return string.Empty;
        return source.DisplayName;
    }

    private static RepartSourceM? FindPreviewSource(RepartPlanM analysis, long frame) =>
        analysis.Sources.FirstOrDefault(source => frame >= source.FirstFrame && frame <= source.LastFrame);

    private static void RunOnUi(Action action)
    {
        System.Windows.Threading.Dispatcher? dispatcher = Application.Current?.Dispatcher;
        if (dispatcher == null)
        {
            action();
            return;
        }

        if (dispatcher.CheckAccess())
            action();
        else _ = dispatcher.InvokeAsync(action);
    }

    // Manually refresh button enable states. ButtonGroupVM does not auto-bind to
    // ICommand.CanExecute (by design) to avoid tight coupling.
    private void RefreshDraftAvailability()
    {
        OnPropertyChanged(nameof(CanAddEpisode));
    }

    private void RefreshDividerAvailability()
    {
        foreach (string property in new[]
        {
            nameof(CanDeleteSelectedDivider),
            nameof(CanDeleteLeftDivider),
            nameof(CanDeleteRightDivider),
            nameof(CanNudgeDivider),
            nameof(CanClearOutputs),
            nameof(CanUndo),
            nameof(CanRedo)
        }) OnPropertyChanged(property);

        DividerDeleteButtons.B3_1IsEnabled = CanDeleteSelectedDivider;
        DividerDeleteButtons.B3_2IsEnabled = CanDeleteLeftDivider;
        DividerDeleteButtons.B3_3IsEnabled = CanDeleteRightDivider;
        FinishButtons.B2_2IsEnabled = CanApply;
    }

    private void ShowError(string message) =>
        new OpenErrModalCmd(_modalNavS, WindowTitleText, message).Execute(null);

    private sealed class NaturalFileNameComparer : IComparer<string>
    {
        public static NaturalFileNameComparer Instance { get; } = new();

        public int Compare(string? x, string? y)
        {
            string xName = Path.GetFileName(x ?? string.Empty);
            string yName = Path.GetFileName(y ?? string.Empty);
            int result = LibImportProviderM.CompareLogical(xName, yName);
            return result != 0
                ? result
                : StringComparer.OrdinalIgnoreCase.Compare(x, y);
        }
    }

    private void OnLanguageChanged()
    {
        foreach (string property in new[]
        {
            nameof(InputSourcesTitle), nameof(OutputEpisodesText), nameof(EditHistoryTitle), nameof(ViewZoomTitle),
            nameof(TimelineControlTitle), nameof(DividerControlTitle), nameof(AddNewDividerTitle), nameof(DividerOpsTitle),
            nameof(OutputNameLabel), nameof(StartTimeLabel), nameof(SegmentDurationLabel),
            nameof(EndTimeLabel), nameof(TimeFormatText), nameof(FirstFrameLabel), nameof(FrameCountLabel),
            nameof(LastFrameLabel), nameof(FrameFormatText), nameof(AddDividerText),
            nameof(DeleteEpisodeText),
            nameof(FrameChangingFiltersWarning),
            nameof(ApplyText), nameof(CancelText),
            nameof(DividerTimestampLabel),
            nameof(DividerFrameLabel),
            nameof(DeleteSelectedDividerText),
            nameof(DeleteLeftDividerText), nameof(DeleteRightDividerText),
            nameof(ClearDividersText), nameof(UndoEditText), nameof(RedoEditText),
            nameof(TimelineHintText),
            nameof(ToolSplitText), nameof(ToolRippleRightText),
            nameof(ToolRippleLeftText), nameof(ToolChapterText),
            nameof(MaskedAreaText), nameof(PreviewHintText),
            nameof(SortFramesShortLabel), nameof(SortNameShortLabel), nameof(TimelineZoomLabel),
            nameof(ClearDividersShortLabel), nameof(DividerTypeLabelText)
        }) OnPropertyChanged(property);
        DividerDeleteButtons.B3_1Text = DeleteEpisodeText;
        DividerDeleteButtons.B3_2Text = DeleteLeftDividerText;
        DividerDeleteButtons.B3_3Text = DeleteRightDividerText;
        SourceSortButtons.B2_1Text = QueueEditorLangProvider.Current["QueueEditor.SortByTotalFrames"];
        SourceSortButtons.B2_2Text = QueueEditorLangProvider.Current["QueueEditor.SortByFilename"];
        OutputSortButtons.B2_1Text = QueueEditorLangProvider.Current["QueueEditor.SortByTotalFrames"];
        OutputSortButtons.B2_2Text = QueueEditorLangProvider.Current["QueueEditor.SortByFilename"];
        UndoRedoButtons.B2_1Text = UndoEditText;
        UndoRedoButtons.B2_2Text = RedoEditText;
        FinishButtons.B2_1Text = CancelText;
        FinishButtons.B2_2Text = ApplyText;
        OnPropertyChanged(nameof(SummaryText));
        foreach (RepartEditHistoryEntryVM entry in _editHistory)
            entry.RefreshLanguage();
        RefreshTimeline();
    }

    public override void Dispose()
    {
        UILangProvider.CurrentChanged -= OnLanguageChanged;
        InterruptWindowWork();
        _dividerPreviewService.Dispose();
        base.Dispose();
    }
}
