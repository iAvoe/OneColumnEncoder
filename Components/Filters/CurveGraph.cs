using System.Windows;
using System.Windows.Input;
using System.Windows.Media;

namespace OneColumnEncoder.Components.Filters;

/// <summary>
/// Square coordinate graph: quarter grid, 45-degree baseline, left/bottom black-white
/// ramps, curve, control points, plus mouse and keyboard interaction.
/// Interaction follows GIMP (grab offset while dragging) and the FFmpeg point rules:
/// fixed endpoints, points never cross neighbors, arrow keys nudge by one level.
/// </summary>
public sealed class CurveGraph : FrameworkElement
{
    private const double Pad = 7;            // Outer margin so corner points stay fully drawn
    private const double BarSize = 12;       // Black/white ramp thickness
    private const double BarGap = 5;         // Gap between ramp and plot
    private const double PointSize = 8;
    private const double HitRadius = 8;
    private const double DragThreshold = 2;

    private static readonly Brush XRamp =
        Frozen(new LinearGradientBrush(Colors.Black, Colors.White, new Point(0, 0), new Point(1, 0)));
    private static readonly Brush YRamp =
        Frozen(new LinearGradientBrush(Colors.Black, Colors.White, new Point(0, 1), new Point(0, 0)));

    public static readonly DependencyProperty ModelProperty = DependencyProperty.Register(
        nameof(Model), typeof(CurveModel), typeof(CurveGraph),
        new FrameworkPropertyMetadata(null, OnModelPropertyChanged));

    public static readonly DependencyProperty SelectedPointProperty = DependencyProperty.Register(
        nameof(SelectedPoint), typeof(CurvePoint), typeof(CurveGraph),
        new FrameworkPropertyMetadata(
            null,
            FrameworkPropertyMetadataOptions.BindsTwoWayByDefault
            | FrameworkPropertyMetadataOptions.AffectsRender));

    private CurvePoint? _drag;
    private Point _pressAt;
    private Vector _grabOffset;
    private bool _moved;

    public CurveGraph()
    {
        Focusable = true;
        Loaded += (_, _) =>
        {
            ThemeManager.ThemeChanged -= OnThemeChanged;
            ThemeManager.ThemeChanged += OnThemeChanged;
        };
        Unloaded += (_, _) => ThemeManager.ThemeChanged -= OnThemeChanged;
    }

    /// <summary>Semantic edit result; callers turn it into localized text.</summary>
    public event EventHandler<CurveNoticeEventArgs>? Notice;

    /// <summary>Raised when interaction inside the graph changes the selection.</summary>
    public event EventHandler? SelectedPointChanged;

    public CurveModel? Model
    {
        get => (CurveModel?)GetValue(ModelProperty);
        set => SetValue(ModelProperty, value);
    }

    public CurvePoint? SelectedPoint
    {
        get => (CurvePoint?)GetValue(SelectedPointProperty);
        set => SetCurrentValue(SelectedPointProperty, value);
    }

