namespace OneColumnEncoder.Converters;

/// <summary>
/// Scales one preview strip slot to the width available in the preview panel. Every slot
/// shares one scale factor, so the strip keeps its size ramp while shrinking to fit; the
/// selected frame is additionally capped so it cannot grow past a comfortable width.
/// </summary>
public sealed class RepartPreviewSlotWidthConverter : IMultiValueConverter
{
    // Slot gutter, matching the 3px margins the strip template puts on each slot.
    private const double GapPerSlot = 6d;

    // The largest slot stops growing here, and the rest of the strip shrinks with it so
    // the relative sizes stay the same.
    private const double MaximumLargestWidth = 500d;

    public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
    {
        if (values.Length < 2
            || values[0] is not double available
            || values[1] is not double weight
            || double.IsNaN(available)
            || double.IsInfinity(available)
            || available <= 0d
            || weight <= 0d)
            return 1d;

        double usable = available - GapPerSlot * RepartPreviewSlotVM.SlotCount;
        if (usable <= 0d) return 1d;

        double scale = Math.Min(
            usable / RepartPreviewSlotVM.WeightTotal,
            MaximumLargestWidth / RepartPreviewSlotVM.LargestWeight);

        return Math.Max(1d, Math.Floor(scale * weight));
    }

    public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
