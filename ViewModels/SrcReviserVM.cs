namespace OneColumnEncoder.ViewModels;

public class SrcReviserVM : BaseVM
{
    private const int MaxResolutionDimension = 65535;
    private readonly ModalNavS _modalNavS;
    private readonly Action<bool> _finishAction;
    private readonly Func<SrcRevisionRequest, string?> _reviseSource;
    private readonly int _currentWidth;
    private readonly int _currentHeight;
    private readonly int _suggestedWidth;
    private readonly int _suggestedHeight;
    private readonly int _cropWidth;
    private readonly int _cropHeight;
    private readonly int _upscaleWidth;
    private readonly int _upscaleHeight;
    private readonly int _freeRotateWidth;
    private readonly int _freeRotateHeight;
    private bool _isRotated;
    private string _resolutionWidthText;
    private string _resolutionHeightText;

    public SrcReviserVM(
        ModalNavS modalNavS,
        Action closeAction,
        Action<bool> finishAction,
        Func<SrcRevisionRequest, string?> reviseSource,
        int currentWidth,
        int currentHeight,
        int suggestedWidth,
        int suggestedHeight,
        int cropWidth = 0,
        int cropHeight = 0,
        int upscaleWidth = 0,
        int upscaleHeight = 0,
        bool isRotated = false,
        int freeRotateWidth = 0,
        int freeRotateHeight = 0)
    {
        _modalNavS = modalNavS;
        _finishAction = finishAction;
        _reviseSource = reviseSource;
        _currentWidth = currentWidth;
        _currentHeight = currentHeight;
        _suggestedWidth = suggestedWidth;
        _suggestedHeight = suggestedHeight;
        _cropWidth = cropWidth;
        _cropHeight = cropHeight;
        _upscaleWidth = upscaleWidth;
        _upscaleHeight = upscaleHeight;
        _freeRotateWidth = freeRotateWidth;
        _freeRotateHeight = freeRotateHeight;
        _isRotated = isRotated;

        ResolutionWidth = suggestedWidth;
        ResolutionHeight = suggestedHeight;
        _resolutionWidthText = FormatDimensionText(suggestedWidth);
        _resolutionHeightText = FormatDimensionText(suggestedHeight);
        if (_isRotated)
            SwapResolutionText();

        UseCurrentResolutionCommand = new ActionCmd(
            _ => SetResolutionText(_currentWidth, _currentHeight),
            _ => _currentWidth > 0 && _currentHeight > 0);
        UseCropResolutionCommand = new ActionCmd(
            _ => SetResolutionText(_cropWidth, _cropHeight),
            _ => HasCrop);
        UseSuggestedResolutionCommand = new ActionCmd(
            _ => SetResolutionText(_suggestedWidth, _suggestedHeight),
            _ => _suggestedWidth > 0 && _suggestedHeight > 0);
        UseUpscaleResolutionCommand = new ActionCmd(
            _ => SetResolutionText(_upscaleWidth, _upscaleHeight),
            _ => HasUpscale);
        UseFreeRotateResolutionCommand = new ActionCmd(
            _ => SetResolutionText(_freeRotateWidth, _freeRotateHeight),
            _ => HasFreeRotate);

        FinishButtons = ButtonGroupVM.CreateTwoButton(
            SrcReviserLangProvider.Current["SrcReviser.Cancel"],
            SrcReviserLangProvider.Current["SrcReviser.Confirm"],
            new CloseModalCmd(closeAction),
            new ActionCmd(_ => Confirm()));
        FinishButtons.B2_1Icon = SvgIconProvider.GameXMark;
        FinishButtons.B2_2Icon = SvgIconProvider.GameReplace;

        UILangProvider.CurrentChanged += OnLanguageChanged;
    }

    public static string WindowTitle => SrcReviserLangProvider.WindowTitle;
    public static string Description => SrcReviserLangProvider.Current["SrcReviser.Description"];
    public static string SettingsHeader => SrcReviserLangProvider.Current["SrcReviser.SettingsHeader"];
    public static string WidthLabel => SrcReviserLangProvider.Current["Width"];
    public static string HeightLabel => SrcReviserLangProvider.Current["Height"];
    public static string CurrentResolutionLabel => SrcReviserLangProvider.Current["Current"];
    public static string CropResolutionLabel => SrcReviserLangProvider.Current["SrcReviser.CropResolutionLabel"];
    public static string SuggestedResolutionLabel => SrcReviserLangProvider.Current["SrcReviser.DownScaledLabel"];
    public static string UpscaleResolutionLabel => SrcReviserLangProvider.Current["SrcReviser.UpscaledLabel"];
    public static string FreeRotateResolutionLabel => SrcReviserLangProvider.Current["SrcReviser.FreeRotatedLabel"];
    public static string RotateLabel => SrcReviserLangProvider.Current["SrcReviser.RotateLabel"];
    public static string ResolutionHint => SrcReviserLangProvider.Current["SrcReviser.InvalidInput"];
    public string CurrentResolutionText => FormatResolution(ApplyRotation(_currentWidth, _currentHeight));
    public string CropResolutionText => FormatResolution(ApplyRotation(_cropWidth, _cropHeight));
    public string SuggestedResolutionText => FormatResolution(ApplyRotation(_suggestedWidth, _suggestedHeight));
    public string UpscaleResolutionText => FormatResolution(ApplyRotation(_upscaleWidth, _upscaleHeight));
    public string FreeRotateResolutionText => FormatResolution(ApplyRotation(_freeRotateWidth, _freeRotateHeight));
    public bool HasCrop => _cropWidth > 0 && _cropHeight > 0;
    public bool HasUpscale => _upscaleWidth > 0 && _upscaleHeight > 0;
    public bool HasFreeRotate => _freeRotateWidth > 0 && _freeRotateHeight > 0;