    private static void OnModelPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        CurveGraph graph = (CurveGraph)d;
        CurveModel? oldModel = e.OldValue as CurveModel;
        CurveModel? newModel = e.NewValue as CurveModel;
        if (oldModel is not null) oldModel.Changed -= graph.OnModelChanged;
        if (newModel is not null) newModel.Changed += graph.OnModelChanged;
        if (graph.SelectedPoint is { } selected && newModel?.Contains(selected) != true)
            graph.SetSelectedPoint(null);
        graph.InvalidateVisual();
    }

    private void OnModelChanged(object? sender, EventArgs e)
    {
        if (Model is { } model && SelectedPoint is { } selected && !model.Contains(selected))
            SetSelectedPoint(null);
        InvalidateVisual();
    }

    private void SetSelectedPoint(CurvePoint? value)
    {
        if (ReferenceEquals(SelectedPoint, value)) return;
        SetCurrentValue(SelectedPointProperty, value);
        SelectedPointChanged?.Invoke(this, EventArgs.Empty);
    }

    private void OnThemeChanged() => InvalidateVisual();

    // ───────── Layout and coordinate conversion ─────────

    /// <summary>Square plot area; the left and bottom margins hold the black/white ramps.</summary>
    private Rect Plot
    {
        get
        {
            const double near = Pad + BarSize + BarGap;
            double side = Math.Max(0, Math.Min(ActualWidth - near - Pad, ActualHeight - near - Pad));
            return new Rect(near, Pad, side, side);
        }
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        const double extra = Pad * 2 + BarSize + BarGap;
        double side = Math.Min(availableSize.Width, availableSize.Height);
        if (double.IsInfinity(side)) side = 256 + extra;
        return new Size(side, side);
    }

    private static Point ToScreen(double input, double output, Rect plot) => new(
        plot.Left + input / FfmpegCurve.MaxLevel * plot.Width,
        plot.Bottom - output / FfmpegCurve.MaxLevel * plot.Height);

    private static (int Input, int Output) ToLevels(Point point, Rect plot) =>
        (ToLevel((point.X - plot.Left) / plot.Width), ToLevel((plot.Bottom - point.Y) / plot.Height));

    private static int ToLevel(double t) =>
        (int)Math.Round(Math.Clamp(t, 0, 1) * FfmpegCurve.MaxLevel);

    // ───────── Rendering ─────────

    protected override void OnRender(DrawingContext dc)
    {
        Rect plot = Plot;
        if (plot.Width <= 0) return;

        Brush plotBrush = FindBrush("Background", Color.FromRgb(0xFA, 0xFA, 0xFA));
        Brush primary = FindBrush("GlobalPrimary", Colors.Black);
        Brush secondary = FindBrush("GlobalSecondary", Color.FromRgb(0x80, 0x80, 0x80));
        Brush gridBrush = FindBrush("ProgressStripeForeground", Color.FromRgb(0xD4, 0xD4, 0xD4));

        Pen borderPen = new(secondary, 1);
        Pen gridPen = new(gridBrush, 1);
        Pen baselinePen = new(secondary, 1) { DashStyle = new DashStyle([4, 3], 0) };
        Pen curvePen = new(primary, 1.6);
        Pen pointPen = new(primary, 1);

        // Transparent hit area so points sitting on the frame can still be grabbed from outside.
        dc.DrawRectangle(Brushes.Transparent, null, Rect.Inflate(plot, HitRadius, HitRadius));
        dc.DrawRectangle(plotBrush, borderPen, plot);

        for (int i = 1; i < 4; i++)
        {
            double x = Snap(plot.Left + plot.Width * i / 4);
            double y = Snap(plot.Top + plot.Height * i / 4);
            dc.DrawLine(gridPen, new Point(x, plot.Top), new Point(x, plot.Bottom));
            dc.DrawLine(gridPen, new Point(plot.Left, y), new Point(plot.Right, y));
        }

        dc.DrawLine(baselinePen, plot.BottomLeft, plot.TopRight);
        dc.DrawRectangle(YRamp, borderPen, new Rect(plot.Left - BarGap - BarSize, plot.Top, BarSize, plot.Height));
        dc.DrawRectangle(XRamp, borderPen, new Rect(plot.Left, plot.Bottom + BarGap, plot.Width, BarSize));

        if (Model is null) return;

        double[] samples = FfmpegCurve.Sample(Model.Snapshot());
        StreamGeometry geometry = new();
        using (StreamGeometryContext context = geometry.Open())
        {
            context.BeginFigure(ToScreen(0, samples[0], plot), false, false);
            for (int i = 1; i < samples.Length; i++)
                context.LineTo(ToScreen(i, samples[i], plot), true, true);
        }
        geometry.Freeze();
        dc.DrawGeometry(null, curvePen, geometry);

        foreach (CurvePoint point in Model.Points)
            if (point != SelectedPoint)
                DrawPoint(dc, point, plot, plotBrush, pointPen);

        if (SelectedPoint is { } selected && Model.Contains(selected))
            DrawPoint(dc, selected, plot, primary, pointPen);
    }

    private static void DrawPoint(DrawingContext dc, CurvePoint point, Rect plot, Brush fill, Pen pen)
    {
        Point center = ToScreen(point.Input, point.Output, plot);
        Rect box = new(center.X - PointSize / 2, center.Y - PointSize / 2, PointSize, PointSize);
        dc.DrawRectangle(fill, pen, box);
    }

    private Brush FindBrush(string key, Color fallback) =>
        TryFindResource(key) as Brush ?? new SolidColorBrush(fallback);

    private double Snap(double value)
    {
        double scale = VisualTreeHelper.GetDpi(this).DpiScaleX;
        return (Math.Floor(value * scale) + 0.5) / scale;
    }

    // ───────── Interaction ─────────

    private CurvePoint? HitPoint(Point position, Rect plot) =>
        Model?.Points
            .Select(point => (Point: point, Distance: (ToScreen(point.Input, point.Output, plot) - position).Length))
            .Where(hit => hit.Distance <= HitRadius)
            .OrderBy(hit => hit.Distance)
            .Select(hit => hit.Point)
            .FirstOrDefault();

    protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
    {
        base.OnMouseLeftButtonDown(e);
        Rect plot = Plot;
        if (Model is null || plot.Width <= 0) return;

        Point position = e.GetPosition(this);
        CurvePoint? hit = HitPoint(position, plot);
        if (!Rect.Inflate(plot, HitRadius, HitRadius).Contains(position) && hit is null) return;

        Focus();
        e.Handled = true;

        if (e.ClickCount % 2 == 0)
        {
            if (hit is not null) Delete(hit);
            return;
        }

        if (hit is not null)
        {
            SetSelectedPoint(hit);
            if (!hit.CanEdit)
            {
                Report(CurveNoticeKind.EndpointLocked);
                return;
            }
            BeginDrag(hit, position, plot);
            return;
        }

        if (Rect.Inflate(plot, 2, 2).Contains(position))
        {
            AddAt(position, plot);
            return;
        }

        SetSelectedPoint(null);
    }

    private void AddAt(Point position, Rect plot)
    {
        var (input, output) = ToLevels(position, plot);
        CurveAddResult result = Model!.TryAdd(input, output, out CurvePoint? added);
        switch (result)
        {
            case CurveAddResult.Full:
                Report(CurveNoticeKind.Full);
                break;
            case CurveAddResult.DuplicateInput:
                Report(CurveNoticeKind.DuplicateInput, input);
                break;
            case CurveAddResult.EndpointLocked:
                Report(CurveNoticeKind.EndpointLocked);
                break;
            case CurveAddResult.OutOfRange:
                Report(CurveNoticeKind.OutOfRange);
                break;
            default:
                Report(CurveNoticeKind.None);
                break;
        }

        if (added is null) return;
        SetSelectedPoint(added);
        BeginDrag(added, position, plot); // keep holding the click to drag the new point
    }

    private void Delete(CurvePoint point)
    {
        if (Model!.Remove(point))
        {
            if (SelectedPoint == point) SetSelectedPoint(null);
            Report(CurveNoticeKind.None);
        }
        else
        {
            Report(CurveNoticeKind.EndpointLocked);
        }
    }

    private void BeginDrag(CurvePoint point, Point position, Rect plot)
    {
        SetSelectedPoint(point);
        _drag = point;
        _pressAt = position;
        _grabOffset = ToScreen(point.Input, point.Output, plot) - position;
        _moved = false;
        CaptureMouse();
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        Rect plot = Plot;
        if (Model is null || plot.Width <= 0) return;
        Point position = e.GetPosition(this);

        if (_drag is not null && e.LeftButton == MouseButtonState.Pressed)
        {
            if (!_moved && (position - _pressAt).Length < DragThreshold) return;
            _moved = true;
            var (input, output) = ToLevels(position + _grabOffset, plot);
            ReportEdit(Model.TryMoveTo(_drag, input, output));
            return;
        }

        CurvePoint? hit = HitPoint(position, plot);
        Cursor = hit is not null
            ? (hit.CanEdit ? Cursors.SizeAll : Cursors.Arrow)
            : plot.Contains(position) ? Cursors.Cross : Cursors.Arrow;
    }

    protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e)
    {
        base.OnMouseLeftButtonUp(e);
        if (IsMouseCaptured) ReleaseMouseCapture();
    }

    protected override void OnLostMouseCapture(MouseEventArgs e)
    {
        base.OnLostMouseCapture(e);
        _drag = null;
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (Model is null || SelectedPoint is not { } point) return;

        int step = (Keyboard.Modifiers & ModifierKeys.Shift) != 0 ? 10 : 1;
        switch (e.Key)
        {
            case Key.Left:
                ReportEdit(Model.TryMoveTo(point, point.Input - step, point.Output));
                break;
            case Key.Right:
                ReportEdit(Model.TryMoveTo(point, point.Input + step, point.Output));
                break;
            case Key.Up:
                ReportEdit(Model.TryMoveTo(point, point.Input, point.Output + step));
                break;
            case Key.Down:
                ReportEdit(Model.TryMoveTo(point, point.Input, point.Output - step));
                break;
            case Key.Delete:
                Delete(point);
                break;
            default:
                return;
        }
        e.Handled = true;
    }

    private void ReportEdit(CurveEditResult result)
    {
        switch (result)
        {
            case CurveEditResult.EndpointLocked:
                Report(CurveNoticeKind.EndpointLocked);
                break;
            case CurveEditResult.OutOfRange:
                Report(CurveNoticeKind.OutOfRange);
                break;
            default:
                Report(CurveNoticeKind.None);
                break;
        }
    }

    private void Report(CurveNoticeKind kind, int value = 0, int min = 0, int max = 0) =>
        Notice?.Invoke(this, new CurveNoticeEventArgs(new CurveNotice(kind, value, min, max)));

    private static T Frozen<T>(T freezable) where T : Freezable
    {
        freezable.Freeze();
        return freezable;
    }
}

public sealed class CurveNoticeEventArgs(CurveNotice notice) : EventArgs
{
    public CurveNotice Notice { get; } = notice;
}
