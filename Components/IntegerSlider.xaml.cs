using System.Windows.Controls.Primitives;

namespace OneColumnEncoder.Components;

public partial class IntegerSlider : UserControl
{
    private double _dragRatio;
    private int _dragValue;
    private double _dragPointerOffset;
    internal const double ThumbWidth = 14d;

    public IntegerSlider()
    {
        InitializeComponent();
        ((SliderBindingProxy)Resources["SliderProxy"]).Slider = this;
        TrackHost.SizeChanged += (_, e) => TrackWidth = e.NewSize.Width;
        IsEnabledChanged += (_, _) =>
        {
            Opacity = IsEnabled ? 1.0 : 0.5;
        };
    }

    public static readonly DependencyProperty LabelProperty = DependencyProperty.Register(
        nameof(Label), typeof(string), typeof(IntegerSlider), new PropertyMetadata(string.Empty));

    public static readonly DependencyProperty MinimumProperty = DependencyProperty.Register(
        nameof(Minimum), typeof(int), typeof(IntegerSlider), new PropertyMetadata(0));

    public static readonly DependencyProperty MaximumProperty = DependencyProperty.Register(
        nameof(Maximum), typeof(int), typeof(IntegerSlider), new PropertyMetadata(7, OnRangeChanged));

    public static readonly DependencyProperty ValueProperty = DependencyProperty.Register(
        nameof(Value), typeof(int), typeof(IntegerSlider), new FrameworkPropertyMetadata(0, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault));

    public static readonly DependencyProperty IsLogarithmicProperty = DependencyProperty.Register(
        nameof(IsLogarithmic), typeof(bool), typeof(IntegerSlider), new PropertyMetadata(false));

    public static readonly DependencyProperty TickLabelsProperty = DependencyProperty.Register(
        nameof(TickLabels), typeof(IEnumerable<string>), typeof(IntegerSlider), new PropertyMetadata(null));

    // Optional numeric values paired with TickLabels by index. When supplied, a tick label is
    // positioned by value instead of by parsing the leading number out of the label text, which
    // lets labels be formatted freely (e.g. "×1.8" positioned at 180 on a 100–300 range).
    public static readonly DependencyProperty TickLabelValuesProperty = DependencyProperty.Register(
        nameof(TickLabelValues), typeof(IEnumerable<int>), typeof(IntegerSlider), new PropertyMetadata(null));

    // Declares the number of tick labels this slider should have to maintain consistency with the ViewModel;
    // actual rendering is driven by the TickLabels collection, and the Value will be re-clamped when it changes.
    public static readonly DependencyProperty TickCountProperty = DependencyProperty.Register(
        nameof(TickCount), typeof(int), typeof(IntegerSlider), new PropertyMetadata(8, OnRangeChanged));

    public static readonly DependencyProperty SnapToTicksProperty = DependencyProperty.Register(
        nameof(SnapToTicks), typeof(bool), typeof(IntegerSlider), new PropertyMetadata(true));

    public static readonly DependencyProperty StepProperty = DependencyProperty.Register(
        nameof(Step), typeof(int), typeof(IntegerSlider), new PropertyMetadata(1));

    public static readonly DependencyProperty SliderMaxWidthProperty = DependencyProperty.Register(
        nameof(SliderMaxWidth), typeof(double), typeof(IntegerSlider), new PropertyMetadata(double.PositiveInfinity));

    // Mirrors TrackHost.ActualWidth so tick-label containers can position themselves through
    // the SliderBindingProxy, without an ElementName/FindAncestor lookup that cannot resolve
    // while the container is still being generated.
    public static readonly DependencyProperty TrackWidthProperty = DependencyProperty.Register(
        nameof(TrackWidth), typeof(double), typeof(IntegerSlider), new PropertyMetadata(0d));

    public static readonly DependencyProperty LabelWidthProperty = DependencyProperty.Register(
        nameof(LabelWidth), typeof(double), typeof(IntegerSlider), new PropertyMetadata(double.NaN));

    public static readonly DependencyProperty ZeroTextProperty = DependencyProperty.Register(
        nameof(ZeroText), typeof(string), typeof(IntegerSlider), new PropertyMetadata("0"));

