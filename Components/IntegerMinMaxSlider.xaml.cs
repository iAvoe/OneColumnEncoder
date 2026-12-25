using System.Windows.Controls.Primitives;

namespace OneColumnEncoder.Components;

/// <summary>
/// Integer range slider with two thumbs. <see cref="MinValue"/> and <see cref="MaxValue"/>
/// are kept ordered by at least <see cref="MinimumGap"/>: dragging one thumb into the other
/// pushes the other thumb instead of crossing it.
/// </summary>
public partial class IntegerMinMaxSlider : UserControl, IIntegerSliderControl
{
    private double _dragRatio;
    private int _dragValue;
    private double _dragPointerOffset;
    private bool _isUpdatingValues;

    public IntegerMinMaxSlider()
    {
        InitializeComponent();
        ((SliderBindingProxy)Resources["SliderProxy"]).MinMaxSlider = this;
        TrackHost.SizeChanged += (_, e) => TrackWidth = e.NewSize.Width;
        IsEnabledChanged += (_, _) =>
        {
            Opacity = IsEnabled ? 1.0 : 0.5;
        };
    }

    public static readonly DependencyProperty LabelProperty = DependencyProperty.Register(
        nameof(Label), typeof(string), typeof(IntegerMinMaxSlider), new PropertyMetadata(string.Empty));

    public static readonly DependencyProperty MinimumProperty = DependencyProperty.Register(
        nameof(Minimum), typeof(int), typeof(IntegerMinMaxSlider),
        new PropertyMetadata(0, OnTrackRangeChanged));

    public static readonly DependencyProperty MaximumProperty = DependencyProperty.Register(
        nameof(Maximum), typeof(int), typeof(IntegerMinMaxSlider),
        new PropertyMetadata(7, OnTrackRangeChanged));

    public static readonly DependencyProperty MinValueProperty = DependencyProperty.Register(
        nameof(MinValue), typeof(int), typeof(IntegerMinMaxSlider),
        new FrameworkPropertyMetadata(0, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnValueChanged));

    public static readonly DependencyProperty MaxValueProperty = DependencyProperty.Register(
        nameof(MaxValue), typeof(int), typeof(IntegerMinMaxSlider),
        new FrameworkPropertyMetadata(7, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnValueChanged));

    public static readonly DependencyProperty MinimumGapProperty = DependencyProperty.Register(
        nameof(MinimumGap), typeof(int), typeof(IntegerMinMaxSlider),
        new PropertyMetadata(0, OnMinimumGapChanged));

    public static readonly DependencyProperty IsLogarithmicProperty = DependencyProperty.Register(
        nameof(IsLogarithmic), typeof(bool), typeof(IntegerMinMaxSlider), new PropertyMetadata(false));

    public static readonly DependencyProperty TickLabelsProperty = DependencyProperty.Register(
        nameof(TickLabels), typeof(IEnumerable<string>), typeof(IntegerMinMaxSlider), new PropertyMetadata(null));

    // Optional numeric values paired with TickLabels by index, matching IntegerSlider.
    public static readonly DependencyProperty TickLabelValuesProperty = DependencyProperty.Register(
        nameof(TickLabelValues), typeof(IEnumerable<int>), typeof(IntegerMinMaxSlider), new PropertyMetadata(null));

    public static readonly DependencyProperty TickCountProperty = DependencyProperty.Register(
        nameof(TickCount), typeof(int), typeof(IntegerMinMaxSlider), new PropertyMetadata(8, OnTrackRangeChanged));

    public static readonly DependencyProperty SnapToTicksProperty = DependencyProperty.Register(
        nameof(SnapToTicks), typeof(bool), typeof(IntegerMinMaxSlider), new PropertyMetadata(true));

    public static readonly DependencyProperty StepProperty = DependencyProperty.Register(
        nameof(Step), typeof(int), typeof(IntegerMinMaxSlider), new PropertyMetadata(1));

    public static readonly DependencyProperty SliderMaxWidthProperty = DependencyProperty.Register(
        nameof(SliderMaxWidth), typeof(double), typeof(IntegerMinMaxSlider), new PropertyMetadata(double.PositiveInfinity));

    // Mirrors TrackHost.ActualWidth so tick-label containers can position themselves through
    // the SliderBindingProxy, without an ElementName/FindAncestor lookup that cannot resolve
    // while the container is still being generated.
    public static readonly DependencyProperty TrackWidthProperty = DependencyProperty.Register(
        nameof(TrackWidth), typeof(double), typeof(IntegerMinMaxSlider), new PropertyMetadata(0d));

    public static readonly DependencyProperty LabelWidthProperty = DependencyProperty.Register(
        nameof(LabelWidth), typeof(double), typeof(IntegerMinMaxSlider), new PropertyMetadata(double.NaN));

