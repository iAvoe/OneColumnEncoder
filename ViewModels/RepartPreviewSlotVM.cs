namespace OneColumnEncoder.ViewModels;

/// <summary>
/// One slot of the horizontal divider preview strip. The strip always carries seven
/// slots around the selected line (N-3 .. N+3, N being the last frame on the left of
/// the line), so out-of-range and unrenderable positions stay as empty slots and the
/// selected frame always sits in the middle.
/// </summary>
/// <remarks>
/// Slot widths are weight-proportional: the selected frame is the largest and the
/// size steps down towards both ends of the strip.
/// </remarks>
public sealed class RepartPreviewSlotVM(
    long frame,
    bool isPlaceholder,
    ImageSource? frameImage,
    bool isSelected,
    bool isSplitAnchor,
    string timestampText,
    string sourceNameText,
    double previewWeight,
    Brush? splitBrush)
{
    // Ex-small | very-small | small | large ramp, mirrored around the selected frame.
    public const double WeightTiny = 0.3d;
    public const double WeightSmaller = 0.4d;
    public const double WeightSmall = 0.9d;
    public const double WeightLarge = 2d;

    public const int PreviewHalfWindow = 3;
    public const double WeightTotal = WeightTiny * 2 + WeightSmaller * 2 + WeightSmall * 2 + WeightLarge;
    public const double LargestWeight = WeightLarge;

    private readonly string _sourceNameText = sourceNameText;

    public long Frame { get; } = frame;
    public ImageSource? FrameImage { get; } = frameImage;
    public bool IsPlaceholder { get; } = isPlaceholder;
    public bool IsSelected { get; } = isSelected;

    /// <summary>
    /// Gets whether the divider sits right after this frame, i.e. the position drawn
    /// between the selected frame and the next one.
    /// </summary>
    public bool IsSplitAnchor { get; } = isSplitAnchor;
    public bool HasImage => !IsPlaceholder && FrameImage != null;
    public bool HasTimestamp => !IsPlaceholder && TimestampText.Length > 0;
    public bool HasSourceName => _sourceNameText.Length > 0;
    public string FrameText => IsPlaceholder ? string.Empty : Frame.ToString("N0", CultureInfo.InvariantCulture);
    public string TimestampText { get; } = timestampText;
    public string SourceNameText => _sourceNameText;
    public double PreviewWeight { get; } = previewWeight;

    /// <summary>
    /// Gets the color of the drawn split position, following the selected line's kind.
    /// </summary>
    public Brush? SplitBrush { get; } = splitBrush;

    /// <summary>
    /// Gets the weight of a slot by its distance from the selected frame.
    /// </summary>
    public static double WeightForDistance(int distance) => Math.Abs(distance) switch
    {
        0 => WeightLarge,
        1 => WeightSmall,
        2 => WeightSmaller,
        _ => WeightTiny
    };

    public static int SlotCount => PreviewHalfWindow * 2 + 1;
}
