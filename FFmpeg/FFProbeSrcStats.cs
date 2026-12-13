using static OneColumnEncoder.Models.JsonProviderM;

namespace OneColumnEncoder.FFmpeg;

/// <summary>
/// Extracts source duration, frame count, and frame-rate metadata from ffprobe JSON.
/// </summary>
/// <param name="DurationSeconds">Source video duration</param>
/// <param name="FrameRate">Source FPS</param>
/// <param name="TotalFrames">Source total frames (usually nb_frames)</param>
/// <param name="FieldOrderKind">Progressive / interlaced</param>
/// <param name="FrameRateKind">Constant / variable FPS</param>
/// <param name="Width">Source video frame width, 0 when unknown</param>
/// <param name="Height">Source video frame height, 0 when unknown</param>
public readonly record struct FFProbeSrcStats(
    double DurationSeconds,
    double FrameRate,
    long TotalFrames,
    string FieldOrderKind,
    string FrameRateKind,
    int Width,
    int Height);

/// <summary>
/// Gets source stats by parsing ffprobe JSON output, and write to FFProbeSrcStats record
/// </summary>
/// <remarks>
/// Fallback values are used if fields are missing, i.e.:
/// - Duration: 600
///     - Making sure all frames are perserved in most cases, there is no good value
/// - FPS: 30
///     - 24000/1001 could be a better value for anime, but even with Japanese anime, some of them are actually 30fps
///     - The FFmpeg/FrameRate.cs does the heavy liftings
/// </remarks>
public static class FFProbeSourceStatsReader
{
    private const double FallbackDuration = 600d;
    private const double FallbackFrameRate = 30d;

    public static FFProbeSrcStats Read(string rawJson)
    {
        if (string.IsNullOrWhiteSpace(rawJson))
            return CreateFallback();

        try
        {
            using JsonDocument document = JsonDocument.Parse(rawJson);
            return Read(document.RootElement);
        }
        catch
        {
            return CreateFallback();
        }
    }

    public static FFProbeSrcStats Read(JsonElement root)
    {
        try
        {
            if (!FrameRate.TryGetFirstVideoStream(root, out JsonElement stream))
                return CreateFallback();

            double duration = TryGetDouble(stream, "duration")
                ?? (root.TryGetProperty("format", out JsonElement format) ? TryGetDouble(format, "duration") : null)
                ?? FallbackDuration;

            double frameRate = ParseFrameRate(TryGetString(stream, "avg_frame_rate"))
                ?? ParseFrameRate(TryGetString(stream, "r_frame_rate"))
                ?? FallbackFrameRate;

            long totalFrames = TryGetFrameCount(stream)
                ?? Math.Max(0L, (long)Math.Round(duration * frameRate));

            return new FFProbeSrcStats(
                duration,
                frameRate,
                totalFrames,
                GetFieldOrderKind(stream),
                GetFrameRateKind(stream),
                (int)(TryGetDouble(stream, "width") ?? 0d),
                (int)(TryGetDouble(stream, "height") ?? 0d));
        }
        catch { return CreateFallback(); }
    }

    private static FFProbeSrcStats CreateFallback() =>
        new(FallbackDuration, FallbackFrameRate, (long)(FallbackDuration * FallbackFrameRate), "unknown", "unknown", 0, 0);

    private static string GetFieldOrderKind(JsonElement stream)
    {
        string? fieldOrder = TryGetString(stream, "field_order");
        if (string.IsNullOrWhiteSpace(fieldOrder) || fieldOrder.Equals("unknown", StringComparison.OrdinalIgnoreCase))
            return "unknown";
        return fieldOrder.Equals("progressive", StringComparison.OrdinalIgnoreCase)
            ? "progressive"
            : "interlaced";
    }

    private static string GetFrameRateKind(JsonElement stream)
    {
        string? avg = TryGetString(stream, "avg_frame_rate");
        string? r = TryGetString(stream, "r_frame_rate");
        return !string.IsNullOrWhiteSpace(avg) && !avg.Equals("0/0", StringComparison.OrdinalIgnoreCase)
            ? string.Equals(avg, r, StringComparison.OrdinalIgnoreCase) ? "constant" : "variable"
            : "unknown";
    }

    private static double? ParseFrameRate(string? text)
    {
        if (string.IsNullOrWhiteSpace(text) || text.Equals("0/0", StringComparison.OrdinalIgnoreCase))
            return null;

        string[] parts = text.Split('/');
        if (parts.Length == 2
            && double.TryParse(parts[0], NumberStyles.Float, CultureInfo.InvariantCulture, out double n)
            && double.TryParse(parts[1], NumberStyles.Float, CultureInfo.InvariantCulture, out double d)
            && d > 0)
            return n / d;

        return double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out double value)
            ? value
            : null;
    }
}
