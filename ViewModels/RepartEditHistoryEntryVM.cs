using OneColumnEncoder.Components;

namespace OneColumnEncoder.ViewModels;

/// <summary>
/// Kind of committed edit a history entry describes. Selection, zoom and viewport
/// scrolling are never committed, so they never appear here.
/// </summary>
public enum RepartEditOperation
{
    Baseline,
    Insert,
    ChangeKind,
    Move,
    Delete,
    DeleteLeft,
    DeleteRight,
    Clear,
    RemoveSource,
    MoveSource,
    SortSource
}

/// <summary>
/// One state in the repart edit history. The entry carries the source and divider
/// state it restores, so the history list and the undo/redo stack share one store.
/// </summary>
public sealed class RepartEditHistoryEntryVM : BaseVM
{
    private bool _isCurrent;
    private bool _isFuture;

    public RepartEditHistoryEntryVM(
        RepartEditOperation operation,
        IReadOnlyList<RepartSourceM> sources,
        IReadOnlyList<RepartDividerM> dividers,
        RepartDividerKind? kind = null,
        RepartDividerKind? previousKind = null,
        long? frame = null,
        long? previousFrame = null,
        int affectedCount = 1)
    {
        Operation = operation;
        Sources = sources;
        Dividers = dividers;
        Kind = kind;
        PreviousKind = previousKind;
        Frame = frame;
        PreviousFrame = previousFrame;
        AffectedCount = Math.Max(1, affectedCount);
    }

    public RepartEditOperation Operation { get; }
    public IReadOnlyList<RepartSourceM> Sources { get; }
    public IReadOnlyList<RepartDividerM> Dividers { get; }
    public RepartDividerKind? Kind { get; }
    public RepartDividerKind? PreviousKind { get; }
    public long? Frame { get; }
    public long? PreviousFrame { get; }
    public int AffectedCount { get; }

    /// <summary>
    /// Marks the state the timeline currently shows.
    /// </summary>
    public bool IsCurrent
    {
        get => _isCurrent;
        set => SetProperty(ref _isCurrent, value);
    }

    /// <summary>
    /// Marks a state that was undone: still reachable, but dimmed in the list.
    /// </summary>
    public bool IsFuture
    {
        get => _isFuture;
        set => SetProperty(ref _isFuture, value);
    }

    public bool HasSymbol => Kind != null || PreviousKind != null;

    public string OperationText => RepartLangProvider.Current[OperationKey];

    /// <summary>
    /// Divider glyphs for the entry, with a "old → new" arrow for kind changes.
    /// </summary>
    public string SymbolText
    {
        get
        {
            if (PreviousKind != null && Kind != null)
                return $"{RepartTrackTheme.SymbolFor(PreviousKind.Value)} {KindArrow} {RepartTrackTheme.SymbolFor(Kind.Value)}";
            if (Kind != null) return RepartTrackTheme.SymbolFor(Kind.Value);
            return string.Empty;
        }
    }

    /// <summary>
    /// Frame numbers, a "from → to" pair for moves, or a count for batch edits.
    /// </summary>
    public string FrameText
    {
        get
        {
            if (Frame != null && PreviousFrame != null && Frame != PreviousFrame)
                return $"{PreviousFrame.Value:N0} {KindArrow} {Frame.Value:N0}";
            if (Frame != null) return Frame.Value.ToString("N0", CultureInfo.InvariantCulture);
            if (AffectedCount > 1)
                return string.Format(RepartLangProvider.Current["HistoryAffectedCount"], AffectedCount);
            return string.Empty;
        }
    }

    public string SummaryText => string.Join(" ", new[]
    {
        OperationText,
        SymbolText,
        FrameText
    }.Where(text => !string.IsNullOrEmpty(text)));

    public string JumpTooltipText => RepartLangProvider.Current["HistoryJumpTooltip"];

    public void RefreshLanguage()
    {
        foreach (string property in new[]
        {
            nameof(OperationText), nameof(FrameText), nameof(SummaryText), nameof(JumpTooltipText)
        }) OnPropertyChanged(property);
    }

    private const string KindArrow = "→";

    private string OperationKey => Operation switch
    {
        RepartEditOperation.Baseline => "HistoryOpBaseline",
        RepartEditOperation.Insert => "HistoryOpInsert",
        RepartEditOperation.ChangeKind => "HistoryOpChangeKind",
        RepartEditOperation.Move => "HistoryOpMove",
        RepartEditOperation.Delete => "HistoryOpDelete",
        RepartEditOperation.DeleteLeft => "HistoryOpDeleteLeft",
        RepartEditOperation.DeleteRight => "HistoryOpDeleteRight",
        RepartEditOperation.Clear => "HistoryOpClear",
        RepartEditOperation.RemoveSource => "HistoryOpRemoveSource",
        RepartEditOperation.MoveSource => "HistoryOpMoveSource",
        RepartEditOperation.SortSource => "HistoryOpSortSource",
        _ => "HistoryOpBaseline"
    };
}
