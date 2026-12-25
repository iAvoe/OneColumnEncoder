namespace OneColumnEncoder.Components.Filters;

public partial class FilterOptionalSlider : UserControl
{
    public FilterOptionalSlider()
    {
        InitializeComponent();
    }

    public static readonly DependencyProperty ToggleLabelProperty = DependencyProperty.Register(
        nameof(ToggleLabel), typeof(string), typeof(FilterOptionalSlider), new PropertyMetadata(string.Empty));

    public static readonly DependencyProperty IsToggledProperty = DependencyProperty.Register(
        nameof(IsToggled), typeof(bool), typeof(FilterOptionalSlider),
        new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault));

    public static readonly DependencyProperty LabelProperty = DependencyProperty.Register(
        nameof(Label), typeof(string), typeof(FilterOptionalSlider), new PropertyMetadata(string.Empty));

    public static readonly DependencyProperty MinimumProperty = DependencyProperty.Register(
        nameof(Minimum), typeof(int), typeof(FilterOptionalSlider), new PropertyMetadata(0));

    public static readonly DependencyProperty MaximumProperty = DependencyProperty.Register(
        nameof(Maximum), typeof(int), typeof(FilterOptionalSlider), new PropertyMetadata(7));

    public static readonly DependencyProperty ValueProperty = DependencyProperty.Register(
        nameof(Value), typeof(int), typeof(FilterOptionalSlider),
        new FrameworkPropertyMetadata(0, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault));

    public static readonly DependencyProperty ValueTextProperty = DependencyProperty.Register(
        nameof(ValueText), typeof(string), typeof(FilterOptionalSlider), new PropertyMetadata(string.Empty));

    public static readonly DependencyProperty TickLabelsProperty = DependencyProperty.Register(
        nameof(TickLabels), typeof(IEnumerable<string>), typeof(FilterOptionalSlider), new PropertyMetadata(null));

    public static readonly DependencyProperty TickLabelValuesProperty = DependencyProperty.Register(
        nameof(TickLabelValues), typeof(IEnumerable<int>), typeof(FilterOptionalSlider), new PropertyMetadata(null));

    public static readonly DependencyProperty TickCountProperty = DependencyProperty.Register(
        nameof(TickCount), typeof(int), typeof(FilterOptionalSlider), new PropertyMetadata(5));

    public static readonly DependencyProperty StepProperty = DependencyProperty.Register(
        nameof(Step), typeof(int), typeof(FilterOptionalSlider), new PropertyMetadata(1));

    public string ToggleLabel { get => (string)GetValue(ToggleLabelProperty); set => SetValue(ToggleLabelProperty, value); }
    public bool IsToggled { get => (bool)GetValue(IsToggledProperty); set => SetValue(IsToggledProperty, value); }
    public string Label { get => (string)GetValue(LabelProperty); set => SetValue(LabelProperty, value); }
    public int Minimum { get => (int)GetValue(MinimumProperty); set => SetValue(MinimumProperty, value); }
    public int Maximum { get => (int)GetValue(MaximumProperty); set => SetValue(MaximumProperty, value); }
    public int Value { get => (int)GetValue(ValueProperty); set => SetValue(ValueProperty, value); }
    public string ValueText { get => (string)GetValue(ValueTextProperty); set => SetValue(ValueTextProperty, value); }
    public IEnumerable<string> TickLabels { get => (IEnumerable<string>)GetValue(TickLabelsProperty); set => SetValue(TickLabelsProperty, value); }
    public IEnumerable<int> TickLabelValues { get => (IEnumerable<int>)GetValue(TickLabelValuesProperty); set => SetValue(TickLabelValuesProperty, value); }
    public int TickCount { get => (int)GetValue(TickCountProperty); set => SetValue(TickCountProperty, value); }
    public int Step { get => (int)GetValue(StepProperty); set => SetValue(StepProperty, value); }
}
