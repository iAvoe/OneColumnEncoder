namespace OneColumnEncoder.FFmpeg;

public static class CropCalculator
{
    public static (int width, int height)? GetCropDimensions(string? pixelFormat, int width, int height, bool isProgressive)
    {
        if (width <= 0 || height <= 0) return null;

        PixelFormatDescriptor format = PixelFormatDescriptor.Create(pixelFormat);
        int widthMod = GetWidthMod(format);
        int heightMod = GetHeightMod(format, isProgressive);

        if (widthMod <= 1 && heightMod <= 1)
            return null;

        int croppedWidth = width - width % widthMod;
        int croppedHeight = height - height % heightMod;

        if (croppedWidth <= 0 || croppedHeight <= 0)
            return null;

        return croppedWidth == width && croppedHeight == height
            ? null
            : (croppedWidth, croppedHeight);
    }

    public static int GetWidthMod(string? pixelFormat) =>
        GetWidthMod(PixelFormatDescriptor.Create(pixelFormat));

    public static int GetWidthMod(PixelFormatDescriptor format)
    {
        if (format.LooksLikeRgb || format.Has("gray") || format.Has("444") || format.Has("400")) return 1;
        if (format.Has("411")) return 4;
        return 2;
    }

    public static int GetHeightMod(string? pixelFormat, bool isProgressive) =>
        GetHeightMod(PixelFormatDescriptor.Create(pixelFormat), isProgressive);

    public static int GetHeightMod(PixelFormatDescriptor format, bool isProgressive)
    {
        if (format.LooksLikeRgb || format.Has("gray") || format.Has("444") || format.Has("400")
            || format.Has("422") || format.Has("yuy") || format.Has("uyvy") || format.Has("nv16"))
        {
            return isProgressive ? 1 : 2;
        }

        if (format.Has("411"))
            return isProgressive ? 1 : 2;

        if (format.Has("420") || format.Has("nv12"))
            return isProgressive ? 2 : 4;

        return isProgressive ? 1 : 2;
    }
}
