namespace OneColumnEncoder.ViewModels;

public sealed class RepartOutputItemVM : BaseVM
{
    private bool _isSelected;
    private bool _canMoveUp;
    private bool _canMoveDown;
    private bool _canRemove;

    public RepartOutputItemVM(RepartOutputSegmentM model, int frameRateNumerator, int frameRateDenominator)
    {
        Model = model;
        double start = (double)model.FirstFrame * frameRateDenominator / frameRateNumerator;
        double end = (double)(model.LastFrame + 1) * frameRateDenominator / frameRateNumerator;
        P1Text = $"{EncodingPipeline.FormatTimestamp(TimeSpan.FromSeconds(start))} - {EncodingPipeline.FormatTimestamp(TimeSpan.FromSeconds(end))}  |  {model.FrameCount:N0}f";
    }

    public RepartOutputSegmentM Model { get; }
    public string Name => Model.BaseName;
    public string P1Text { get; }
    public string FrameRangeText => $"{Model.FirstFrame:N0} - {Model.LastFrame:N0}";
    public string FrameCountText => $"{Model.FrameCount:N0} {RepartLangProvider.Current["FrameFormat"]}";
    public bool CanMoveUp
    {
        get => _canMoveUp;
        set => SetProperty(ref _canMoveUp, value);
    }
    public bool CanMoveDown
    {
        get => _canMoveDown;
        set => SetProperty(ref _canMoveDown, value);
    }
    public bool CanRemove
    {
        get => _canRemove;
        set => SetProperty(ref _canRemove, value);
    }

    public bool IsSelected
    {
        get => _isSelected;
        set => SetProperty(ref _isSelected, value);
    }
}

public sealed class RepartDividerItemVM : BaseVM
{
    private bool _isSelected;
    private bool _isValid = true;
    private RepartDividerM _model;
    private double _position;

    public RepartDividerItemVM(RepartDividerM model, long totalFrames)
    {
        _model = model;
        _position = GetPosition(model, totalFrames);
    }

    public RepartDividerM Model => _model;
    public long Frame => _model.Frame;
    public RepartDividerKind Kind => _model.Kind;
    public bool IsLocked => _model.IsLocked;
    public bool IsValid
    {
        get => _isValid;
        private set => SetProperty(ref _isValid, value);
    }
    public double Position
    {
        get => _position;
        private set => SetProperty(ref _position, value);
    }

    public bool IsSelected
    {
        get => _isSelected;
        set => SetProperty(ref _isSelected, value);
    }

    public void Update(RepartDividerM model, long totalFrames)
    {
        _model = model;
        Position = GetPosition(model, totalFrames);
        OnPropertyChanged(nameof(Model));
        OnPropertyChanged(nameof(Frame));
        OnPropertyChanged(nameof(Kind));
        OnPropertyChanged(nameof(IsLocked));
    }

    public void SetValidity(bool isValid) => IsValid = isValid;

    private static double GetPosition(RepartDividerM model, long totalFrames) =>
        totalFrames > 0 ? (double)(model.Frame + 1) / totalFrames : 0d;
}
