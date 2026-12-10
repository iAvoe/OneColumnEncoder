using OneColumnEncoder.Models;
using OneColumnEncoder.Models.Lang;
using OneColumnEncoder.RepartManagement;
using OneColumnEncoder.ViewModels;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;

namespace OneColumnEncoder.Components;

/// <summary>
/// Row 3: output segments plus the divider handle band. Double-click inserts
/// the active tool, single-click selects, drag moves, right-click opens the
/// line's kind and delete menu.
/// </summary>
public sealed class RepartOutputTrack : RepartTrackControlBase
{
    private const double HandleHeight = 18d;
    private const double HitSlop = 6d;

    private static readonly RepartDividerKind[] KindMenuOrder =
    [
        RepartDividerKind.Split,
        RepartDividerKind.RippleLeftDelete,
        RepartDividerKind.RippleRightDelete,
        RepartDividerKind.Chapter
    ];

    private RepartDividerItemVM? _dragDivider;
    private bool _mouseDown;
    private bool _dragging;
    private double _dragStartX;
    private double _pointerOffset;

    public RepartOutputTrack()
    {
        ClipToBounds = true;
    }

    protected override void OnRender(DrawingContext dc)
    {
        double width = ActualWidth;
        double height = ActualHeight;
        if (width <= 0d || height <= 0d) return;

        dc.DrawRectangle(RepartTrackTheme.TrackBackground, null, new Rect(0d, 0d, width, height));
        dc.PushClip(new RectangleGeometry(new Rect(0d, 0d, width, height)));

        RepartConfVM? vm = Vm;
        if (vm == null || vm.TotalFrames <= 1)
        {
            DrawHandleBand(dc, width);
            dc.Pop();
            return;
        }

        double outputTop = HandleHeight;
        double outputHeight = Math.Max(0d, height - outputTop - 2d);
        DrawOutputSegments(dc, vm, outputTop, outputHeight, width, height);
        DrawMasks(dc, vm, outputTop, outputHeight, width);
        DrawHandleBand(dc, width);
        DrawDividers(dc, vm, height, width);
        dc.Pop();
    }

    private void DrawOutputSegments(
        DrawingContext dc,
        RepartConfVM vm,
        double outputTop,
        double outputHeight,
        double width,
        double height)
    {
        for (int index = 0; index < vm.Outputs.Count; index++)
        {
            RepartOutputItemVM output = vm.Outputs[index];
            double x1 = BoundaryX(output.Model.FirstFrame);
            double x2 = BoundaryX(output.Model.LastFrame + 1);
            double left = Math.Max(0d, x1);
            double right = Math.Min(width, x2);
            double visible = right - left;
            if (visible <= 0d) continue;

            Brush background = index % 2 == 0
                ? RepartTrackTheme.TrackBackground
                : RepartTrackTheme.TrackBackgroundAlt;
            FillRect(dc, background, left, outputTop, visible, outputHeight);
            if (right < width)
                FillRect(dc, RepartTrackTheme.SeparatorSoft, Math.Round(right) - 1d, outputTop, 1d, outputHeight);

            dc.PushClip(new RectangleGeometry(new Rect(left, outputTop, visible, outputHeight)));
            DrawOutputText(dc, output, left, right, visible, outputTop, height);
            dc.Pop();
        }
    }

