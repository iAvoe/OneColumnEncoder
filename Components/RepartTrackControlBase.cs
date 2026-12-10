using OneColumnEncoder.Pipeline;
using OneColumnEncoder.ViewModels;
using System.ComponentModel;
using System.Windows;
using System.Windows.Media;

namespace OneColumnEncoder.Components;

/// <summary>
/// Base for the flat, owner-drawn repart tracks. Keeps the shared viewport
/// mapping and redraw subscription in one place.
/// </summary>
public abstract class RepartTrackControlBase : FrameworkElement
{
    // One frozen mask brush per glyph, so owner-drawn icons can be tinted like
    // their XAML counterparts without allocating on every render.
    private static readonly Dictionary<ImageSource, ImageBrush> _iconMasks = [];

    private RepartConfVM? _subscribedVm;

    protected RepartTrackControlBase()
    {
        SnapsToDevicePixels = true;
        UseLayoutRounding = true;
        Focusable = false;
        TextOptions.SetTextFormattingMode(this, TextFormattingMode.Display);
        
        DataContextChanged += (_, _) =>
        {
            UpdateSubscription();
            InvalidateVisual();
        };
        Loaded += (_, _) =>
        {
            UpdateSubscription();
            InvalidateVisual();
        };
        Unloaded += (_, _) => Unsubscribe();
    }

    protected RepartConfVM? Vm => DataContext as RepartConfVM;
    protected long TotalFrames => Vm?.TotalFrames ?? 0;
    protected double PixelsPerDip => VisualTreeHelper.GetDpi(this).PixelsPerDip;

    /// <summary>Full-timeline ratio for a boundary (frame + 1).</summary>
    protected double FullBoundaryRatio(long boundary) =>
        TotalFrames > 0 ? boundary / (double)TotalFrames : 0d;

    /// <summary>Viewport ratio for a boundary (frame + 1).</summary>
    protected double BoundaryRatio(long boundary)
    {
        RepartConfVM? vm = Vm;
        if (vm == null || TotalFrames <= 0) return 0d;
        double width = Math.Max(1e-6, vm.ViewWidth);
        return (FullBoundaryRatio(boundary) - vm.ViewStart) / width;
    }

    protected double BoundaryX(long boundary) =>
        BoundaryRatio(boundary) * ActualWidth;

    protected double FullBoundaryX(long boundary) =>
        FullBoundaryRatio(boundary) * ActualWidth;

    protected string TimestampForFrame(long frame)
    {
        double frameRate = Vm?.FrameRate ?? 0d;
        return frameRate > 0d
            ? EncodingPipeline.FormatTimestamp(TimeSpan.FromSeconds(frame / frameRate))
            : "00:00:00.000";
    }

    protected void DrawText(
        DrawingContext dc,
        string? text,
        double x,
        double y,
        double size,
        Brush brush,
        bool monospace = false,
        bool bold = false,
        double maxWidth = 0d)
    {
        if (string.IsNullOrEmpty(text)) return;
        FormattedText formatted = RepartTrackTheme.Text(
            text,
            size,
            brush,
            monospace,
            bold,
            maxWidth,
            TextAlignment.Left,
            PixelsPerDip);
        dc.DrawText(formatted, new Point(x, y));
    }

    protected void DrawTextRight(
        DrawingContext dc,
        string? text,
        double right,
        double y,
        double size,
        Brush brush,
        bool monospace = false,
        bool bold = false,
        double maxWidth = 0d)
    {
        RepartTrackTheme.DrawRightAligned(
            dc,
            text,
            right,
            y,
            size,
            brush,
            monospace,
            bold,
            maxWidth,
            PixelsPerDip);
    }

    protected double Measure(
        string? text,
        double size,
        bool monospace = false,
        bool bold = false) =>
        RepartTrackTheme.MeasureText(text, size, monospace, bold, PixelsPerDip);

    protected void FillRect(DrawingContext dc, Brush brush, double x, double y, double width, double height)
    {
        if (width <= 0d || height <= 0d) return;
        dc.DrawRectangle(brush, null, new Rect(x, y, width, height));
    }

    /// <summary>
    /// Draws an SvgIconProvider glyph as a tinted square, mirroring the
    /// Rectangle + OpacityMask idiom the XAML buttons use.
    /// </summary>
    protected void DrawIcon(DrawingContext dc, ImageSource icon, double x, double y, double size, Brush brush)
    {
        if (size <= 0d) return;

        if (!_iconMasks.TryGetValue(icon, out ImageBrush? mask))
        {
            mask = new ImageBrush(icon) { Stretch = Stretch.Uniform };
            mask.Freeze();
            _iconMasks[icon] = mask;
        }

        dc.PushOpacityMask(mask);
        dc.DrawRectangle(brush, null, new Rect(x, y, size, size));
        dc.Pop();
    }

    private void UpdateSubscription()
    {
        RepartConfVM? vm = Vm;
        if (ReferenceEquals(vm, _subscribedVm)) return;
        Unsubscribe();
        if (vm == null) return;
        _subscribedVm = vm;
        vm.PropertyChanged += OnVmPropertyChanged;
        InvalidateVisual();
    }

    private void Unsubscribe()
    {
        if (_subscribedVm == null) return;
        _subscribedVm.PropertyChanged -= OnVmPropertyChanged;
        _subscribedVm = null;
    }

    private void OnVmPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        switch (e.PropertyName)
        {
            case nameof(RepartConfVM.TimelineRevision):
            case nameof(RepartConfVM.SelectedDivider):
            case nameof(RepartConfVM.ZoomLevel):
            case nameof(RepartConfVM.ZoomPercent):
            case nameof(RepartConfVM.ViewStart):
            case nameof(RepartConfVM.ViewWidth):
            case nameof(RepartConfVM.ViewEnd):
            case nameof(RepartConfVM.CanRemoveSource):
            case nameof(RepartConfVM.CurrentDividerKind):
                InvalidateVisual();
                break;
        }
    }
}
