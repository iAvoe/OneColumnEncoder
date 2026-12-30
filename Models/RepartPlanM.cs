using System.IO;
using System.Text.Json.Serialization;

namespace OneColumnEncoder.Models;

/// <summary>
/// Signature of the source format used by repart planning.
/// </summary>
public sealed record RepartVideoFormatSignature(
    string CodecName,
    string Profile,
    string CodecTag,
    string Level,
    int Width,
    int Height,
    int CodedWidth,
    int CodedHeight,
    string PixelFormat,
    string BitsPerRawSample,
    string FieldOrder,
    string SampleAspectRatio,
    string AverageFrameRate,
    string RealFrameRate,
    string ColorRange,
    string ColorSpace,
    string ColorTransfer,
    string ColorPrimaries,
    string ChromaLocation)
{
    public string Display => string.Join(", ",
        $"{CodecName}/{Profile}",
        $"{Width}x{Height}",
        PixelFormat,
        $"fps={AverageFrameRate}");
}

/// <summary>
/// One source file tracked by a repart plan.
/// </summary>
public sealed record RepartSourceM(
    string FilePath,
    string RawJson,
    long TotalFrames,
    long FirstFrame,
    long LastFrame,
    long FileLength,
    long LastWriteUtcTicks) : IPlayableMediaM
{
    public double DurationSeconds { get; init; }
    public string DisplayName => Path.GetFileName(FilePath);
    public long FrameCount => LastFrame >= FirstFrame ? LastFrame - FirstFrame + 1 : 0;

    // Repart sources are media files themselves, so the play affordance opens them directly.
    public string? PlayableMediaPath => FilePath;

    public bool CanOpenMedia => MediaPlaybackM.CanOpenMedia(FilePath);

    public bool MatchesCurrentFile()
    {
        try
        {
            FileInfo file = new(FilePath);
            return file.Exists && file.Length == FileLength && file.LastWriteTimeUtc.Ticks == LastWriteUtcTicks;
        }
        catch { return false; }
    }
}

/// <summary>
/// One output segment in a repart plan.
/// </summary>
public sealed record RepartOutputSegmentM(
    Guid Id,
    string BaseName,
    long FirstFrame,
    long LastFrame)
{
    public long FrameCount => LastFrame >= FirstFrame ? LastFrame - FirstFrame + 1 : 0;

    public bool Overlaps(RepartOutputSegmentM other) =>
        FirstFrame <= other.LastFrame && other.FirstFrame <= LastFrame;

    public bool IsAdjacentTo(RepartOutputSegmentM other) =>
        LastFrame + 1 == other.FirstFrame || other.LastFrame + 1 == FirstFrame;
}

/// <summary>
/// Divider semantics on the repart timeline. The frame stored by
/// <see cref="RepartDividerM"/> is the last frame on the left side of the line.
/// </summary>
public enum RepartDividerKind
{
    /// <summary>Hard split: both sides become output partitions.</summary>
    Split = 0,

    /// <summary>Keep the left side and mask everything to the right until the next left ripple or the timeline end.</summary>
    RippleRightDelete = 1,

    /// <summary>Keep the right side and mask everything to the left until the previous right ripple or the timeline start.</summary>
    RippleLeftDelete = 2,

    /// <summary>Chapter marker: no split and no masking.</summary>
    Chapter = 3
}

/// <summary>
/// One locked or movable divider on the repart timeline.
/// </summary>
public sealed record RepartDividerM(
    Guid Id,
    long Frame,
    bool IsLocked,
    RepartDividerKind Kind = RepartDividerKind.Split);

/// <summary>
/// One rendered timeline range for repart output.
/// </summary>
public sealed record RepartTimelineRangeM(
    Guid? OutputId,
    string BaseName,
    long FirstFrame,
    long LastFrame,
    bool IsUnallocated)
{
    public long FrameCount => LastFrame >= FirstFrame ? LastFrame - FirstFrame + 1 : 0;
}

/// <summary>
/// Editable repart split plan and its derived ranges.
/// </summary>
public sealed class RepartPlanM
{
    public Guid PlanId { get; init; } = Guid.NewGuid();
    public string FfprobePath { get; init; } = string.Empty;
    public string ReferenceRawJson { get; init; } = string.Empty;
    public RepartVideoFormatSignature? FormatSignature { get; init; }
    public int FrameRateNumerator { get; init; }
    public int FrameRateDenominator { get; init; }
    public long TotalFrames { get; init; }
    public bool IsSingleVideoImport { get; init; }
    public List<RepartSourceM> Sources { get; init; } = [];
    public List<RepartOutputSegmentM> Outputs { get; init; } = [];
    public List<RepartDividerM> Dividers { get; init; } = [];

    [JsonIgnore]
    public FrameRateValue FrameRateValue => FrameRateNumerator > 0 && FrameRateDenominator > 0
        ? FrameRateValue.Rational(FrameRateNumerator, FrameRateDenominator)
        : FrameRateValue.Unknown;

    public bool IsConfigured =>
        Sources.Count > 0 && Outputs.Count > 0 && TotalFrames > 0 &&
        FrameRateValue.IsKnown;

    public double FrameRate => FrameRateValue.IsKnown
        ? FrameRateValue.ToDouble()
        : 0d;

    public double TotalSeconds => FrameRateValue.IsKnown
        ? (double)TotalFrames * FrameRateDenominator / FrameRateNumerator
        : 0d;

    public RepartPlanM Clone() => new()
    {
        PlanId = PlanId,
        FfprobePath = FfprobePath,
        ReferenceRawJson = ReferenceRawJson,
        FormatSignature = FormatSignature,
        FrameRateNumerator = FrameRateNumerator,
        FrameRateDenominator = FrameRateDenominator,
        TotalFrames = TotalFrames,
        IsSingleVideoImport = IsSingleVideoImport,
        Sources = [.. Sources],
        Outputs = [.. Outputs],
        Dividers = [.. Dividers]
    };

    public IReadOnlyList<RepartTimelineRangeM> BuildTimelineRanges(
        IEnumerable<RepartOutputSegmentM> outputs,
        long totalFrames)
    {
        var ranges = new List<RepartTimelineRangeM>();
        long cursor = 0;
        foreach (RepartOutputSegmentM output in outputs.OrderBy(output => output.FirstFrame))
        {
            if (output.FirstFrame > cursor)
                ranges.Add(new RepartTimelineRangeM(null, string.Empty, cursor, output.FirstFrame - 1, true));
            ranges.Add(new RepartTimelineRangeM(output.Id, output.BaseName, output.FirstFrame, output.LastFrame, false));
            cursor = output.LastFrame + 1;
        }
        if (cursor < totalFrames)
            ranges.Add(new RepartTimelineRangeM(null, string.Empty, cursor, totalFrames - 1, true));
        return ranges;
    }
}
