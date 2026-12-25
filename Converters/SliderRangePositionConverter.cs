namespace OneColumnEncoder.Converters;

/// <summary>
/// Positions the highlight between the two thumbs of an <c>IntegerMinMaxSlider</c>.
/// Pass "Left" or "Width" as the converter parameter to select which dimension is returned.
/// </summary>
public class SliderRangePositionConverter : IMultiValueConverter
{
    public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
    {
        if (values.Length < 6 || values[0] is not double actualWidth || actualWidth <= 0)
            return 0d;

        if (!TryToDouble(values[1], out double minimum) ||
            !TryToDouble(values[2], out double maximum) ||
            !TryToDouble(values[3], out double minValue) ||
            !TryToDouble(values[4], out double maxValue) ||
            maximum <= minimum)
        {
            return 0d;
        }

        bool isLog = values[5] is true;
        double travelWidth = OneColumnEncoder.Components.IntegerSliderMath.GetDisplayTravelWidth(actualWidth);
        double startRatio = OneColumnEncoder.Components.IntegerSliderMath.NormalizeRatio(
            Math.Min(minValue, maxValue), minimum, maximum, isLog);
        double endRatio = OneColumnEncoder.Components.IntegerSliderMath.NormalizeRatio(
            Math.Max(minValue, maxValue), minimum, maximum, isLog);

        double left = startRatio * travelWidth + OneColumnEncoder.Components.IntegerSliderMath.ThumbWidth / 2d;
        string? mode = parameter as string;
        if (string.Equals(mode, "Left", StringComparison.OrdinalIgnoreCase))
            return left;

        return Math.Max(0d, (endRatio - startRatio) * travelWidth);
    }

    public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture)
    {
        object[] results = new object[targetTypes.Length];
        for (int index = 0; index < results.Length; index++)
            results[index] = Binding.DoNothing;

        return results;
    }

    private static bool TryToDouble(object value, out double result)
    {
        if (value == null || value == DependencyProperty.UnsetValue)
        {
            result = 0d;
            return false;
        }

        try
        {
            result = System.Convert.ToDouble(value, CultureInfo.InvariantCulture);
            return true;
        }
        catch (Exception)
        {
            result = 0d;
            return false;
        }
    }
}