    public static readonly DependencyProperty ZeroTextProperty = DependencyProperty.Register(
        nameof(ZeroText), typeof(string), typeof(IntegerMinMaxSlider), new PropertyMetadata("0"));

    public static readonly DependencyProperty MinValueTextProperty = DependencyProperty.Register(
        nameof(MinValueText), typeof(string), typeof(IntegerMinMaxSlider), new PropertyMetadata(string.Empty));

    public static readonly DependencyProperty MaxValueTextProperty = DependencyProperty.Register(
        nameof(MaxValueText), typeof(string), typeof(IntegerMinMaxSlider), new PropertyMetadata(string.Empty));

    public string Label { get => (string)GetValue(LabelProperty); set => SetValue(LabelProperty, value); }
    public int Minimum { get => (int)GetValue(MinimumProperty); set => SetValue(MinimumProperty, value); }
    public int Maximum { get => (int)GetValue(MaximumProperty); set => SetValue(MaximumProperty, value); }
    public int MinValue { get => (int)GetValue(MinValueProperty); set => SetValue(MinValueProperty, value); }
    public int MaxValue { get => (int)GetValue(MaxValueProperty); set => SetValue(MaxValueProperty, value); }
    public int MinimumGap { get => (int)GetValue(MinimumGapProperty); set => SetValue(MinimumGapProperty, value); }
    public bool IsLogarithmic { get => (bool)GetValue(IsLogarithmicProperty); set => SetValue(IsLogarithmicProperty, value); }
    public IEnumerable<string> TickLabels { get => (IEnumerable<string>)GetValue(TickLabelsProperty); set => SetValue(TickLabelsProperty, value); }
    public IEnumerable<int> TickLabelValues { get => (IEnumerable<int>)GetValue(TickLabelValuesProperty); set => SetValue(TickLabelValuesProperty, value); }
    public int TickCount { get => (int)GetValue(TickCountProperty); set => SetValue(TickCountProperty, value); }
    public bool SnapToTicks { get => (bool)GetValue(SnapToTicksProperty); set => SetValue(SnapToTicksProperty, value); }
    public int Step { get => (int)GetValue(StepProperty); set => SetValue(StepProperty, value); }
    public double SliderMaxWidth { get => (double)GetValue(SliderMaxWidthProperty); set => SetValue(SliderMaxWidthProperty, value); }
    public double TrackWidth { get => (double)GetValue(TrackWidthProperty); set => SetValue(TrackWidthProperty, value); }
    public double LabelWidth { get => (double)GetValue(LabelWidthProperty); set => SetValue(LabelWidthProperty, value); }
    public string ZeroText { get => (string)GetValue(ZeroTextProperty); set => SetValue(ZeroTextProperty, value); }
    public string MinValueText { get => (string)GetValue(MinValueTextProperty); set => SetValue(MinValueTextProperty, value); }
    public string MaxValueText { get => (string)GetValue(MaxValueTextProperty); set => SetValue(MaxValueTextProperty, value); }

    public double MeasuredLabelWidth => LabelTextBlock.ActualWidth;

    private int EffectiveGap
    {
        get
        {
            int span = Math.Max(0, Maximum - Minimum);
            return Math.Max(0, Math.Min(MinimumGap, span));
        }
    }

    private void MinThumb_DragStarted(object sender, DragStartedEventArgs e) =>
        BeginDrag(MinValue);

    private void MaxThumb_DragStarted(object sender, DragStartedEventArgs e) =>
        BeginDrag(MaxValue);

    private void MinThumb_DragDelta(object sender, DragDeltaEventArgs e) =>
        UpdateValueFromPointer(draggingMinThumb: true);

    private void MaxThumb_DragDelta(object sender, DragDeltaEventArgs e) =>
        UpdateValueFromPointer(draggingMinThumb: false);

    private void MinThumb_DragCompleted(object sender, DragCompletedEventArgs e) =>
        NormalizeValues(pushMax: true);

    private void MaxThumb_DragCompleted(object sender, DragCompletedEventArgs e) =>
        NormalizeValues(pushMax: false);

    private void BeginDrag(int value)
    {
        _dragRatio = IntegerSliderMath.ToRatio(value, Minimum, Maximum, IsLogarithmic);
        _dragValue = value;
        double travelWidth = GetTravelWidth();
        double thumbCenter = _dragRatio * travelWidth + IntegerSliderMath.ThumbWidth / 2d;
        _dragPointerOffset = Mouse.GetPosition(TrackHost).X - thumbCenter;
    }

