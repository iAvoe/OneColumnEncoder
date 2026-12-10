namespace OneColumnEncoder.ViewModels;

public sealed class RepartDividerItemVM : BaseVM
{
    private bool _isSelected;
    private bool _isValid = true;
    private bool _isDragConflict;
    private RepartDividerM _model;

    public RepartDividerItemVM(RepartDividerM model) => _model = model;

    public RepartDividerM Model => _model;
    public long Frame => _model.Frame;
    public RepartDividerKind Kind => _model.Kind;
    public bool IsLocked => _model.IsLocked;

    public bool IsValid
    {
        get => _isValid;
        private set => SetProperty(ref _isValid, value);
    }

    public bool IsSelected
    {
        get => _isSelected;
        set => SetProperty(ref _isSelected, value);
    }

    /// <summary>
    /// True while a drag has left this line on the same frame as another one.
    /// Tracks draw such a line in red until the overlap is resolved.
    /// </summary>
    public bool IsDragConflict
    {
        get => _isDragConflict;
        private set => SetProperty(ref _isDragConflict, value);
    }

    public void Update(RepartDividerM model)
    {
        _model = model;
        OnPropertyChanged(nameof(Model));
        OnPropertyChanged(nameof(Frame));
        OnPropertyChanged(nameof(Kind));
        OnPropertyChanged(nameof(IsLocked));
    }

    public void SetValidity(bool isValid) => IsValid = isValid;

    public void SetDragConflict(bool isDragConflict) => IsDragConflict = isDragConflict;
}
