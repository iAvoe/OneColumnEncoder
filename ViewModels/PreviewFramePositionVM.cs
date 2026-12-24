namespace OneColumnEncoder.ViewModels;

/// <summary>
/// Frame range and frame position of one preview column, shared by every frame server previewer of
/// a window. AviSynth, VapourSynth and FFmpeg all serve the same source, so the frame slider of the
/// selected tab carries the same position and the same tick labels whichever tab is showing: a tab
/// switch can no longer drop the thumb to a position nobody asked for.
/// </summary>
public class PreviewFramePositionVM : BaseVM
{
    private int _currentFrame;
    public int CurrentFrame
    {
        get => _currentFrame;
        set => SetFrame(value);
    }

    /// <summary>Same number as CurrentFrame, the name the frame slider binds to.</summary>
    public int PreviewPositionSeconds
    {
        get => CurrentFrame;
        set => SetFrame(value);
    }

    private int _totalFrames = 1;
    public int TotalFrames
    {
        get => _totalFrames;
        private set => SetProperty(ref _totalFrames, value);
    }

    private int _maxPositionSeconds;
    public int MaxPositionSeconds
    {
        get => _maxPositionSeconds;
        private set => SetProperty(ref _maxPositionSeconds, value);
    }

    public ObservableCollection<string> PositionTickLabels { get; } = [];

    /// <summary>True once a frame count was applied, so the range is no longer the empty placeholder.</summary>
    public bool HasFrameRange { get; private set; }

    /// <summary>True when a preview reported the frame count, which outranks what the host believes.</summary>
    public bool IsRangeAuthoritative { get; private set; }

    /// <summary>True once a frame was picked, by a preview, by the user or by the first middle frame.</summary>
    public bool HasPlacedFrame { get; private set; }

    /// <summary>
    /// Applies a frame count: the range and its tick labels follow it, and a position that was never
    /// picked lands on the middle frame, the frame the first preview shows.
    /// </summary>
    /// <param name="authoritative">Set by a preview: the frame count it reports outranks the host's.</param>
    public void ApplyFrameCount(int frameCount, bool authoritative = false)
    {
        int frames = Math.Clamp(frameCount > 0 ? frameCount : 1, 1, int.MaxValue);
        if (HasFrameRange && frames == TotalFrames && authoritative == IsRangeAuthoritative) return;

        TotalFrames = frames;
        MaxPositionSeconds = Math.Max(0, TotalFrames - 1);
        HasFrameRange = true;
        IsRangeAuthoritative = IsRangeAuthoritative || authoritative;
        BuildPositionTickLabels(MaxPositionSeconds);

        if (!HasPlacedFrame)
        {
            // Nothing picked yet: offer the middle frame, but only once a real range exists, so a
            // still unknown frame count does not spend the one placement on frame 0.
            if (MaxPositionSeconds > 0)
            {
                HasPlacedFrame = true;
                SetFrame(MaxPositionSeconds / 2);
            }
        }
        else if (_currentFrame > MaxPositionSeconds)
            SetFrame(MaxPositionSeconds);
    }

    /// <summary>Picks a frame explicitly, which also stops the next frame count from recentring.</summary>
    public void MoveTo(int frame)
    {
        HasPlacedFrame = true;
        SetFrame(frame);
    }

    private void SetFrame(int frame)
    {
        int clamped = Math.Clamp(frame, 0, Math.Max(0, TotalFrames - 1));
        if (SetProperty(ref _currentFrame, clamped, nameof(CurrentFrame)))
            OnPropertyChanged(nameof(PreviewPositionSeconds));
    }

    private void BuildPositionTickLabels(int maxFrame)
    {
        PositionTickLabels.Clear();
        double safeMax = Math.Max(1d, maxFrame);
        for (int i = 0; i <= 4; i++)
            PositionTickLabels.Add(Math.Round(safeMax * i / 4d).ToString(CultureInfo.InvariantCulture));
    }
}