    public static readonly DependencyProperty ValueTextProperty = DependencyProperty.Register(
        nameof(ValueText), typeof(string), typeof(IntegerSlider), new PropertyMetadata(string.Empty));

    public string Label { get => (string)GetValue(LabelProperty); set => SetValue(LabelProperty, value); }
    public int Minimum { get => (int)GetValue(MinimumProperty); set => SetValue(MinimumProperty, value); }
    public int Maximum { get => (int)GetValue(MaximumProperty); set => SetValue(MaximumProperty, value); }
    public int Value { get => (int)GetValue(ValueProperty); set => SetValue(ValueProperty, value); }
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
    public string ValueText { get => (string)GetValue(ValueTextProperty); set => SetValue(ValueTextProperty, value); }

    internal double MeasuredLabelWidth => LabelTextBlock.ActualWidth;

    private void Thumb_DragStarted(object sender, DragStartedEventArgs e)
    {
        _dragRatio = GetCurrentRatio();
        _dragValue = Value;
        double travelWidth = GetTravelWidth();
        double thumbCenter = _dragRatio * travelWidth + ThumbWidth / 2d;
        _dragPointerOffset = Mouse.GetPosition(TrackHost).X - thumbCenter;
    }

    private void Thumb_DragDelta(object sender, DragDeltaEventArgs e)
    {
        UpdateValueFromPointer();
    }

    private void Thumb_DragCompleted(object sender, DragCompletedEventArgs e)
    {
        if (SnapToTicks)
            Value = Math.Max(Minimum, Math.Min(Maximum, Value));
    }

    private void UpdateValueFromPointer()
    {
        if (TrackHost.ActualWidth <= 0 || Maximum <= Minimum) return;

        double travelWidth = GetTravelWidth();
        double pointerX = Mouse.GetPosition(TrackHost).X - _dragPointerOffset;
        double thumbLeft = pointerX - ThumbWidth / 2d;
        _dragRatio = Math.Max(0d, Math.Min(1d, thumbLeft / travelWidth));

        int nextValue = RatioToValue(_dragRatio);
        if (nextValue != _dragValue)
        {
            _dragValue = nextValue;
            Value = nextValue;
        }
    }

    private double GetCurrentRatio()
    {
        if (Maximum <= Minimum) return 0d;
        if (IsLogarithmic) return ToLogRatio(Value);
        return Math.Max(0d, Math.Min(1d, (Value - Minimum) / (double)(Maximum - Minimum)));
    }

    private double GetTravelWidth() =>
        Math.Max(1d, TrackHost.ActualWidth - ThumbWidth);

    private int RatioToValue(double ratio)
    {
        double next = IsLogarithmic ? FromLogRatio(ratio) : Minimum + ratio * (Maximum - Minimum);
        int step = Math.Max(1, Step);
        if (step > 1)
        {
            int offset = (int)Math.Round((next - Minimum) / (double)step) * step + Minimum;
            return Math.Max(Minimum, Math.Min(Maximum, offset));
        }
        int snapped = SnapToTicks ? (int)Math.Round(next) : (int)next;
        return Math.Max(Minimum, Math.Min(Maximum, snapped));
    }

    private double FromLogRatio(double ratio)
    {
        int min = Math.Max(1, Minimum);
        int max = Math.Max(min + 1, Maximum);
        return min * Math.Pow(max / (double)min, ratio);
    }

    // Inverse of FromLogRatio, matching the log normalisation the position converters apply.
    private double ToLogRatio(int value)
    {
        int min = Math.Max(1, Minimum);
        int max = Math.Max(min + 1, Maximum);
        double clamped = Math.Max(min, Math.Min(max, value));
        return Math.Max(0d, Math.Min(1d, Math.Log(clamped / (double)min) / Math.Log(max / (double)min)));
    }

    private static void OnRangeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        IntegerSlider control = (IntegerSlider)d;
        if (control.Value < control.Minimum) control.Value = control.Minimum;
        if (control.Value > control.Maximum) control.Value = control.Maximum;
    }
}
