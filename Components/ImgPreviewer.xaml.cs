using System.Runtime.InteropServices;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace OneColumnEncoder.Components;

public partial class ImgPreviewer : UserControl
{
    private bool _isPanning;
    private bool _isDraggingSplit;
    private bool _isPickingColor;
    private Point? _lastPickerPoint;
    private Point _lastPanPoint;
    private double _splitRatio = 0.5d;
    private double _zoom = 1d;
    private double _offsetX;
    private double _offsetY;
    private IPreviewViewModel? _subscribedVm;
    private bool _isFitQueued;
    private bool _userZoomChosen;
    private ScreenBrightnessSession? _brightnessSession;
    private DispatcherTimer? _brightnessApplyTimer;
    private Window? _brightnessHostWindow;
    private int _pendingBrightness;
    private bool _isUpdatingBrightness;

    public ImgPreviewer()
    {
        InitializeComponent();
        Loaded += OnLoaded;
        DataContextChanged += OnDataContextChanged;
        Unloaded += OnUnloaded;
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        ApplyAutoZoom();
        DetachBrightnessLifecycle();
        AttachBrightnessLifecycle();
        InitializeScreenBrightness();
    }

    private void OnUnloaded(object sender, RoutedEventArgs e)
    {
        UnsubscribeViewModel();
        RestoreScreenBrightness();
        DetachBrightnessLifecycle();
    }

    private void AttachBrightnessLifecycle()
    {
        _brightnessHostWindow = Window.GetWindow(this);
        if (_brightnessHostWindow != null)
            _brightnessHostWindow.Closed += OnBrightnessHostClosed;
        if (Application.Current != null)
            Application.Current.Exit += OnApplicationExit;
    }

    private void DetachBrightnessLifecycle()
    {
        if (_brightnessHostWindow != null)
        {
            _brightnessHostWindow.Closed -= OnBrightnessHostClosed;
            _brightnessHostWindow = null;
        }
        if (Application.Current != null)
            Application.Current.Exit -= OnApplicationExit;
    }

    private void OnBrightnessHostClosed(object? sender, EventArgs e) => RestoreScreenBrightness();

    private void OnApplicationExit(object? sender, ExitEventArgs e) => RestoreScreenBrightness();

    private void InitializeScreenBrightness()
    {
        RestoreScreenBrightness();
        _brightnessSession = ScreenBrightnessSession.TryOpen();

        _isUpdatingBrightness = true;
        try
        {
            if (_brightnessSession is { IsSupported: true } session)
            {
                BrightnessSlider.Minimum = session.Minimum;
                BrightnessSlider.Maximum = session.Maximum;
                BrightnessSlider.Value = session.InitialBrightness;
                BrightnessValueText.Text = session.InitialBrightness.ToString(CultureInfo.CurrentCulture);
                BrightnessGroup.IsEnabled = true;
            }
            else
            {
                BrightnessSlider.Minimum = 0;
                BrightnessSlider.Maximum = 100;
                BrightnessSlider.Value = 0;
                BrightnessValueText.Text = "0";
                BrightnessGroup.IsEnabled = false;
            }
        }
        finally
        {
            _isUpdatingBrightness = false;
        }
    }

    private void RestoreScreenBrightness()
    {
        _brightnessApplyTimer?.Stop();
        _brightnessSession?.Dispose();
        _brightnessSession = null;
    }

    private void BrightnessSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (_isUpdatingBrightness) return;

        int value = (int)Math.Round(BrightnessSlider.Value);
        BrightnessValueText.Text = value.ToString(CultureInfo.CurrentCulture);
        if (_brightnessSession is not { IsSupported: true }) return;

        _pendingBrightness = value;
        if (_brightnessApplyTimer == null)
        {
            _brightnessApplyTimer = new DispatcherTimer(DispatcherPriority.Input, Dispatcher)
            {
                Interval = TimeSpan.FromMilliseconds(40)
            };
            _brightnessApplyTimer.Tick += (_, _) =>
            {
                _brightnessApplyTimer?.Stop();
                _brightnessSession?.Apply(_pendingBrightness);
            };
        }