    private void DrawOutputText(
        DrawingContext dc,
        RepartOutputItemVM output,
        double left,
        double right,
        double visible,
        double outputTop,
        double height)
    {
        double textLeft = Math.Max(left + 5d, 5d);
        double textRight = Math.Min(right, ActualWidth) - 5d;
        double nameMax = Math.Max(0d, textRight - textLeft);

        if (nameMax >= 30d)
        {
            (string line1, string line2) = SplitEpisodeName(output.Name);
            double fullWidth = Measure(output.Name, 11d, monospace: true);
            double line1Width = Measure(line1, 11d, monospace: true);
            double line2Width = line2.Length == 0 ? 0d : Measure(line2, 11d, monospace: true);

            double nameTop = outputTop + 3d;
            if (fullWidth <= nameMax)
            {
                DrawText(dc, output.Name, textLeft, nameTop, 11d, RepartTrackTheme.Primary, monospace: true);
            }
            else if (line2.Length > 0 && Math.Max(line1Width, line2Width) <= nameMax)
            {
                DrawText(dc, line1, textLeft, nameTop, 11d, RepartTrackTheme.Primary, monospace: true);
                DrawText(dc, line2, textLeft, nameTop + 12d, 11d, RepartTrackTheme.Primary, monospace: true);
            }
            else
            {
                DrawText(
                    dc,
                    output.Name,
                    textLeft,
                    nameTop,
                    11d,
                    RepartTrackTheme.Primary,
                    monospace: true,
                    maxWidth: nameMax);
            }
        }

        bool showFrame = visible >= 58d;
        bool showTimestamp = visible >= 94d;
        bool showCount = visible >= 148d;

        if (showFrame)
        {
            DrawText(
                dc,
                output.Model.FirstFrame.ToString("N0"),
                textLeft,
                height - 28d,
                9.5d,
                RepartTrackTheme.Primary,
                monospace: true,
                maxWidth: Math.Max(10d, textRight - textLeft));
        }

        if (showTimestamp)
        {
            DrawText(
                dc,
                TimestampForFrame(output.Model.FirstFrame),
                textLeft,
                height - 16d,
                9.5d,
                RepartTrackTheme.Secondary,
                monospace: true,
                maxWidth: Math.Max(10d, textRight - textLeft));
        }

        if (showCount)
        {
            DrawTextRight(
                dc,
                $"{output.Model.FrameCount:N0} {RepartLangProvider.Current["FrameFormat"]}",
                textRight,
                height - 16d,
                9.5d,
                RepartTrackTheme.Secondary,
                monospace: true,
                maxWidth: Math.Max(10d, visible - 10d));
        }
    }

    private void DrawMasks(
        DrawingContext dc,
        RepartConfVM vm,
        double outputTop,
        double outputHeight,
        double width)
    {
        foreach (RepartMaskRangeM mask in vm.MaskRanges)
        {
            double x1 = BoundaryX(mask.FirstFrame);
            double x2 = BoundaryX(mask.LastFrame + 1);
            double left = Math.Max(0d, x1);
            double right = Math.Min(width, x2);
            double visible = right - left;
            if (visible <= 0d) continue;

            dc.DrawRectangle(
                RepartTrackTheme.MaskStripes,
                null,
                new Rect(left, outputTop, visible, outputHeight));

            double labelWidth = Measure(RepartConfVM.MaskedAreaText, 10d);
            if (visible >= labelWidth + 10d)
            {
                FormattedText label = RepartTrackTheme.Text(
                    RepartConfVM.MaskedAreaText,
                    10d,
                    RepartTrackTheme.Secondary,
                    pixelsPerDip: PixelsPerDip);
                dc.DrawText(label, new Point(
                    left + (visible - label.WidthIncludingTrailingWhitespace) / 2d,
                    outputTop + (outputHeight - label.Height) / 2d));
            }
        }
    }

    private static void DrawHandleBand(DrawingContext dc, double width)
    {
        dc.DrawRectangle(
            RepartTrackTheme.LabelBackground,
            null,
            new Rect(0d, 0d, width, HandleHeight - 1d));
        dc.DrawRectangle(
            RepartTrackTheme.Separator,
            null,
            new Rect(0d, HandleHeight - 1d, width, 1d));
    }

    private void DrawDividers(DrawingContext dc, RepartConfVM vm, double height, double width)
    {
        // Lines that overlap another one during a drag are drawn last so the red
        // marker stays visible above the line it sits on.
        foreach (RepartDividerItemVM divider in vm.DividerItems)
        {
            if (!divider.IsDragConflict)
                DrawDivider(dc, divider, height, width);
        }
        foreach (RepartDividerItemVM divider in vm.DividerItems)
        {
            if (divider.IsDragConflict)
                DrawDivider(dc, divider, height, width);
        }
    }