    private void UpdateValueFromPointer(bool draggingMinThumb)
    {
        if (TrackHost.ActualWidth <= 0 || Maximum <= Minimum) return;

        double travelWidth = GetTravelWidth();
        double pointerX = Mouse.GetPosition(TrackHost).X - _dragPointerOffset;
        double thumbLeft = pointerX - IntegerSliderMath.ThumbWidth / 2d;
        _dragRatio = Math.Max(0d, Math.Min(1d, thumbLeft / travelWidth));

        int nextValue = RatioToValue(_dragRatio);
        if (nextValue == _dragValue) return;
        _dragValue = nextValue;

        if (draggingMinThumb)
            PushFromMinValue(nextValue);
        else
            PushFromMaxValue(nextValue);
    }

    private void PushFromMinValue(int desiredMin)
    {
        int low = Math.Max(Minimum, Math.Min(Maximum, desiredMin));
        int high = MaxValue;
        int gap = EffectiveGap;

        if (low > high - gap)
        {
            high = Math.Min(Maximum, SnapUp(low + gap));
            if (high - low < gap)
                low = Math.Max(Minimum, SnapDown(high - gap));
        }

        // The pushed upper bound is applied first so a bound view model sees the widened
        // range before the lower endpoint moves.
        ApplyValues(low, high, maxFirst: true);
    }

    private void PushFromMaxValue(int desiredMax)
    {
        int high = Math.Max(Minimum, Math.Min(Maximum, desiredMax));
        int low = MinValue;
        int gap = EffectiveGap;

        if (high < low + gap)
        {
            low = Math.Max(Minimum, SnapDown(high - gap));
            if (high - low < gap)
                high = Math.Min(Maximum, SnapUp(low + gap));
        }

        ApplyValues(low, high, maxFirst: false);
    }

    private int RatioToValue(double ratio) =>
        IntegerSliderMath.RatioToValue(Minimum, Maximum, ratio, IsLogarithmic, Step, SnapToTicks);

    private double GetTravelWidth() =>
        IntegerSliderMath.GetDragTravelWidth(TrackHost.ActualWidth);

    private int SnapUp(int value) =>
        IntegerSliderMath.AlignToStep(value, Minimum, Maximum, Step, roundUp: true);

    private int SnapDown(int value) =>
        IntegerSliderMath.AlignToStep(value, Minimum, Maximum, Step, roundUp: false);

    private void ApplyValues(int low, int high, bool maxFirst)
    {
        low = Math.Max(Minimum, Math.Min(Maximum, low));
        high = Math.Max(Minimum, Math.Min(Maximum, high));

        if (low == MinValue && high == MaxValue) return;

        _isUpdatingValues = true;
        try
        {
            if (maxFirst)
            {
                if (high != MaxValue) SetCurrentValue(MaxValueProperty, high);
                if (low != MinValue) SetCurrentValue(MinValueProperty, low);
            }
            else
            {
                if (low != MinValue) SetCurrentValue(MinValueProperty, low);
                if (high != MaxValue) SetCurrentValue(MaxValueProperty, high);
            }
        }
        finally
        {
            _isUpdatingValues = false;
        }
    }

    private void NormalizeValues(bool pushMax)
    {
        if (_isUpdatingValues) return;

        int trackMin = Minimum;
        int trackMax = Math.Max(trackMin, Maximum);
        int low = Math.Max(trackMin, Math.Min(trackMax, MinValue));
        int high = Math.Max(trackMin, Math.Min(trackMax, MaxValue));
        int gap = EffectiveGap;

        if (high - low < gap)
        {
            if (pushMax)
            {
                low = Math.Min(low, trackMax - gap);
                high = Math.Min(trackMax, Math.Max(high, SnapUp(low + gap)));
                if (high - low < gap)
                    low = Math.Max(trackMin, SnapDown(high - gap));
            }
            else
            {
                high = Math.Max(high, trackMin + gap);
                low = Math.Max(trackMin, Math.Min(low, SnapDown(high - gap)));
                if (high - low < gap)
                    high = Math.Min(trackMax, SnapUp(low + gap));
            }
        }

        ApplyValues(low, high, maxFirst: pushMax);
    }

    private static void OnValueChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        IntegerMinMaxSlider control = (IntegerMinMaxSlider)d;
        if (control._isUpdatingValues) return;
        control.NormalizeValues(pushMax: e.Property == MinValueProperty);
    }

    private static void OnTrackRangeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        IntegerMinMaxSlider control = (IntegerMinMaxSlider)d;
        control.NormalizeValues(pushMax: false);
    }

    private static void OnMinimumGapChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        IntegerMinMaxSlider control = (IntegerMinMaxSlider)d;
        control.NormalizeValues(pushMax: false);
    }
}
