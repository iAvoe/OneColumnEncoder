using OneColumnEncoder.RepartManagement;
using OneColumnEncoder.Validation;

namespace OneColumnEncoder.ViewModels;

public sealed class RepartConfVM : BaseVM, IClipRangeSelectorDragAware
{
    // Modal navigation, close callback, and plan commit callback
    private readonly ModalNavS _modalNavS;
    private readonly Action _closeAction;
    private readonly Action<RepartPlanM> _applyPlan;

    private readonly RepartDividerPreviewService _dividerPreviewService;

    private RepartPlanM? _analysis;
    private string _statusText = string.Empty;
    private List<RepartDividerM> _dividers = [];
    private List<RepartSourceM> _initialSources = [];
    private List<RepartDividerM> _initialDividers = [];
    private List<RepartDividerItemVM> _selectedDividers = [];
    private RepartDividerItemVM? _selectedDivider;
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
    private Guid? _dragDividerId;
    private long? _dragStartFrame;
    private long? _dragEndFrame;

    // Reentrancy guard: prevent cascading updates while the new-divider frame and
    // timestamp text boxes write to each other.
    private bool _syncingNewDivider;

    // Timeline editor state (view and active divider tool).
    private RepartTimelineResolution _timelineResolution = RepartTimelineResolution.Empty;
    private long _timelineRevision;
    private RepartDividerKind _currentDividerKind = RepartDividerKind.Split;
    // Zoom is stored in tenth-of-a-step units (10 = ×1.0, 200 = ×20.0) so the low end can move
    // in fine 0.1× increments instead of doubling on the first notch. The slider walks this range
    // logarithmically, which spreads the low magnifications over most of the track.
    private const int MinZoomPercent = 10;
    private const int MaxZoomPercent = 200;
    private int _zoomPercent = MinZoomPercent;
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
        OpenSourceVideoCommand = new ActionCmd(
            item => MediaPlaybackM.OpenMedia((item as RepartSrcItemVM)?.FilePath),
            item => (item as RepartSrcItemVM)?.CanOpenMedia ?? false);
        DeleteSelectedDividerCommand = new ActionCmd(_ => DeleteSelectedDividers());
        DeleteLeftDividerCommand = new ActionCmd(_ => DeleteAdjacentDivider(-1));
        DeleteRightDividerCommand = new ActionCmd(_ => DeleteAdjacentDivider(1));
        ClearOutputsCommand = new ActionCmd(_ => ClearOutputs());
        UndoEditCommand = new ActionCmd(_ => UndoEdit());
        RedoEditCommand = new ActionCmd(_ => RedoEdit());
        JumpEditHistoryCommand = new ActionCmd(item => JumpToEditHistory(item as RepartEditHistoryEntryVM));

        // Button groups: B3 = 3-button group, B2 = 2-button group
        UndoRedoButtons = ButtonGroupVM.CreateTwoButton(UndoEditText, RedoEditText, UndoEditCommand, RedoEditCommand);
        UndoRedoButtons.B2_1Icon = SvgIconProvider.GameUndo;
        UndoRedoButtons.B2_2Icon = SvgIconProvider.GameRedo;
        FinishButtons = ButtonGroupVM.CreateTwoButton(CancelText, ApplyText, CancelCommand, ApplyCommand);

