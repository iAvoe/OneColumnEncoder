namespace OneColumnEncoder.ViewModels;

/// <summary>
/// Fixing image centering issue for the first image rendered in XxxPreviewerPanel
/// </summary>
/// <remarks>
/// ImgPreviewer.xaml.cs casts DataContext to IPreviewViewModel, so every preview view model
/// hosted next to an ImgPreviewer must implement it: when the cast returned null,
/// no PropertyChanged subscription was ever established,
/// QueueFitImage() was never called and the first image rendered at (0,0)
/// </remarks>
public interface IPreviewViewModel : INotifyPropertyChanged
{
    bool IsFitMode { get; }
    bool IsBusy { get; }

    /// <summary>
    /// Video frame width known before the first preview starts (from ffprobe), 0 when unknown.
    /// ImgPreviewer uses it to choose the initial zoom level: 100% when the frame fits the
    /// viewport, Fit when the frame is larger than the viewport.
    /// </summary>
    int PreviewFrameWidth { get; }

    /// <summary>
    /// Video frame height known before the first preview starts (from ffprobe), 0 when unknown.
    /// </summary>
    int PreviewFrameHeight { get; }

    /// <summary>
    /// Watermark shown over the empty half of the A/B view, before the source frame is rendered.
    /// Wording belongs to the host view model, ImgPreviewer never decides it itself, so a host
    /// that compares something other than an encode can label it the way the user expects.
    /// </summary>
    string LeftWatermarkText { get; }

    /// <summary>
    /// Watermark shown over the empty half of the A/B view, before the compared frame is rendered,
    /// "ENCODE" for an encoder preview, "RESULT" for a filter/frame server preview.
    /// </summary>
    string RightWatermarkText { get; }

    /// <summary>Label of the temporary screen brightness slider inside the previewer control bar.</summary>
    string ScreenBrightnessLabel { get; }

    /// <summary>Tooltip shown when hardware brightness control is unavailable on the current monitors.</summary>
    string ScreenBrightnessUnsupportedHint { get; }

    void SetFitMode(bool isFitMode);
    void SetZoomPercent(int percent);
}