    private void DrawDivider(DrawingContext dc, RepartDividerItemVM divider, double height, double width)
    {
        double x = BoundaryX(divider.Frame + 1);
        if (x < -HandleHeight || x > width + HandleHeight) return;

        Brush color = divider.IsDragConflict
            ? RepartTrackTheme.ConflictColor
            : RepartTrackTheme.ColorFor(divider.Kind, divider.IsValid);

        double handleLeft = Math.Round(x - HandleHeight / 2d);
        Rect handle = new(handleLeft, 0d, HandleHeight, HandleHeight - 1d);
        dc.DrawRectangle(RepartTrackTheme.LabelBackground, null, handle);

        Pen handleBorder = divider.IsSelected
            ? new Pen(RepartTrackTheme.Yellow, 2d)
            : new Pen(color, 1d);
        handleBorder.Freeze();
        Rect borderRect = divider.IsSelected
            ? new Rect(handleLeft + 1d, 1d, HandleHeight - 2d, HandleHeight - 3d)
            : new Rect(handleLeft + 0.5d, 0.5d, HandleHeight - 1d, HandleHeight - 2d);
        dc.DrawRectangle(null, handleBorder, borderRect);

        FormattedText symbol = RepartTrackTheme.Text(
            RepartTrackTheme.SymbolFor(divider.Kind),
            10.5d,
            color,
            pixelsPerDip: PixelsPerDip);
        dc.DrawText(symbol, new Point(
            handleLeft + (HandleHeight - symbol.WidthIncludingTrailingWhitespace) / 2d,
            2d));

        double thickness = divider.IsSelected ? 4d : 2d;
        Pen linePen = new(color, thickness);
        if (divider.Kind == RepartDividerKind.Chapter)
            linePen.DashStyle = new DashStyle([3d, 2d], 0d);
        linePen.Freeze();
        double lineX = Math.Round(x - thickness / 2d);
        dc.DrawLine(
            linePen,
            new Point(lineX + thickness / 2d, HandleHeight),
            new Point(lineX + thickness / 2d, height - 2d));

        if (divider.IsSelected)
            FillRect(dc, RepartTrackTheme.Yellow, Math.Round(x - 1d), height - 2d, 2d, 2d);
    }

    private RepartDividerItemVM? HitDivider(double x)
    {
        RepartConfVM? vm = Vm;
        if (vm == null) return null;

        RepartDividerItemVM? best = null;
        double bestDistance = HitSlop;
        foreach (RepartDividerItemVM divider in vm.DividerItems)
        {
            double distance = Math.Abs(x - BoundaryX(divider.Frame + 1));
            if (distance > bestDistance) continue;
            bestDistance = distance;
            best = divider;
        }
        return best;
    }

    protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
    {
        if (Vm is not { TotalFrames: > 1 } vm || ActualWidth <= 0d) return;

        Point point = e.GetPosition(this);
        RepartDividerItemVM? hit = HitDivider(point.X);

        if (e.ClickCount == 2)
        {
            if (hit != null)
            {
                vm.SelectDividerForInteraction(hit);
            }
            else if (vm.CanAddEpisode)
            {
                double ratio = vm.ViewStart + Math.Clamp(point.X / ActualWidth, 0d, 1d) * vm.ViewWidth;
                vm.AddDividerAtPosition(ratio);
            }

            e.Handled = true;
            return;
        }

        if (hit == null) return;

        // Suppress the preview during the gesture and select the grabbed line.
        vm.SetDraggingSelection(true);
        vm.SelectDividerForInteraction(hit);
        _dragDivider = hit;
        _mouseDown = true;
        _dragging = false;
        _dragStartX = point.X;
        _pointerOffset = point.X - BoundaryX(hit.Frame + 1);
        CaptureMouse();
        e.Handled = true;
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        if (Vm is not { } vm) return;

        Point point = e.GetPosition(this);
        if (_dragDivider != null && _mouseDown && e.LeftButton == MouseButtonState.Pressed)
        {
            if (!_dragging && Math.Abs(point.X - _dragStartX) >= 2d)
                _dragging = true;

            if (_dragging && ActualWidth > 0d)
            {
                double pointer = point.X - _pointerOffset;
                double ratio = vm.ViewStart + Math.Clamp(pointer / ActualWidth, 0d, 1d) * vm.ViewWidth;
                vm.MoveDividerToPosition(_dragDivider, ratio);
            }
            return;
        }

        Cursor = HitDivider(point.X) != null ? Cursors.SizeWE : Cursors.Arrow;
    }

    protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e)
    {
        if (_dragDivider == null) return;

        _dragDivider = null;
        _mouseDown = false;
        _dragging = false;
        ReleaseMouseCapture();
        if (Vm is { } vm)
        {
            vm.SetDraggingSelection(false);
            vm.EnsureDividerPreviewUpToDate();
        }
        e.Handled = true;
    }

    protected override void OnLostMouseCapture(MouseEventArgs e)
    {
        if (_dragDivider != null)
        {
            _dragDivider = null;
            _mouseDown = false;
            _dragging = false;
            if (Vm is { } vm)
            {
                vm.SetDraggingSelection(false);
                vm.EnsureDividerPreviewUpToDate();
            }
        }
        base.OnLostMouseCapture(e);
    }

    protected override void OnMouseRightButtonDown(MouseButtonEventArgs e)
    {
        if (Vm is not { } vm) return;

        RepartDividerItemVM? hit = HitDivider(e.GetPosition(this).X);
        if (hit == null) return;

        vm.SelectDividerForInteraction(hit);
        OpenDividerMenu(vm);
        e.Handled = true;
    }

    // Right-click menu: the line is already selected, so every entry reads its
    // availability from the current selection and kinds the line already has
    // stay disabled.
    private void OpenDividerMenu(RepartConfVM vm)
    {
        ContextMenu menu = new()
        {
            PlacementTarget = this,
            Placement = PlacementMode.Mouse
        };

        foreach (RepartDividerKind kind in KindMenuOrder)
        {
            RepartDividerKind captured = kind;
            bool canApply = vm.CanChangeSelectedDividerKind(captured);
            MenuItem item = new()
            {
                Header = $"{KindLabel(captured)}  {RepartTrackTheme.SymbolFor(captured)}",
                IsEnabled = canApply
            };
            item.Click += (_, _) => vm.ChangeSelectedDividerKind(captured);
            menu.Items.Add(item);
        }

        menu.Items.Add(new Separator());
        menu.Items.Add(new MenuItem
        {
            Header = RepartLangProvider.Current["DeleteDividerShort"],
            IsEnabled = vm.CanDeleteSelectedDivider,
            Command = vm.DeleteSelectedDividerCommand
        });

        menu.IsOpen = true;
    }

    private static string KindLabel(RepartDividerKind kind) => kind switch
    {
        RepartDividerKind.RippleLeftDelete => RepartLangProvider.Current["ChangeDividerKindRippleLeft"],
        RepartDividerKind.RippleRightDelete => RepartLangProvider.Current["ChangeDividerKindRippleRight"],
        RepartDividerKind.Chapter => RepartLangProvider.Current["ChangeDividerKindChapter"],
        _ => RepartLangProvider.Current["ChangeDividerKindSplit"]
    };

    private static (string Line1, string Line2) SplitEpisodeName(string name)
    {
        // 1cenc_rp_E01_2026-12-09 -> ("1cenc_rp_E01", "2026-12-09")
        int first = name.IndexOf('_');
        int second = first >= 0 ? name.IndexOf('_', first + 1) : -1;
        int third = second >= 0 ? name.IndexOf('_', second + 1) : -1;
        if (third > 0 && third < name.Length - 1)
            return (name[..third], name[(third + 1)..]);
        return (name, string.Empty);
    }
}
