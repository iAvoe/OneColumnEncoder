namespace OneColumnEncoder.Converters;

public class SliderValuePopupPositionConverter : IMultiValueConverter
{
    public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
    {
        if (values.Length < 6 || values[0] is not double actualWidth || actualWidth <= 0)
        {
            return 0d;
        }

        double popupWidth = values[1] is double width ? width : 0d;
        double travelWidth = OneColumnEncoder.Components.IntegerSliderMath.GetDisplayTravelWidth(actualWidth);

        if (!TryToDouble(values[2], out double minimum) ||
            !TryToDouble(values[3], out double maximum) ||
            !TryToDouble(values[4], out double value) ||
            maximum <= minimum)
        {
            return 0d;
        }

        bool isLog = values[5] is true;
        double normalized = OneColumnEncoder.Components.IntegerSliderMath.NormalizeRatio(
            value, minimum, maximum, isLog);
        double center = normalized * travelWidth + OneColumnEncoder.Components.IntegerSliderMath.ThumbWidth / 2d;
        return center - popupWidth / 2d;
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
