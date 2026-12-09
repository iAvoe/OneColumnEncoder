using OneColumnEncoder.Models.Lang;
using OneColumnEncoder.ViewModels;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;

namespace OneColumnEncoder.Components;

/// <summary>
/// Row 3: input sources drawn proportionally to their frame counts. Sources
/// are reordered with the sort buttons in the left label bar; each block exposes
/// an × remove affordance. No drag reordering.
/// </summary>
public sealed class RepartSourceTrack : RepartTrackControlBase
{
    private readonly List<(Rect Hit, RepartSrcItemVM Source)> _removeHits = [];

    public RepartSourceTrack()
    {
        ClipToBounds = true;
    }

    protected override void OnRender(DrawingContext dc)
    {
        double width = ActualWidth;
        double height = ActualHeight;
        if (width <= 0d || height <= 0d) return;

        _removeHits.Clear();
        dc.DrawRectangle(RepartTrackTheme.TrackBackground, null, new Rect(0d, 0d, width, height));

        RepartConfVM? vm = Vm;
        if (vm == null || vm.TotalFrames <= 0)
        {
            FillRect(dc, RepartTrackTheme.Separator, 0d, height - 2d, width, 2d);
            return;
        }

        dc.PushClip(new RectangleGeometry(new Rect(0d, 0d, width, height)));

        foreach (RepartSrcItemVM source in vm.Sources)
        {
            double x1 = BoundaryX(source.FirstFrame);
            double x2 = BoundaryX(source.LastFrame + 1);
            double left = Math.Max(0d, x1);
            double right = Math.Min(width, x2);
            double visible = right - left;
            if (visible <= 0d) continue;

            (Brush top, Brush body) = RepartTrackTheme.SourceColors(source.FilePath);
            FillRect(dc, body, left, 0d, visible, height - 2d);
            FillRect(dc, top, left, 0d, visible, 4d);

            if (right < width)
                FillRect(dc, RepartTrackTheme.Separator, Math.Round(right) - 1d, 0d, 1d, height - 2d);

            bool showName = visible >= 34d;
            bool showFrame = visible >= 64d;
            bool showTimestamp = visible >= 98d;
            bool showCount = visible >= 150d;
            bool showRemove = visible >= 26d;

            double textLeft = Math.Max(left + 5d, 5d);
            double textRight = Math.Min(right, width) - 5d;
            double removeLeft = textRight - 16d;

            if (showRemove)
            {
                Rect hit = new(removeLeft, 5d, 18d, 18d);
                _removeHits.Add((hit, source));
                DrawTextRight(
                    dc,
                    "×",
                    textRight,
                    4d,
                    13d,
                    vm.CanRemoveSource ? RepartTrackTheme.Secondary : RepartTrackTheme.Disabled,
                    monospace: true);
            }

            if (showName)
            {
                double nameMax = Math.Max(0d, (showRemove ? removeLeft - 2d : textRight) - textLeft);
                if (nameMax >= 12d)
                {
                    DrawText(
                        dc,
                        source.Name,
                        textLeft,
                        8d,
                        11.5d,
                        RepartTrackTheme.Primary,
                        monospace: true,
                        maxWidth: nameMax);
                }
            }

            if (showFrame)
            {
                DrawText(
                    dc,
                    source.FirstFrame.ToString("N0"),
                    textLeft,
                    height - 29d,
                    9.5d,
                    RepartTrackTheme.Primary,
                    monospace: true,
                    maxWidth: Math.Max(10d, textRight - textLeft));
            }

            if (showTimestamp)
            {
                DrawText(
                    dc,
                    TimestampForFrame(source.FirstFrame),
                    textLeft,
                    height - 17d,
                    9.5d,
                    RepartTrackTheme.Secondary,
                    monospace: true,
                    maxWidth: Math.Max(10d, textRight - textLeft));
            }

            if (showCount)
            {
                DrawTextRight(
                    dc,
                    $"{source.FrameCount:N0} {RepartLangProvider.Current["FrameFormat"]}",
                    textRight,
                    height - 17d,
                    9.5d,
                    RepartTrackTheme.Secondary,
                    monospace: true,
                    maxWidth: Math.Max(10d, visible - 10d));
            }
        }

        dc.Pop();
        FillRect(dc, RepartTrackTheme.Separator, 0d, height - 2d, width, 2d);
    }

    protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e)
    {
        if (Vm is not { } vm) return;

        Point point = e.GetPosition(this);
        foreach ((Rect hit, RepartSrcItemVM source) in _removeHits)
        {
            if (!hit.Contains(point)) continue;
            if (vm.CanRemoveSource)
                vm.RemoveSourceCommand.Execute(source);
            e.Handled = true;
            return;
        }
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        Point point = e.GetPosition(this);
        bool overRemove = Vm is { CanRemoveSource: true }
            && _removeHits.Any(hit => hit.Hit.Contains(point));
        Cursor = overRemove ? Cursors.Hand : Cursors.Arrow;
    }
}