        _brightnessApplyTimer.Stop();
        _brightnessApplyTimer.Start();
    }

    public void ZoomIn() => SetZoom(_zoom + 0.01d, GetViewportCenter());
    public void ZoomOut() => SetZoom(_zoom - 0.01d, GetViewportCenter());
    public void ZoomFineIn() => SetZoom(_zoom + 0.1d, GetViewportCenter());
    public void ZoomFineOut() => SetZoom(_zoom - 0.1d, GetViewportCenter());
    public void Fit()
    {
        _userZoomChosen = true;
        FitImage();
    }
    public void SetActualSize()
    {
        ViewModel?.SetFitMode(false);
        SetZoom(1d, GetViewportCenter());
    }
    public void SetDoubleSize()
    {
        ViewModel?.SetFitMode(false);
        SetZoom(2d, GetViewportCenter());
    }

    // Click handlers for the bottom-center zoom button group in ImgPreviewer.xaml, the group is
    // owned here so hosts never duplicate these handlers (Docs/ButtonManagement.md 6.4)
    private void ZoomFineOut_Click(object sender, RoutedEventArgs e) => ZoomFineOut();
    private void ZoomOut_Click(object sender, RoutedEventArgs e) => ZoomOut();
    private void ZoomIn_Click(object sender, RoutedEventArgs e) => ZoomIn();
    private void ZoomFineIn_Click(object sender, RoutedEventArgs e) => ZoomFineIn();
    private void ZoomFit_Click(object sender, RoutedEventArgs e) => Fit();
    private void Zoom100_Click(object sender, RoutedEventArgs e) => SetActualSize();
    private void Zoom200_Click(object sender, RoutedEventArgs e) => SetDoubleSize();

    // The toggle only arms/disarms picking; sampling and copying happen on the viewer itself so a
    // stray click on the toggle never samples or copies anything.
    private void PickerToggle_Changed(object sender, RoutedEventArgs e)
    {
        _isPickingColor = PickerToggle.IsChecked == true;
        if (!_isPickingColor) _lastPickerPoint = null;
        Cursor = _isPickingColor ? Cursors.Cross : Cursors.Arrow;
        PickerReadout.Visibility = _isPickingColor ? Visibility.Visible : Visibility.Collapsed;
        UpdatePickerReadout(_lastPickerPoint);
    }

    // Samples both layers at one viewport point; each layer has its own centering offset and pixel
    // size, so one side can be out of bounds while the other still has a color. Null clears both.
    private void UpdatePickerReadout(Point? viewportPoint)
    {
        if (viewportPoint is not Point point)
        {
            ApplyPickerSample(PickerLeftChip, PickerLeftHex, PickerLeftRgb, LayerInitial(ViewModel?.LeftWatermarkText, 'S'), null);
            ApplyPickerSample(PickerRightChip, PickerRightHex, PickerRightRgb, LayerInitial(ViewModel?.RightWatermarkText, 'E'), null);
            return;
        }

        ApplyPickerSample(PickerLeftChip, PickerLeftHex, PickerLeftRgb, LayerInitial(ViewModel?.LeftWatermarkText, 'S'), SamplePixel(SourceImage, point));
        ApplyPickerSample(PickerRightChip, PickerRightHex, PickerRightRgb, LayerInitial(ViewModel?.RightWatermarkText, 'E'), SamplePixel(EncodedImage, point));
    }

    private void CopyPickerColor(Point viewportPoint)
    {
        SampledColor? left = SamplePixel(SourceImage, viewportPoint);
        SampledColor? right = SamplePixel(EncodedImage, viewportPoint);
        if (left is null && right is null) return;

        string leftHex = left is SampledColor l ? FormatHex(l) : "--";
        string rightHex = right is SampledColor r ? FormatHex(r) : "--";
        try { Clipboard.SetText($"{leftHex}, {rightHex}"); }
        catch (COMException) { }
    }

    // The chip background carries the sampled color and the text inverts to stay readable.
    private static void ApplyPickerSample(Border chip, TextBlock hexLabel, TextBlock rgbLabel, char initial, SampledColor? color)
    {
        if (color is not SampledColor value)
        {
            chip.Background = Brushes.Transparent;
            hexLabel.SetResourceReference(TextBlock.ForegroundProperty, "GlobalSecondary");
            rgbLabel.SetResourceReference(TextBlock.ForegroundProperty, "GlobalTertiary");
            hexLabel.Text = $"{initial} FFFFFF";
            rgbLabel.Text = "255.00, 255.00, 255.00";
            return;
        }

        SolidColorBrush brush = new(Color.FromRgb(ToByte(value.R), ToByte(value.G), ToByte(value.B)));
        brush.Freeze();
        chip.Background = brush;
        Brush text = IsLight(value) ? Brushes.Black : Brushes.White;
        hexLabel.Foreground = text;
        rgbLabel.Foreground = text;
        hexLabel.Text = $"{initial} {FormatHex(value)}";
        rgbLabel.Text = $"{value.R:000.00}, {value.G:000.00}, {value.B:000.00}";
    }

    private static bool IsLight(SampledColor color) =>
        0.299 * color.R + 0.587 * color.G + 0.114 * color.B > 128d;

    // Hex is 8-bit only, so it always shows the rounded byte value; the float row carries the
    // 16-bit precision of the source.
    private static string FormatHex(SampledColor color) =>
        $"#{ToByte(color.R):X2}{ToByte(color.G):X2}{ToByte(color.B):X2}";

    private static byte ToByte(float value) => (byte)Math.Clamp((int)Math.Round(value), 0, 255);

    private static char LayerInitial(string? watermark, char fallback) =>
        string.IsNullOrWhiteSpace(watermark) ? fallback : char.ToUpperInvariant(watermark.Trim()[0]);

    private SampledColor? SamplePixel(Image image, Point viewportPoint)
    {
        if (image.Source is not BitmapSource bitmap) return null;

        double left = Canvas.GetLeft(image);
        double top = Canvas.GetTop(image);
        int x = (int)Math.Floor((viewportPoint.X - (double.IsNaN(left) ? 0d : left)) / _zoom);
        int y = (int)Math.Floor((viewportPoint.Y - (double.IsNaN(top) ? 0d : top)) / _zoom);
        if (x < 0 || y < 0 || x >= bitmap.PixelWidth || y >= bitmap.PixelHeight) return null;
        return ReadPixel(bitmap, new Int32Rect(x, y, 1, 1));
    }

    // 16-bit channels carry precision that 8-bit hex cannot show, so Gray16/Rgb48/Rgba64 are read
    // straight onto the 0-255 float range; every other format goes through WPF's byte-exact
    // Bgra32 conversion. Unsupported combinations report no color.
    private static SampledColor? ReadPixel(BitmapSource bitmap, Int32Rect rect)
    {
        PixelFormat format = bitmap.Format;
        int bytesPerPixel = Math.Max(1, (format.BitsPerPixel + 7) / 8);
        byte[] buffer = new byte[bytesPerPixel];
        try
        {
            bitmap.CopyPixels(rect, buffer, bytesPerPixel, 0);
        }
        catch (ArgumentException)
        {
            return null;
        }

        if (format == PixelFormats.Gray16)
        {
            float gray = Scale16ToFloat(ReadUInt16(buffer, 0));
            return new SampledColor(gray, gray, gray);
        }
        if (format == PixelFormats.Rgb48)
            return new SampledColor(Scale16ToFloat(ReadUInt16(buffer, 0)), Scale16ToFloat(ReadUInt16(buffer, 2)), Scale16ToFloat(ReadUInt16(buffer, 4)));
        if (format == PixelFormats.Rgba64)
            return new SampledColor(Scale16ToFloat(ReadUInt16(buffer, 0)), Scale16ToFloat(ReadUInt16(buffer, 2)), Scale16ToFloat(ReadUInt16(buffer, 4)));

        try
        {
            FormatConvertedBitmap converted = new(bitmap, PixelFormats.Bgra32, null, 0d);
            byte[] pixels = new byte[4];
            converted.CopyPixels(rect, pixels, 4, 0);
            return new SampledColor(pixels[2], pixels[1], pixels[0]);
        }
        catch (Exception exception) when (exception is ArgumentException or NotSupportedException or InvalidOperationException)
        {
            return null;
        }
    }

    private readonly record struct SampledColor(float R, float G, float B);

    private static ushort ReadUInt16(byte[] buffer, int offset) =>
        (ushort)(buffer[offset] | (buffer[offset + 1] << 8));

    private static float Scale16ToFloat(ushort value) => value * 255f / 65535f;

    private IPreviewViewModel? ViewModel => DataContext as IPreviewViewModel;

    private void OnDataContextChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        UnsubscribeViewModel();

        _subscribedVm = e.NewValue as IPreviewViewModel;
        if (_subscribedVm != null)
            _subscribedVm.PropertyChanged += OnViewModelPropertyChanged;

        _userZoomChosen = false;
        ApplyAutoZoom();
    }

    private void UnsubscribeViewModel()
    {
        if (_subscribedVm != null)
            _subscribedVm.PropertyChanged -= OnViewModelPropertyChanged;
        _subscribedVm = null;
    }

    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is "SourceImage" or "EncodedImage")
            QueueImageViewUpdate();
    }

    private void Viewer_SizeChanged(object sender, SizeChangedEventArgs e)
    {
        UpdateSplitVisual();
        if (!_userZoomChosen)
        {
            ApplyAutoZoom();
            return;
        }

        if (ViewModel?.IsFitMode == true)
            FitImage();
        else
            ApplyView();
    }

    private void Viewer_MouseWheel(object sender, MouseWheelEventArgs e)
    {
        if (ViewModel?.IsBusy == true) return;
        Point mousePoint = e.GetPosition(Viewport);
        SetZoom(_zoom * (e.Delta > 0 ? 1.15d : 1d / 1.15d), mousePoint);
        e.Handled = true;
    }

    private void Viewer_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (_isDraggingSplit) return;
        Focus();
        if (_isPickingColor)
        {
            e.Handled = true;
            try { CopyPickerColor(e.GetPosition(Viewport)); }
            finally { PickerToggle.IsChecked = false; }
            return;
        }
        _isPanning = true;
        _lastPanPoint = e.GetPosition(Viewport);
        Cursor = Cursors.SizeAll;
        CaptureMouse();
    }

    private void Viewer_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (!_isPanning) return;
        _isPanning = false;
        Cursor = _isPickingColor ? Cursors.Cross : Cursors.Arrow;
        ReleaseMouseCapture();
    }

    private void Viewer_MouseMove(object sender, MouseEventArgs e)
    {
        if (_isPickingColor)
        {
            if (_isDraggingSplit) return;
            _lastPickerPoint = e.GetPosition(Viewport);
            UpdatePickerReadout(_lastPickerPoint.Value);
            return;
        }
        if (!_isPanning) return;
        Point current = e.GetPosition(Viewport);
        _offsetX += current.X - _lastPanPoint.X;
        _offsetY += current.Y - _lastPanPoint.Y;
        _lastPanPoint = current;
        _userZoomChosen = true;
        ViewModel?.SetFitMode(false);
        ApplyView();
    }

    private void SplitHandle_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        _isDraggingSplit = true;
        SplitHandle.CaptureMouse();
        e.Handled = true;
    }

    private void SplitHandle_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (!_isDraggingSplit) return;
        _isDraggingSplit = false;
        SplitHandle.ReleaseMouseCapture();
        e.Handled = true;
    }

    private void SplitHandle_MouseMove(object sender, MouseEventArgs e)
    {
        if (!_isDraggingSplit) return;
        Point point = e.GetPosition(Viewport);
        double imageWidth = GetImagePixelWidth() * _zoom;
        if (imageWidth > 0d)
            _splitRatio = Math.Max(0d, Math.Min(1d, (point.X - _offsetX) / imageWidth));
        else
            _splitRatio = Math.Max(0d, Math.Min(1d, point.X / Math.Max(1d, Viewport.ActualWidth)));
        UpdateSplitVisual();
        e.Handled = true;
    }

    private void SetZoom(double zoom, Point anchor)
    {
        _userZoomChosen = true;
        zoom = Math.Max(0.05d, Math.Min(16d, zoom));
        if (Math.Abs(zoom - _zoom) < 0.0001d) return;

        double imageX = (anchor.X - _offsetX) / _zoom;
        double imageY = (anchor.Y - _offsetY) / _zoom;
        _zoom = zoom;
        _offsetX = anchor.X - imageX * _zoom;
        _offsetY = anchor.Y - imageY * _zoom;
        ClampOffsetToViewport();
        ViewModel?.SetFitMode(false);
        ApplyView();
    }

    private void FitImage()
    {
        _isFitQueued = false;
        UpdateLayout();
        SyncImageLayoutSize(SourceImage);
        SyncImageLayoutSize(EncodedImage);

        BitmapSource? bitmap = SourceImage.Source as BitmapSource ?? EncodedImage.Source as BitmapSource;
        double width = Viewport.ActualWidth;
        double height = Viewport.ActualHeight;
        if (bitmap == null || width <= 0 || height <= 0)
        {
            ApplyView();
            return;
        }

        double fitZoom = Math.Min(width / bitmap.PixelWidth, height / bitmap.PixelHeight);
        if (double.IsNaN(fitZoom) || double.IsInfinity(fitZoom) || fitZoom <= 0)
            fitZoom = 1d;

        _zoom = Math.Max(0.01d, fitZoom);
        _offsetX = (width - bitmap.PixelWidth * _zoom) / 2d;
        _offsetY = (height - bitmap.PixelHeight * _zoom) / 2d;
        ViewModel?.SetFitMode(true);
        ApplyView();
    }

    private void QueueImageViewUpdate()
    {
        if (_isFitQueued) return;
        _isFitQueued = true;
        Dispatcher.BeginInvoke(UpdateImageView, DispatcherPriority.ContextIdle);
    }

    private void UpdateImageView()
    {
        if (!_userZoomChosen)
        {
            ApplyAutoZoom();
            return;
        }

        if (ViewModel?.IsFitMode == true)
            FitImage();
        else
        {
            _isFitQueued = false;
            ApplyView();
        }
    }

    /// <summary>
    /// Picks the zoom level before the user chooses one: 100% when the video frame is not larger
    /// than the viewport, Fit when the frame is larger than the viewport.
    /// The frame size comes from the rendered image, or from IPreviewViewModel when the preview
    /// has not produced an image yet (ffprobe already reported it before previewing started).
    /// </summary>
    private void ApplyAutoZoom()
    {
        (double frameWidth, double frameHeight) = GetFramePixelSize();
        double viewportWidth = Math.Max(0d, Viewport.ActualWidth);
        double viewportHeight = Math.Max(0d, Viewport.ActualHeight);

        bool frameLargerThanViewport =
            frameWidth > 0d && frameHeight > 0d && viewportWidth > 0d && viewportHeight > 0d
            && (frameWidth > viewportWidth || frameHeight > viewportHeight);

        if (frameLargerThanViewport)
        {
            FitImage();
            return;
        }

        _isFitQueued = false;
        ViewModel?.SetFitMode(false);
        _zoom = 1d;
        ApplyView();
    }

    private (double Width, double Height) GetFramePixelSize()
    {
        double width = GetImagePixelWidth();
        double height = GetImagePixelHeight();
        if (width > 0d && height > 0d)
            return (width, height);

        IPreviewViewModel? vm = ViewModel;
        return vm == null
            ? (0d, 0d)
            : (Math.Max(0d, vm.PreviewFrameWidth), Math.Max(0d, vm.PreviewFrameHeight));
    }

    private Point GetViewportCenter() =>
        new(Math.Max(0d, Viewport.ActualWidth) / 2d, Math.Max(0d, Viewport.ActualHeight) / 2d);

    private void ApplyView()
    {
        ClampOffsetToViewport();
        SyncImageLayoutSize(SourceImage);
        SyncImageLayoutSize(EncodedImage);
        double contentWidth = GetMaxImagePixelWidth() * _zoom;
        double contentHeight = GetMaxImagePixelHeight() * _zoom;
        Canvas.SetLeft(SourceImage, GetHorizontalCenteredLeft(SourceImage, _offsetX, contentWidth));
        Canvas.SetTop(SourceImage, GetVerticalCenteredTop(SourceImage, _offsetY, contentHeight));
        Canvas.SetLeft(EncodedImage, GetHorizontalCenteredLeft(EncodedImage, _offsetX, contentWidth));
        Canvas.SetTop(EncodedImage, GetVerticalCenteredTop(EncodedImage, _offsetY, contentHeight));
        ViewModel?.SetZoomPercent((int)Math.Round(_zoom * 100d));
        UpdateSplitVisual();
        if (_isPickingColor && _lastPickerPoint is Point pickerPoint)
            UpdatePickerReadout(pickerPoint);
    }

    /// <summary>
    /// The two frames share one content box (the maximum frame width/height, same as
    /// ClampOffsetToViewport), but their pixel sizes can differ (the source can be
    /// upscaled). Sharing only the top-left offset would align the frames at their
    /// top-left corner, so each frame is centered inside the box instead and both
    /// center lines stay aligned at any zoom level.
    /// </summary>
    private double GetMaxImagePixelWidth()
    {
        double sourceWidth = (SourceImage.Source as BitmapSource)?.PixelWidth ?? 0d;
        double encodedWidth = (EncodedImage.Source as BitmapSource)?.PixelWidth ?? 0d;
        return Math.Max(sourceWidth, encodedWidth);
    }

    private double GetMaxImagePixelHeight()
    {
        double sourceHeight = (SourceImage.Source as BitmapSource)?.PixelHeight ?? 0d;
        double encodedHeight = (EncodedImage.Source as BitmapSource)?.PixelHeight ?? 0d;
        return Math.Max(sourceHeight, encodedHeight);
    }

    private double GetHorizontalCenteredLeft(Image image, double boxLeft, double boxWidth)
    {
        if (image.Source is not BitmapSource bitmap) return boxLeft;
        return boxLeft + Math.Max(0d, (boxWidth - bitmap.PixelWidth * _zoom) / 2d);
    }

    private double GetVerticalCenteredTop(Image image, double boxTop, double boxHeight)
    {
        if (image.Source is not BitmapSource bitmap) return boxTop;
        return boxTop + Math.Max(0d, (boxHeight - bitmap.PixelHeight * _zoom) / 2d);
    }

    private void SyncImageLayoutSize(Image image)
    {
        if (image.Source is not BitmapSource bitmap) return;
        image.Width = Math.Max(1d, bitmap.PixelWidth * _zoom);
        image.Height = Math.Max(1d, bitmap.PixelHeight * _zoom);
    }

    private void ClampOffsetToViewport()
    {
        BitmapSource? sourceBitmap = SourceImage.Source as BitmapSource;
        BitmapSource? encodedBitmap = EncodedImage.Source as BitmapSource;
        if (sourceBitmap == null && encodedBitmap == null) return;

        double viewportWidth = Math.Max(0d, Viewport.ActualWidth);
        double viewportHeight = Math.Max(0d, Viewport.ActualHeight);
        double imageWidth = Math.Max(sourceBitmap?.PixelWidth ?? 0, encodedBitmap?.PixelWidth ?? 0) * _zoom;
        double imageHeight = Math.Max(sourceBitmap?.PixelHeight ?? 0, encodedBitmap?.PixelHeight ?? 0) * _zoom;

        _offsetX = ClampOffset(_offsetX, imageWidth, viewportWidth);
        _offsetY = ClampOffset(_offsetY, imageHeight, viewportHeight);
    }

    private static double ClampOffset(double offset, double contentSize, double viewportSize)
    {
        if (contentSize <= 0d || viewportSize <= 0d) return offset;
        if (contentSize <= viewportSize)
            return (viewportSize - contentSize) / 2d;

        double minOffset = viewportSize - contentSize;
        double maxOffset = 0d;
        return Math.Max(minOffset, Math.Min(maxOffset, offset));
    }

    private double GetImagePixelWidth() =>
        (SourceImage.Source as BitmapSource ?? EncodedImage.Source as BitmapSource)?.PixelWidth ?? 0d;

    private double GetImagePixelHeight() =>
        (SourceImage.Source as BitmapSource ?? EncodedImage.Source as BitmapSource)?.PixelHeight ?? 0d;

    private void UpdateSplitVisual()
    {
        double viewportWidth = Math.Max(0d, Viewport.ActualWidth);
        double imageWidth = GetImagePixelWidth() * _zoom;
        double splitX = imageWidth > 0d
            ? _offsetX + imageWidth * _splitRatio
            : viewportWidth * _splitRatio;
        splitX = Math.Max(0d, Math.Min(viewportWidth, splitX));
        SourceLayer.Width = splitX;
        SourceLayer.Height = Math.Max(0d, Viewport.ActualHeight);
        SplitHandle.Height = Math.Max(0d, Viewport.ActualHeight);
        Canvas.SetLeft(SplitHandle, Math.Max(0d, splitX - SplitHandle.Width / 2d));
        Canvas.SetTop(SplitHandle, 0d);
    }
}