    public bool IsRotated
    {
        get => _isRotated;
        set
        {
            if (!SetProperty(ref _isRotated, value)) return;

            SwapResolutionText();
            OnPropertyChanged(nameof(CurrentResolutionText));
            OnPropertyChanged(nameof(CropResolutionText));
            OnPropertyChanged(nameof(SuggestedResolutionText));
            OnPropertyChanged(nameof(UpscaleResolutionText));
            OnPropertyChanged(nameof(FreeRotateResolutionText));
        }
    }

    public string ResolutionWidthText
    {
        get => _resolutionWidthText;
        set => SetProperty(ref _resolutionWidthText, value);
    }

    public string ResolutionHeightText
    {
        get => _resolutionHeightText;
        set => SetProperty(ref _resolutionHeightText, value);
    }

    public int ResolutionWidth { get; private set; }
    public int ResolutionHeight { get; private set; }
    public ActionCmd UseCurrentResolutionCommand { get; }
    public ActionCmd UseCropResolutionCommand { get; }
    public ActionCmd UseSuggestedResolutionCommand { get; }
    public ActionCmd UseUpscaleResolutionCommand { get; }
    public ActionCmd UseFreeRotateResolutionCommand { get; }
    public ButtonGroupVM FinishButtons { get; }

    private void Confirm()
    {
        if (!TryParseResolution(out int width, out int height))
        {
            ShowError(SrcReviserLangProvider.Current["SrcReviser.InvalidInput"]);
            return;
        }

        string? error = _reviseSource(new SrcRevisionRequest(width, height));
        if (!string.IsNullOrWhiteSpace(error))
        {
            ShowError(error);
            return;
        }

        ResolutionWidth = width;
        ResolutionHeight = height;
        _finishAction(true);
    }

    private void SetResolutionText(int width, int height)
    {
        (width, height) = ApplyRotation(width, height);
        ResolutionWidthText = width.ToString(CultureInfo.InvariantCulture);
        ResolutionHeightText = height.ToString(CultureInfo.InvariantCulture);
    }

    private void SwapResolutionText()
    {
        (_resolutionWidthText, _resolutionHeightText) = (_resolutionHeightText, _resolutionWidthText);
        OnPropertyChanged(nameof(ResolutionWidthText));
        OnPropertyChanged(nameof(ResolutionHeightText));
    }

    private (int width, int height) ApplyRotation(int width, int height) =>
        IsRotated ? (height, width) : (width, height);

    private static string FormatDimensionText(int value) =>
        value > 0 ? value.ToString(CultureInfo.InvariantCulture) : string.Empty;

    private bool TryParseResolution(out int width, out int height)
    {
        bool hasWidth = TryParseDimension(ResolutionWidthText, out width);
        bool hasHeight = TryParseDimension(ResolutionHeightText, out height);
        return hasWidth && hasHeight && width % 2 == 0 && height % 2 == 0;
    }

    private static bool TryParseDimension(string? text, out int value) =>
        int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out value)
        && value > 0
        && value <= MaxResolutionDimension;

    private static string FormatResolution((int width, int height) resolution) =>
        resolution.width > 0 && resolution.height > 0
            ? string.Format(SrcReviserLangProvider.ResolutionFormat, resolution.width, resolution.height)
            : SrcReviserLangProvider.UnknownResolution;

    private void ShowError(string message) =>
        new OpenErrModalCmd(_modalNavS, WindowTitle, message).Execute(null);

    private void OnLanguageChanged()
    {
        OnPropertyChanged(nameof(Description));
        OnPropertyChanged(nameof(SettingsHeader));
        OnPropertyChanged(nameof(WidthLabel));
        OnPropertyChanged(nameof(HeightLabel));
        OnPropertyChanged(nameof(CurrentResolutionLabel));
        OnPropertyChanged(nameof(CropResolutionLabel));
        OnPropertyChanged(nameof(SuggestedResolutionLabel));
        OnPropertyChanged(nameof(UpscaleResolutionLabel));
        OnPropertyChanged(nameof(FreeRotateResolutionLabel));
        OnPropertyChanged(nameof(ResolutionHint));
        OnPropertyChanged(nameof(CurrentResolutionText));
        OnPropertyChanged(nameof(SuggestedResolutionText));
        OnPropertyChanged(nameof(CropResolutionText));
        OnPropertyChanged(nameof(UpscaleResolutionText));
        OnPropertyChanged(nameof(FreeRotateResolutionText));
        OnPropertyChanged(nameof(RotateLabel));

        FinishButtons.B2_1Text = SrcReviserLangProvider.Current["SrcReviser.Cancel"];
        FinishButtons.B2_2Text = SrcReviserLangProvider.Current["SrcReviser.Confirm"];
    }

    public override void Dispose()
    {
        UILangProvider.CurrentChanged -= OnLanguageChanged;
        base.Dispose();
        GC.SuppressFinalize(this);
    }
}
