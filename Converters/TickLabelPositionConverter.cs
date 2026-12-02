namespace OneColumnEncoder.Converters;

public class TickLabelPositionConverter : IMultiValueConverter
{
    public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
    {
        if (values.Length < 6 ||
            values[0] is not double actualWidth ||
            values[1] is not double labelWidth ||
            actualWidth <= 0)
        {
            return 0d;
        }

        if (!TryGetTickValue(values, out double value) ||
            !TryToDouble(values[3], out double minimum) ||
            !TryToDouble(values[4], out double maximum) ||
            maximum <= minimum)
        {
            return 0d;
        }

        bool isLog = values[5] is true;

        double travelWidth = Math.Max(0d, actualWidth - OneColumnEncoder.Components.IntegerSlider.ThumbWidth);
        double normalized = isLog
            ? NormalizeLog(value, minimum, maximum)
            : Math.Max(0d, Math.Min(1d, (value - minimum) / (maximum - minimum)));
        double center = normalized * travelWidth + OneColumnEncoder.Components.IntegerSlider.ThumbWidth / 2d;
        double left = center - labelWidth / 2d;
        double maxLeft = Math.Max(0d, actualWidth - labelWidth);
        return Math.Max(0d, Math.Min(maxLeft, left));
    }

    public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture)
    {
        object[] results = new object[targetTypes.Length];
        for (int index = 0; index < results.Length; index++)
            results[index] = Binding.DoNothing;

        return results;
    }

    /// <summary>
    /// Resolves the numeric position value for a tick label. When the slider supplies
    /// TickLabelValues (paired with TickLabels by index), the paired value is used so labels
    /// may be formatted freely; otherwise the leading number in the label text is parsed.
    /// </summary>
    private static bool TryGetTickValue(object[] values, out double value)
    {
        if (values.Length >= 8 &&
            values[6] is int index &&
            values[7] is IEnumerable<int> tickValues)
        {
            int current = 0;
            foreach (int tickValue in tickValues)
            {
                if (current++ != index) continue;
                value = tickValue;
                return true;
            }
        }

        return TryToDouble(values[2], out value);
    }

    private static double NormalizeLog(double value, double minimum, double maximum)
    {
        double logMin = Math.Max(1, minimum);
        double logMax = Math.Max(logMin + 1, maximum);
        double clamped = Math.Max(logMin, Math.Min(logMax, value));
        return Math.Max(0d, Math.Min(1d, Math.Log(clamped / logMin) / Math.Log(logMax / logMin)));
    }

    private static bool TryToDouble(object value, out double result)
    {
        if (value == null || value == DependencyProperty.UnsetValue)
        {
            result = 0d;
            return false;
        }

        switch (value)
        {
            case int intValue:
                result = intValue;
                return true;
            case double doubleValue:
                result = doubleValue;
                return true;
            case float floatValue:
                result = floatValue;
                return true;
        }

        string text = value.ToString() ?? string.Empty;

        // Only timestamp-shaped text can be a timecode. Checking for ':' first keeps plain
        // numeric tick labels off the parsing path entirely (no exceptions, even under a debugger).
        if (text.Contains(':') && OneColumnEncoder.Pipeline.EncodingPipeline.TryParseTimestamp(text, out TimeSpan timecode))
        {
            result = timecode.TotalSeconds;
            return true;
        }

        int length = 0;
        while (length < text.Length && (char.IsDigit(text[length]) || text[length] == '.' || text[length] == '-' || text[length] == '+'))
        {
            length++;
        }

        if (length > 0)
        {
            text = text[..length];
        }

        return double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out result) ||
               double.TryParse(text, NumberStyles.Float, CultureInfo.CurrentCulture, out result);
    }
}
