namespace OneColumnEncoder.Components;

/// <summary>
/// Shared surface used by <see cref="IntegerSliderGroup"/> to align labels across both
/// single-value and min/max integer sliders.
/// </summary>
public interface IIntegerSliderControl
{
    double LabelWidth { get; set; }
    double MeasuredLabelWidth { get; }
}