        UILangProvider.CurrentChanged += OnLanguageChanged;
    }

    public const string WindowTitleText = RepartLangProvider.WindowTitle;

    public static string WindowTitle => WindowTitleText;
    public static string InputSourcesTitle => RepartLangProvider.Current["InputSources"];
    public static string OutputEpisodesText => RepartLangProvider.Current["OutputEpisodes"];
    public static string EditHistoryTitle => RepartLangProvider.Current["EditHistory"];
    public static string ViewZoomTitle => RepartLangProvider.Current["ViewZoom"];
    public static string AddDividerText => RepartLangProvider.Current["AddDivider"];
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
    public static string ToolSplitText => RepartLangProvider.Current["DividerToolSplit"];
    public static string ToolRippleRightText => RepartLangProvider.Current["DividerToolRippleRight"];
    public static string ToolRippleLeftText => RepartLangProvider.Current["DividerToolRippleLeft"];
    public static string ToolChapterText => RepartLangProvider.Current["DividerToolChapter"];
    public static string MaskedAreaText => RepartLangProvider.Current["MaskedArea"];

    // Labels backed by their own language keys (no duplicates).
    public static string TimelineZoomLabel => RepartLangProvider.Current["TimelineZoom"];

    // Static properties are readable from WPF bindings through reflection, which is
    // how every label above is bound.
    public static string DividerTypeLabelText => RepartLangProvider.Current["DividerTypeLabel"];
    // The preview strip replaces the old thumbnail size slider: slot sizes follow the
    // fixed weight ramp in RepartPreviewSlotVM and scale with the panel width.
    public static string PreviewHintText => RepartLangProvider.Current["DividerPreviewSelectDivider"];
    // The hint text sits in the same cell as the strip, so it must track what the panel
    // actually shows rather than the selection: undo/redo drops the selection while the
    // previously rendered frames are still on screen, and an overlap would draw the hint
    // straight over those frames.
    public bool HasPreviewContent => _dividerPreviewFrames.Any(slot => !slot.IsPlaceholder);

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
    public ObservableCollection<RepartPreviewSlotVM> DividerPreviewFrames
    {
        get => _dividerPreviewFrames;
    }
    public ButtonGroupVM UndoRedoButtons { get; }
    public ButtonGroupVM FinishButtons { get; }
    public ICommand AddEpisodeCommand { get; }
    public ICommand ApplyCommand { get; }
    public ICommand CancelCommand { get; }
    public ICommand RemoveSourceCommand { get; }
    public ICommand OpenSourceVideoCommand { get; }
    public ICommand DeleteSelectedDividerCommand { get; }
    public ICommand DeleteLeftDividerCommand { get; }
    public ICommand DeleteRightDividerCommand { get; }
    public ICommand ClearOutputsCommand { get; }
    public ICommand UndoEditCommand { get; }
    public ICommand RedoEditCommand { get; }
    public ICommand JumpEditHistoryCommand { get; }

    public bool CanEdit => _analysis != null;
    public bool CanApply => CanEdit && Outputs.Count > 0;
    public bool CanRemoveSource => CanEdit && Sources.Count > 1;
    public bool CanAddEpisode => CanEdit && _analysis is { TotalFrames: > 1 };
    public long TotalFrames => _analysis?.TotalFrames ?? 0;
    public double FrameRate => _analysis?.FrameRate ?? 0d;
    public long TimelineRevision => _timelineRevision;
    public IReadOnlyList<RepartMaskRangeM> MaskRanges => _timelineResolution.MaskRanges;
    public RepartDividerKind CurrentDividerKind
    {
        get => _currentDividerKind;
        set
        {
            if (!Enum.IsDefined(value) || !SetProperty(ref _currentDividerKind, value)) return;
        }
    }
    // Slider-facing zoom value in tenth-of-a-step units; see _zoomPercent.
    public int ZoomPercent
    {
        get => _zoomPercent;
        set
        {
            int clamped = Math.Max(MinZoomPercent, Math.Min(MaxZoomPercent, value));
            double oldZoom = ZoomLevel;
            if (!SetProperty(ref _zoomPercent, clamped)) return;

            if (_analysis != null && TotalFrames > 0)
            {
                double oldWidth = 1d / oldZoom;
                double newWidth = 1d / ZoomLevel;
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

            OnPropertyChanged(nameof(ZoomLevel));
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
    public double ZoomLevel => Math.Max(1d, _zoomPercent / 10d);
    public double ViewWidth => 1d / ZoomLevel;
    public double ViewEnd => _viewStart + ViewWidth;
    // Always one decimal so the read-out keeps a stable width, and no × prefix to keep it compact.
    public string ZoomLevelText => ZoomLevel.ToString("0.0", CultureInfo.InvariantCulture);
    public bool CanDeleteSelectedDivider => CanEdit && _selectedDividers.Any(item => !item.IsLocked);
    public bool CanDeleteLeftDivider => CanEdit && SelectedDivider != null
        && _dividers.Any(divider => divider.Frame < SelectedDivider.Frame && !divider.IsLocked);
    public bool CanDeleteRightDivider => CanEdit && SelectedDivider != null
        && _dividers.Any(divider => divider.Frame > SelectedDivider.Frame && !divider.IsLocked);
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

    // Divider selection is the only selection the tracks share.
    public RepartDividerItemVM? SelectedDivider
    {
        get => _selectedDivider;
        private set
        {
            if (!SetProperty(ref _selectedDivider, value)) return;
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
        _dividers = GetPlanDividers(currentPlan);
        _initialSources = [.. _analysis.Sources];
        _initialDividers = [.. _dividers];
        _zoomPercent = MinZoomPercent;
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
        SetSuggestedNewDividerTexts();
        RefreshAnalysisProperties();

        return Task.CompletedTask;
    }

    private void RemoveSource(RepartSrcItemVM? item)
    {
        if (!CanRemoveSource || item == null) return;
        ApplySourceOrder(Sources.Where(source => !ReferenceEquals(source, item)));
    }

    private void ApplySourceOrder(IEnumerable<RepartSrcItemVM> orderedItems)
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
        ReplaceOutputs(BuildDividerOutputs());
        RefreshAnalysisProperties();
        PushEditState(RepartEditOperation.RemoveSource);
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

    public void SetDraggingSelection(bool isDraggingSelection)
    {
        _isDraggingDivider = isDraggingSelection;
        _suppressDividerPreviewRefresh = isDraggingSelection;
        if (isDraggingSelection)
        {
            _dragEditPending = false;
            _dragDividerKind = null;
            _dragDividerId = null;
            _dragStartFrame = null;
            _dragEndFrame = null;
            ClearDragConflicts();
        }
        else if (_dragEditPending)
        {
            // A drag may cross other lines, so the final frame is settled here:
            // an overlapping line steps one frame right, then left, and falls
            // back to the frame the gesture started on.
            ResolveDraggedDividerOverlap();
            ClearDragConflicts();

            // Commit the coalesced drag as a single history entry at gesture end.
            // A drag that ended back where it started is not an edit at all.
            if (_dragStartFrame != _dragEndFrame)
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

    // Move a divider to requested frame. Outside a drag the frame is clamped to
    // [prev+1, next-1] so text and keyboard edits never stack lines. A drag is
    // only clamped to the timeline edges: crossing another line is allowed and
    // the overlap is resolved when the gesture ends.
    // Domain invariant: dividers cannot touch the timeline edges (TotalFrames-2 is max).
    private void MoveDivider(Guid id, long requestedFrame)
    {
        if (_analysis == null) return;
        int index = _dividers.FindIndex(divider => divider.Id == id);
        if (index < 0 || _dividers[index].IsLocked) return;

        RepartDividerM selected = _dividers[index];
        long minimum = 0;
        long maximum = _analysis.TotalFrames - 2;
        if (!_isDraggingDivider)
        {
            if (index > 0)
                minimum = _dividers[index - 1].Frame + 1;
            if (index < _dividers.Count - 1)
                maximum = _dividers[index + 1].Frame - 1;
        }
        long frame = Math.Max(minimum, Math.Min(maximum, requestedFrame));
        if (frame == selected.Frame) return;

        long previousFrame = selected.Frame;
        RepartDividerM updated = selected with { Frame = frame };
        _dividers[index] = updated;
        _dividers = [.. _dividers.OrderBy(divider => divider.Frame)];
        ReplaceOutputs(BuildDividerOutputs(), refreshTimeline: false);
        RefreshDividerItem(updated);
        SetSuggestedNewDividerTexts();
        SelectOnlyDivider(updated.Id);

        // Record the post-move state. A drag gesture is coalesced into a single
        // entry committed when the drag ends; text-edit moves push per commit.
        if (_isDraggingDivider)
        {
            _dragEditPending = true;
            _dragDividerKind = updated.Kind;
            _dragDividerId = updated.Id;
            _dragStartFrame ??= previousFrame;
            _dragEndFrame = frame;
            SetDragConflict(updated.Id, IsFrameTakenByOther(frame, updated.Id));
        }
        else
            PushEditState(RepartEditOperation.Move, updated.Kind, frame: frame, previousFrame: previousFrame);

        RequestDividerPreviewRefresh();
    }

    private bool IsFrameTakenByOther(long frame, Guid id) =>
        _dividers.Any(divider => divider.Id != id && divider.Frame == frame);

    private void SetDragConflict(Guid id, bool isConflict)
    {
        foreach (RepartDividerItemVM item in DividerItems)
        {
            if (item.Model.Id == id)
                item.SetDragConflict(isConflict);
        }
    }

    private void ClearDragConflicts()
    {
        foreach (RepartDividerItemVM item in DividerItems)
            item.SetDragConflict(false);
    }

    /// <summary>
    /// Settles a drag that ended on top of another line: one frame right, one
    /// frame left, and reset to the frame the drag started on when neither fits.
    /// </summary>
    private void ResolveDraggedDividerOverlap()
    {
        if (_analysis == null || _dragDividerId is not Guid id) return;

        int index = _dividers.FindIndex(divider => divider.Id == id);
        if (index < 0) return;

        RepartDividerM dragged = _dividers[index];
        long lastFrame = _analysis.TotalFrames - 2;
        if (dragged.Frame <= lastFrame && !IsFrameTakenByOther(dragged.Frame, id)) return;

        long target;
        if (dragged.Frame + 1 <= lastFrame && !IsFrameTakenByOther(dragged.Frame + 1, id))
            target = dragged.Frame + 1;
        else if (dragged.Frame - 1 >= 0 && !IsFrameTakenByOther(dragged.Frame - 1, id))
            target = dragged.Frame - 1;
        else
            target = Math.Clamp(_dragStartFrame ?? dragged.Frame, 0, lastFrame);

        if (target == dragged.Frame) return;

        RepartDividerM updated = dragged with { Frame = target };
        _dividers[index] = updated;
        _dividers = [.. _dividers.OrderBy(divider => divider.Frame)];
        ReplaceOutputs(BuildDividerOutputs(), refreshTimeline: false);
        RefreshDividerItem(updated);
        SetSuggestedNewDividerTexts();
        SelectOnlyDivider(updated.Id);
        _dragEndFrame = target;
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
            ReplaceOutputs(BuildDividerOutputs());
            SetSuggestedNewDividerTexts();
            SelectOnlyDivider(null);
            RefreshAnalysisProperties();
        }
        finally
        {
            _suppressDividerPreviewRefresh = false;
        }

        // Restored state has no selection, so the strip has nothing to show: rebuild it
        // (empty here) instead of leaving the previous state's frames rendered in the panel.
        RefreshDividerPreview();
        RefreshHistoryEntryStates();
    }

    private void ReplaceOutputs(
        IEnumerable<RepartOutputSegmentM> models,
        bool refreshTimeline = true)
    {
        RecalculateTimeline();
        Outputs.Clear();
        if (_analysis != null)
        {
            foreach (RepartOutputSegmentM model in models.OrderBy(model => model.FirstFrame))
                Outputs.Add(new RepartOutputItemVM(model));
        }
        if (refreshTimeline) RefreshTimeline();
        OnPropertyChanged(nameof(CanApply));
        RefreshDividerAvailability();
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
        OnPropertyChanged(nameof(MaskRanges));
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
            RepartDividerItemVM item = new(divider)
            {
                IsSelected = selectedId == divider.Id
            };
            item.SetValidity(validById.TryGetValue(divider.Id, out bool valid) && valid);
            DividerItems.Add(item);
        }
        _selectedDividers = [.. DividerItems.Where(item => item.IsSelected)];
        _selectedDivider = DividerItems.FirstOrDefault(item => item.IsSelected);
        OnPropertyChanged(nameof(SelectedDivider));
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
        item?.Update(divider);
    }

    public static string BuildEpisodeName(int index, string? chapterName = null)
    {
        string rawName = $"1cenc_rp_E{index:00}_{DateTime.Now:yyyy-MM-dd}";
        string name = FilenameValidation.ToCompatibleFileName(rawName);
        if (string.IsNullOrWhiteSpace(chapterName)) return name;

        string chapterSuffix = FilenameValidation.ToCompatibleFileName(chapterName);
        return string.IsNullOrWhiteSpace(chapterSuffix) ? name : $"{name}_{chapterSuffix}";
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
        OnPropertyChanged(nameof(CanRemoveSource));
        OnPropertyChanged(nameof(CanAddEpisode));
        RefreshDividerAvailability();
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
            cts.Dispose();

            // This method runs on a worker thread (all awaits use ConfigureAwait(false)),
            // but RefreshDividerPreview mutates the observable preview collection and
            // raises PropertyChanged, so the resume step must be marshalled back to the UI.
            RunOnUi(() =>
            {
                if (ReferenceEquals(_dividerPreviewCts, cts))
                    _dividerPreviewCts = null;

                if (Interlocked.Exchange(ref _dividerPreviewRefreshPending, 0) == 1)
                    RefreshDividerPreview();
            });
        }
    }

    private void ClearPreviewSlots()
    {
        _dividerPreviewFrames.Clear();
        _renderedPreviewFrames = [];
        // Drop the cached anchor too, otherwise a later selection of the same frame would
        // take the cache shortcut and rebuild the strip from frames that are gone.
        _dividerPreviewRenderedFrame = null;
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
    private void RefreshDividerAvailability()
    {
        foreach (string property in new[]
        {
            nameof(CanDeleteSelectedDivider),
            nameof(CanDeleteLeftDivider),
            nameof(CanDeleteRightDivider),
            nameof(CanClearOutputs),
            nameof(CanUndo),
            nameof(CanRedo)
        }) OnPropertyChanged(property);

        FinishButtons.B2_2IsEnabled = CanApply;
    }

    private void ShowError(string message) =>
        new OpenErrModalCmd(_modalNavS, WindowTitleText, message).Execute(null);

    private void OnLanguageChanged()
    {
        foreach (string property in new[]
        {
            nameof(InputSourcesTitle), nameof(OutputEpisodesText), nameof(EditHistoryTitle), nameof(ViewZoomTitle),
            nameof(AddDividerText), nameof(ApplyText), nameof(CancelText),
            nameof(DividerTimestampLabel), nameof(DividerFrameLabel),
            nameof(DeleteSelectedDividerText),
            nameof(DeleteLeftDividerText), nameof(DeleteRightDividerText),
            nameof(ClearDividersText), nameof(UndoEditText), nameof(RedoEditText),
            nameof(TimelineHintText),
            nameof(ToolSplitText), nameof(ToolRippleRightText),
            nameof(ToolRippleLeftText), nameof(ToolChapterText),
            nameof(MaskedAreaText), nameof(PreviewHintText),
            nameof(TimelineZoomLabel), nameof(DividerTypeLabelText)
        }) OnPropertyChanged(property);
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
