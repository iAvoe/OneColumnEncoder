using OneColumnEncoder.RepartManagement;
using OneColumnEncoder.ViewModels;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;

namespace OneColumnEncoder.Components;

/// <summary>
/// Row 4: the complete timeline thumbnail with source boundaries, masks,
/// divider ticks, and the yellow viewport. Click or drag to pan the viewport.
/// </summary>
public sealed class RepartOverviewBar : RepartTrackControlBase
{
    private bool _dragging;
    private double _grabOffsetRatio;

    public RepartOverviewBar()
    {
        Cursor = Cursors.SizeWE;
        ToolTip = null;
    }

    protected override void OnRender(DrawingContext dc)
    {
        double width = ActualWidth;
        double height = ActualHeight;
        if (width <= 0d || height <= 0d) return;

        dc.DrawRectangle(RepartTrackTheme.TrackBackground, null, new Rect(0d, 0d, width, height));

        RepartConfVM? vm = Vm;
        if (vm == null || vm.TotalFrames <= 1)
        {
            DrawSeparators(dc, height, width);
            return;
        }

        dc.PushClip(new RectangleGeometry(new Rect(0d, 0d, width, height)));

        for (int i = 1; i < vm.Sources.Count; i++)
        {
            double x = FullBoundaryX(vm.Sources[i].FirstFrame);
            FillRect(dc, RepartTrackTheme.SeparatorSoft, Math.Round(x), 0d, 1d, height);
        }

        foreach (RepartMaskRangeM mask in vm.MaskRanges)
        {
            double x1 = FullBoundaryX(mask.FirstFrame);
            double x2 = FullBoundaryX(mask.LastFrame + 1);
            dc.PushOpacity(0.92d);
            dc.DrawRectangle(RepartTrackTheme.MaskStripes, null, new Rect(x1, 0d, Math.Max(0d, x2 - x1), height));
            dc.Pop();
        }

        foreach (RepartDividerItemVM divider in vm.DividerItems)
        {
            double x = FullBoundaryX(divider.Frame + 1);
            Brush color = divider.IsDragConflict
                ? RepartTrackTheme.ConflictColor
                : RepartTrackTheme.ColorFor(divider.Kind, divider.IsValid);
            double tickWidth = divider.IsSelected ? 3d : 2d;
            FillRect(dc, color, Math.Round(x - tickWidth / 2d), 5d, tickWidth, height - 13d);

            if (divider.IsSelected)
                FillRect(dc, RepartTrackTheme.Yellow, Math.Round(x - 3d), height - 8d, 6d, 3d);
        }

        double viewX1 = vm.ViewStart * width;
        double viewX2 = vm.ViewEnd * width;
        if (viewX1 > 0d) FillRect(dc, RepartTrackTheme.Dim, 0d, 0d, viewX1, height);
        if (viewX2 < width) FillRect(dc, RepartTrackTheme.Dim, viewX2, 0d, width - viewX2, height);

        if (vm.ZoomLevel > 1 || vm.ViewStart > 0d || vm.ViewEnd < 1d)
        {
            Pen border = new(RepartTrackTheme.Yellow, 2d);
            border.Freeze();
            dc.DrawRectangle(null, border, new Rect(
                viewX1 + 1d,
                1d,
                Math.Max(0d, viewX2 - viewX1 - 2d),
                height - 2d));
        }

        dc.Pop();
        DrawSeparators(dc, height, width);
    }

    private static void DrawSeparators(DrawingContext dc, double height, double width)
    {
        dc.DrawRectangle(RepartTrackTheme.Separator, null, new Rect(0d, height - 2d, width, 2d));
    }

    protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
    {
        if (Vm is not { TotalFrames: > 1 } vm || ActualWidth <= 0d) return;

        double ratio = Math.Clamp(e.GetPosition(this).X / ActualWidth, 0d, 1d);
        if (ratio >= vm.ViewStart && ratio <= vm.ViewEnd)
        {
            _grabOffsetRatio = ratio - vm.ViewStart;
        }
        else
        {
            _grabOffsetRatio = vm.ViewWidth / 2d;
            vm.ViewStart = ratio - _grabOffsetRatio;
        }

        _dragging = true;
        CaptureMouse();
        e.Handled = true;
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        if (!_dragging || e.LeftButton != MouseButtonState.Pressed || Vm is not { } vm || ActualWidth <= 0d)
            return;

        double ratio = Math.Clamp(e.GetPosition(this).X / ActualWidth, 0d, 1d);
        vm.ViewStart = ratio - _grabOffsetRatio;
    }

    protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e)
    {
        if (!_dragging) return;
        _dragging = false;
        ReleaseMouseCapture();
        e.Handled = true;
    }

    protected override void OnLostMouseCapture(MouseEventArgs e)
    {
        _dragging = false;
        base.OnLostMouseCapture(e);
    }
}
