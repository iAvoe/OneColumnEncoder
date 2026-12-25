namespace OneColumnEncoder.Components;

/// <summary>
/// Range-to-track math shared by the integer slider controls and their position converters.
/// </summary>
internal static class IntegerSliderMath
{
    internal const double ThumbWidth = 14d;

    internal static double GetDragTravelWidth(double trackWidth) =>
        Math.Max(1d, trackWidth - ThumbWidth);

    internal static double GetDisplayTravelWidth(double trackWidth) =>
        Math.Max(0d, trackWidth - ThumbWidth);

    internal static double ToRatio(int value, int minimum, int maximum, bool isLogarithmic)
    {
        if (maximum <= minimum) return 0d;
        if (isLogarithmic)
            return NormalizeLogRatio(value, minimum, maximum);
        return Math.Max(0d, Math.Min(1d, (value - minimum) / (double)(maximum - minimum)));
    }

    internal static double NormalizeRatio(double value, double minimum, double maximum, bool isLogarithmic)
    {
        if (maximum <= minimum) return 0d;
        if (isLogarithmic)
            return NormalizeLogRatio(value, minimum, maximum);
        return Math.Max(0d, Math.Min(1d, (value - minimum) / (maximum - minimum)));
    }

    internal static double FromRatio(double ratio, int minimum, int maximum, bool isLogarithmic)
    {
        if (isLogarithmic)
        {
            int min = Math.Max(1, minimum);
            int max = Math.Max(min + 1, maximum);
            return min * Math.Pow(max / (double)min, ratio);
        }

        return minimum + ratio * (maximum - minimum);
    }

    internal static int RatioToValue(
        int minimum,
        int maximum,
        double ratio,
        bool isLogarithmic,
        int step,
        bool snapToTicks)
    {
        double next = FromRatio(ratio, minimum, maximum, isLogarithmic);
        int actualStep = Math.Max(1, step);
        if (actualStep > 1)
        {
            int offset = (int)Math.Round((next - minimum) / (double)actualStep) * actualStep + minimum;
            return Math.Max(minimum, Math.Min(maximum, offset));
        }

        int snapped = snapToTicks ? (int)Math.Round(next) : (int)next;
        return Math.Max(minimum, Math.Min(maximum, snapped));
    }

    /// <summary>
    /// Aligns a value to the same step grid used by dragging. Rounding up/down makes the
    /// min/max push logic keep at least the requested gap after snapping.
    /// </summary>
    internal static int AlignToStep(int value, int minimum, int maximum, int step, bool roundUp)
    {
        int actualStep = Math.Max(1, step);
        if (actualStep <= 1)
            return Math.Max(minimum, Math.Min(maximum, value));

        double offset = (value - minimum) / (double)actualStep;
        int alignedOffset = roundUp
            ? (int)Math.Ceiling(offset - 1e-9)
            : (int)Math.Floor(offset + 1e-9);
        int aligned = minimum + alignedOffset * actualStep;
        return Math.Max(minimum, Math.Min(maximum, aligned));
    }

    private static double NormalizeLogRatio(double value, double minimum, double maximum)
    {
        double logMin = Math.Max(1d, minimum);
        double logMax = Math.Max(logMin + 1d, maximum);
        double clamped = Math.Max(logMin, Math.Min(logMax, value));
        return Math.Max(0d, Math.Min(1d, Math.Log(clamped / logMin) / Math.Log(logMax / logMin)));
    }
}
