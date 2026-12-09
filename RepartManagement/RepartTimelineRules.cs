using OneColumnEncoder.Models;

namespace OneColumnEncoder.RepartManagement;

/// <summary>
/// One masked range on the virtual timeline. Both ends are inclusive frames.
/// </summary>
public readonly record struct RepartMaskRangeM(long FirstFrame, long LastFrame)
{
    public long FrameCount => LastFrame >= FirstFrame ? LastFrame - FirstFrame + 1 : 0;

    public bool Contains(long frame) => frame >= FirstFrame && frame <= LastFrame;
}

/// <summary>
/// One divider after validity resolution.
/// </summary>
public readonly record struct RepartResolvedDividerM(RepartDividerM Divider, bool IsValid);

/// <summary>
/// One output range before it is turned into a persisted output segment.
/// </summary>
public readonly record struct RepartFrameRangeM(long FirstFrame, long LastFrame)
{
    public long FrameCount => LastFrame >= FirstFrame ? LastFrame - FirstFrame + 1 : 0;
}

/// <summary>
/// Resolved divider state for drawing and output generation.
/// </summary>
public sealed class RepartTimelineResolution
{
    public static RepartTimelineResolution Empty { get; } = new([], [], []);

    public RepartTimelineResolution(
        IReadOnlyList<RepartResolvedDividerM> dividers,
        IReadOnlyList<RepartMaskRangeM> maskRanges,
        IReadOnlyList<RepartFrameRangeM> outputRanges)
    {
        Dividers = dividers;
        MaskRanges = maskRanges;
        OutputRanges = outputRanges;
    }

    public IReadOnlyList<RepartResolvedDividerM> Dividers { get; }
    public IReadOnlyList<RepartMaskRangeM> MaskRanges { get; }
    public IReadOnlyList<RepartFrameRangeM> OutputRanges { get; }

    public bool IsMasked(long frame) =>
        MaskRanges.Any(range => range.Contains(frame));
}

/// <summary>
/// Shared timeline semantics for the divider editor and output generation.
/// </summary>
public static class RepartTimelineRules
{
    public static RepartTimelineResolution Resolve(
        IEnumerable<RepartDividerM> dividers,
        long totalFrames)
    {
        if (totalFrames <= 1)
            return RepartTimelineResolution.Empty;

        List<RepartDividerM> candidates = [.. dividers
            .Where(divider => divider.Frame >= 0 && divider.Frame < totalFrames - 1)
            .OrderBy(divider => divider.Frame)
            .ThenBy(divider => divider.Id)];

        if (candidates.Count == 0)
        {
            return new RepartTimelineResolution(
                [],
                [],
                totalFrames > 0 ? [new RepartFrameRangeM(0, totalFrames - 1)] : []);
        }

        Dictionary<Guid, bool> validById = candidates.ToDictionary(divider => divider.Id, _ => true);

        // Consecutive same-direction ripple lines: only the outermost one stays
        // effective. Right-ripples keep the left side, so the leftmost one wins;
        // left-ripples keep the right side, so the rightmost one wins.
        List<RepartDividerM> rippleDividers = [.. candidates.Where(IsRipple)];
        for (int index = 0; index < rippleDividers.Count;)
        {
            RepartDividerKind kind = rippleDividers[index].Kind;
            int runEnd = index;
            while (runEnd + 1 < rippleDividers.Count && rippleDividers[runEnd + 1].Kind == kind)
                runEnd++;

            if (kind == RepartDividerKind.RippleRightDelete)
            {
                for (int invalid = index + 1; invalid <= runEnd; invalid++)
                    validById[rippleDividers[invalid].Id] = false;
            }
            else
            {
                for (int invalid = index; invalid < runEnd; invalid++)
                    validById[rippleDividers[invalid].Id] = false;
            }

            index = runEnd + 1;
        }

        List<RepartDividerM> validRipples = [.. rippleDividers.Where(divider => validById[divider.Id])];
        List<RepartMaskRangeM> maskRanges = [];

        foreach (RepartDividerM ripple in validRipples)
        {
            if (ripple.Kind == RepartDividerKind.RippleRightDelete)
            {
                long start = ripple.Frame + 1;
                long end = totalFrames - 1;
                RepartDividerM? nextLeft = validRipples.FirstOrDefault(candidate =>
                    candidate.Frame > ripple.Frame && candidate.Kind == RepartDividerKind.RippleLeftDelete);
                if (nextLeft != null)
                    end = nextLeft.Frame;
                if (start <= end)
                    maskRanges.Add(new RepartMaskRangeM(start, end));
            }
            else
            {
                long start = 0;
                long end = ripple.Frame;
                RepartDividerM? previousRight = validRipples.LastOrDefault(candidate =>
                    candidate.Frame < ripple.Frame && candidate.Kind == RepartDividerKind.RippleRightDelete);
                if (previousRight != null)
                    start = previousRight.Frame + 1;
                if (start <= end)
                    maskRanges.Add(new RepartMaskRangeM(start, end));
            }
        }

        maskRanges = MergeRanges(maskRanges);

        // A line inside a mask is shown, but greyed out and ignored by outputs.
        List<RepartResolvedDividerM> resolved = [];
        foreach (RepartDividerM divider in candidates)
        {
            bool valid = validById[divider.Id]
                && !maskRanges.Any(range => range.Contains(divider.Frame));
            resolved.Add(new RepartResolvedDividerM(divider, valid));
        }

        List<RepartFrameRangeM> keptRanges = BuildKeptRanges(maskRanges, totalFrames);
        List<RepartFrameRangeM> outputRanges = BuildOutputRanges(
            keptRanges,
            resolved.Where(item => item.IsValid && item.Divider.Kind == RepartDividerKind.Split)
                .Select(item => item.Divider.Frame)
                .OrderBy(frame => frame));

        return new RepartTimelineResolution(resolved, maskRanges, outputRanges);
    }

