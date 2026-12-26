using System.Globalization;

namespace OneColumnEncoder.Components.Filters;

/// <summary>
/// Curve math matching the FFmpeg curves filter (interp=natural, the default).
/// Control points use 0..255 integer levels and are normalized to 0..1 for FFmpeg.
/// The interpolation step mirrors libavfilter/vf_curves.c interpolate()
/// (Copyright (c) 2013 Clément Bœsch, LGPL-2.1-or-later).
/// </summary>
public static class FfmpegCurve
{
    public const int MaxLevel = 255;

    /// <summary>
    /// Converts a 0..255 level to 0..1, rounding up to 6 decimals.
    /// FFmpeg converts back with (int)(v * 255) truncation, so plain rounding would
    /// make some values end up one level lower than intended.
    /// </summary>
    public static double ToUnit(int level) =>
        (level * 1_000_000L + MaxLevel - 1) / MaxLevel / 1_000_000.0;

    /// <summary>Formats control points for the curves filter, e.g. "0/0 0.501961/0.6 1/1".</summary>
    public static string FormatPoints(IEnumerable<(int Input, int Output)> points) =>
        string.Join(" ", points.Select(point => $"{Format(point.Input)}/{Format(point.Output)}"));

    private static string Format(int level) =>
        ToUnit(level).ToString("0.######", CultureInfo.InvariantCulture);

    /// <summary>256-level lookup table using the same truncation as FFmpeg's 8-bit output.</summary>
    public static byte[] BuildLut(IReadOnlyList<(int Input, int Output)> points) =>
        [.. Sample(points).Select(value => (byte)value)];

    /// <summary>
    /// Returns the unrounded output (0..255) for each input level, for drawing.
    /// <paramref name="points"/> must have strictly increasing inputs.
    /// </summary>
    public static double[] Sample(IReadOnlyList<(int Input, int Output)> points)
    {
        const int size = MaxLevel + 1;
        const double scale = MaxLevel;
        double[] result = new double[size];
        int n = points.Count;

        if (n == 0)
        {
            for (int i = 0; i < size; i++) result[i] = i;
            return result;
        }

        for (int i = 1; i < n; i++)
            if (points[i].Input <= points[i - 1].Input)
                throw new ArgumentException("Control point inputs must be strictly increasing.", nameof(points));

        double[] x = [.. points.Select(point => ToUnit(point.Input))];
        double[] y = [.. points.Select(point => ToUnit(point.Output))];

        if (n == 1)
        {
            for (int i = 0; i < size; i++) result[i] = Clip(y[0] * scale);
            return result;
        }

        // The arithmetic order below intentionally matches vf_curves.c; rearranging
        // the formulas can introduce single-level rounding differences.
        double[] h = new double[n - 1];
        for (int i = 0; i < n - 1; i++) h[i] = x[i + 1] - x[i];

        // r holds the right-hand side first, then the second derivatives after solving
        // (zero at both ends, hence a "natural" spline).
        double[] r = new double[n];
        for (int i = 1; i < n - 1; i++)
            r[i] = 6 * ((y[i + 1] - y[i]) / h[i] - (y[i] - y[i - 1]) / h[i - 1]);

        double[] sub = new double[n];
        double[] diag = new double[n];
        double[] sup = new double[n];
        diag[0] = diag[n - 1] = 1;
        for (int i = 1; i < n - 1; i++)
        {
            sub[i] = h[i - 1];
            diag[i] = 2 * (h[i - 1] + h[i]);
            sup[i] = h[i];
        }

        // Tridiagonal system solved with the Thomas algorithm.
        for (int i = 1; i < n; i++)
        {
            double den = diag[i] - sub[i] * sup[i - 1];
            double k = den != 0 ? 1.0 / den : 1.0;
            sup[i] *= k;
            r[i] = (r[i] - sub[i] * r[i - 1]) * k;
        }
        for (int i = n - 2; i >= 0; i--)
            r[i] -= sup[i] * r[i + 1];

        // Left of the first point: horizontal extension.
        for (int i = 0; i < (int)(x[0] * scale); i++) result[i] = Clip(y[0] * scale);

        for (int s = 0; s < n - 1; s++)
        {
            double a = y[s];
            double b = (y[s + 1] - y[s]) / h[s] - h[s] * r[s] / 2.0 - h[s] * (r[s + 1] - r[s]) / 6.0;
            double c = r[s] / 2.0;
            double d = (r[s + 1] - r[s]) / (6.0 * h[s]);

            int start = (int)(x[s] * scale);
            int end = (int)(x[s + 1] * scale);
            for (int level = start; level <= end; level++)
            {
                double xx = (level - start) * 1.0 / scale;
                double yy = a + b * xx + c * xx * xx + d * xx * xx * xx;
                result[level] = Clip(yy * scale);
            }
        }

        // Right of the last point: horizontal extension.
        for (int i = (int)(x[n - 1] * scale); i < size; i++) result[i] = Clip(y[n - 1] * scale);

        return result;
    }

    private static double Clip(double value) =>
        value < 0 ? 0 : value > MaxLevel ? MaxLevel : value;
}
