namespace OneColumnEncoder.Models;

/// <summary>
/// Shared timestamp formatting for durations shown in the playlist selector.
/// </summary>
public static class TimestampFormatter
{
    // Hours are not zero-padded, minutes and seconds are padded to two digits,
    // and precision stops at seconds: TimeSpan formatting truncates the
    // fractional part instead of rounding it. Example: 00:47:13.080 -> "0:47:13".
    public static string Format(TimeSpan value) => value.ToString(@"h\:mm\:ss");
}