    /// <summary>
    /// Rebuilds FirstFrame/LastFrame for an ordered source list.
    /// </summary>
    public static List<RepartSourceM> RebuildSourceRanges(
        IEnumerable<RepartSourceM> orderedSources)
    {
        List<RepartSourceM> sources = [];
        long cursor = 0;
        foreach (RepartSourceM source in orderedSources)
        {
            long frameCount = Math.Max(0, source.FrameCount);
            sources.Add(source with
            {
                FirstFrame = cursor,
                LastFrame = cursor + frameCount - 1,
                TotalFrames = frameCount
            });
            cursor += frameCount;
        }
        return sources;
    }

    /// <summary>
    /// Moves dividers with the picture they preserve:
    /// right-ripples follow their left source, every other type follows its right source.
    /// Dividers belonging to a removed source disappear.
    /// </summary>
    public static List<RepartDividerM> RemapDividersForSourceOrder(
        IReadOnlyList<RepartSourceM> previousSources,
        IReadOnlyList<RepartSourceM> nextSources,
        IEnumerable<RepartDividerM> dividers)
    {
        if (previousSources.Count == 0 || nextSources.Count == 0)
            return [];

        Dictionary<string, RepartSourceM> nextByPath = [];
        foreach (RepartSourceM source in nextSources)
            nextByPath[source.FilePath] = source;

        long nextTotalFrames = nextSources.Sum(source => Math.Max(0, source.FrameCount));
        List<RepartDividerM> remapped = [];

        foreach (RepartDividerM divider in dividers)
        {
            bool anchorsLeftSource = divider.Kind == RepartDividerKind.RippleRightDelete;
            long anchorFrame = anchorsLeftSource ? divider.Frame : divider.Frame + 1;

            RepartSourceM? oldSource = previousSources.FirstOrDefault(source =>
                anchorFrame >= source.FirstFrame && anchorFrame <= source.LastFrame);
            if (oldSource == null || !nextByPath.TryGetValue(oldSource.FilePath, out RepartSourceM? newSource))
                continue;

            long offset = anchorFrame - oldSource.FirstFrame;
            long newAnchorFrame = newSource.FirstFrame + offset;
            long newFrame = anchorsLeftSource ? newAnchorFrame : newAnchorFrame - 1;

            if (newFrame < 0 || newFrame >= nextTotalFrames - 1)
                continue;

            remapped.Add(divider with { Frame = newFrame });
        }

        // Reordering can collapse multiple lines onto one source boundary.
        // Keep one line per frame/kind to avoid inseparable duplicates.
        return [.. remapped
            .GroupBy(divider => (divider.Frame, divider.Kind))
            .Select(group => group.First())
            .OrderBy(divider => divider.Frame)
            .ThenBy(divider => divider.Kind)];
    }

    private static bool IsRipple(RepartDividerM divider) =>
        divider.Kind is RepartDividerKind.RippleRightDelete or RepartDividerKind.RippleLeftDelete;

    private static List<RepartMaskRangeM> MergeRanges(List<RepartMaskRangeM> ranges)
    {
        if (ranges.Count <= 1) return ranges;

        List<RepartMaskRangeM> merged = [];
        foreach (RepartMaskRangeM range in ranges.OrderBy(range => range.FirstFrame))
        {
            if (merged.Count == 0)
            {
                merged.Add(range);
                continue;
            }

            RepartMaskRangeM previous = merged[^1];
            if (range.FirstFrame <= previous.LastFrame + 1)
                merged[^1] = previous with { LastFrame = Math.Max(previous.LastFrame, range.LastFrame) };
            else
                merged.Add(range);
        }
        return merged;
    }

    private static List<RepartFrameRangeM> BuildKeptRanges(
        IReadOnlyList<RepartMaskRangeM> masks,
        long totalFrames)
    {
        List<RepartFrameRangeM> kept = [];
        long cursor = 0;
        foreach (RepartMaskRangeM mask in masks)
        {
            if (mask.FirstFrame > cursor)
                kept.Add(new RepartFrameRangeM(cursor, mask.FirstFrame - 1));
            cursor = Math.Max(cursor, mask.LastFrame + 1);
        }
        if (cursor < totalFrames)
            kept.Add(new RepartFrameRangeM(cursor, totalFrames - 1));
        return kept;
    }

    private static List<RepartFrameRangeM> BuildOutputRanges(
        IReadOnlyList<RepartFrameRangeM> keptRanges,
        IEnumerable<long> splitFrames)
    {
        List<long> splits = [.. splitFrames];
        List<RepartFrameRangeM> outputs = [];

        foreach (RepartFrameRangeM kept in keptRanges)
        {
            long cursor = kept.FirstFrame;
            foreach (long split in splits)
            {
                if (split < cursor || split > kept.LastFrame)
                    continue;

                outputs.Add(new RepartFrameRangeM(cursor, split));
                cursor = split + 1;
            }

            if (cursor <= kept.LastFrame)
                outputs.Add(new RepartFrameRangeM(cursor, kept.LastFrame));
        }

        return outputs;
    }
}
