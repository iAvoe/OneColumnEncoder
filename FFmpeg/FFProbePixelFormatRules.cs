using static OneColumnEncoder.Models.JsonProviderM;

namespace OneColumnEncoder.FFmpeg;

public enum ChromaSubsampling
{
    Unknown,
    Yuv420,
    Yuv422,
    Yuv444,
    Other
}

/// <summary>
/// Applies pixel-format rules used by ffprobe-based validation and filtering.
/// All string-based rules parse the name once into a <see cref="PixelFormatDescriptor"/>;
/// callers that already hold a descriptor should use the descriptor overloads.
/// </summary>
public static class FFProbePixelFormatRules
{
    /// <summary>Parses a pixel-format name for reuse across several checks.</summary>
    public static PixelFormatDescriptor Describe(string? pixelFormat) =>
        PixelFormatDescriptor.Create(pixelFormat);

    public static ChromaSubsampling GetChromaSubsampling(string? pixelFormat) =>
        GetChromaSubsampling(PixelFormatDescriptor.Create(pixelFormat));

    public static ChromaSubsampling GetChromaSubsampling(PixelFormatDescriptor format) =>
        format.Subsampling switch
        {
            PixelFormatSubsampling.Yuv420 => ChromaSubsampling.Yuv420,
            PixelFormatSubsampling.Yuv422 => ChromaSubsampling.Yuv422,
            PixelFormatSubsampling.Yuv444 => ChromaSubsampling.Yuv444,
            PixelFormatSubsampling.Unknown => ChromaSubsampling.Unknown,
            _ => ChromaSubsampling.Other
        };

    public static bool IsYuv(string? pixelFormat) => IsYuv(PixelFormatDescriptor.Create(pixelFormat));

    public static bool IsYuv(PixelFormatDescriptor format) => format.IsYuvName;

    public static string? GetYuv420PixelFormat(int bitDepth) =>
        PixelFormatNames.Yuv(PixelFormatSubsampling.Yuv420, bitDepth);

    public static string? GetYuv422PixelFormat(int bitDepth) =>
        PixelFormatNames.Yuv(PixelFormatSubsampling.Yuv422, bitDepth);

    /// <summary>
    /// Matches RGB formats in both planar (gbrp*) and packed/interleaved (rgb*, bgr*, argb, abgr) layouts.
    /// </summary>
    public static bool IsRgb(string? pixelFormat) => IsRgb(PixelFormatDescriptor.Create(pixelFormat));

    public static bool IsRgb(PixelFormatDescriptor format) => format.LooksLikeRgb;

    /// <summary>
    /// Matches packed/interleaved RGB formats such as bgr0 or bgra. LSMASH reports
    /// planar RGB sources with the gbr* prefix, so anything else that is RGB is packed.
    /// </summary>
    public static bool IsPackedRgb(string? pixelFormat) =>
        IsPackedRgb(PixelFormatDescriptor.Create(pixelFormat));

    public static bool IsPackedRgb(PixelFormatDescriptor format) => format.IsPackedRgb;

    /// <summary>
    /// Returns the LSMASH output format name (the <c>format</c> argument of
    /// LWLibavSource) for a packed RGB source. LSMASH can directly decode
    /// packed RGB to YUV444, avoiding RGB planar intermediate and fmtconv conversion.
    /// Returns null when the source is already planar or not RGB.
    /// </summary>
    public static string? GetPackedRgbSourceFormat(string? pixelFormat, int bitDepth) =>
        GetPackedRgbSourceFormat(PixelFormatDescriptor.Create(pixelFormat), bitDepth);

    public static string? GetPackedRgbSourceFormat(PixelFormatDescriptor format, int bitDepth)
    {
        if (!format.IsPackedRgb) return null;

        // Convert packed RGB directly to YUV444 at source level to avoid vspipe Y4M limitation.
        return GetRgbYuv444SourceFormat(format, bitDepth);
    }

    /// <summary>
    /// Returns the LSMASH output format name (the <c>format</c> argument of
    /// LWLibavVideoSource) that decodes any RGB source (packed or planar) to
    /// planar YUV444, or null when the source is not RGB. AviSynth filters such
    /// as hqdn3d reject RGB input, so their source line converts RGB at load time.
    /// </summary>
    public static string? GetAvsSourceFormat(string? pixelFormat, int bitDepth) =>
        GetAvsSourceFormat(PixelFormatDescriptor.Create(pixelFormat), bitDepth);

    public static string? GetAvsSourceFormat(PixelFormatDescriptor format, int bitDepth)
    {
        if (!format.LooksLikeRgb) return null;

        return GetRgbYuv444SourceFormat(format, bitDepth);
    }

    private static string GetRgbYuv444SourceFormat(PixelFormatDescriptor format, int bitDepth)
    {
        // ffprobe does not always expose bits_per_raw_sample for RGB, so the
        // depth encoded in the format name (bgr48, rgb30, x2rgb10, gbrp10le, ...) is the floor.
        int depth = Math.Max(bitDepth, GetRgbBitDepthFromName(format));
        return depth switch
        {
            > 10 => "YUV444P16",
            9 or 10 => "YUV444P10",
            _ => "YUV444P8"
        };
    }

    private static int GetRgbBitDepthFromName(PixelFormatDescriptor format)
    {
        if (format.Has("64") || format.Has("48") || format.Has("16"))
            return 16;
        if (format.Has("14")) return 14;
        if (format.Has("12")) return 12;
        if (format.Has("10") || format.Has("30"))
            return 10;
        if (format.Has("9") || format.Has("27"))
            return 9;
        return 8;
    }

    public static bool IsYuvRgbOrGray(string? pixelFormat) =>
        IsYuvRgbOrGray(PixelFormatDescriptor.Create(pixelFormat));

    public static bool IsYuvRgbOrGray(PixelFormatDescriptor format) =>
        format.LooksLikeYuv || format.LooksLikeRgb || format.LooksLikeGray;

    /// <summary>
    /// True when the source reports an alpha plane (YUVA, GBRAP, RGBA/BGRA, ...).
    /// </summary>
    public static bool HasAlphaPlane(string? pixelFormat) =>
        HasAlphaPlane(PixelFormatDescriptor.Create(pixelFormat));

    public static bool HasAlphaPlane(PixelFormatDescriptor format) => format.HasAlpha;

    /// <summary>
    /// ffmpeg unsharp only exposes useful chroma matrix parameters on YUV sources with a
    /// chroma plane. Gray, YUV400, RGB and GBR sources have no such plane and the chroma
    /// controls are disabled for them.
    /// </summary>
    public static bool SupportsUnsharpChroma(string? pixelFormat) =>
        SupportsUnsharpChroma(PixelFormatDescriptor.Create(pixelFormat));

    public static bool SupportsUnsharpChroma(PixelFormatDescriptor format) =>
        format.Raw.Length > 0
        && format.IsYuvName
        && !format.Has("400")
        && !format.LooksLikeGray
        && !format.LooksLikeRgb;

    /// <summary>
    /// Derives the chroma matrix size for unsharp by proportionally shrinking the luma
    /// matrix with the source chroma subsampling. Returns null when the source has no
    /// usable chroma plane.
    /// </summary>
    public static (int Cx, int Cy)? GetUnsharpChromaMatrixSize(
        int lx, int ly, PixelFormatDescriptor format)
    {
        if (!SupportsUnsharpChroma(format)) return null;

        (int hSub, int vSub) = format.Subsampling switch
        {
            PixelFormatSubsampling.Yuv420 => (1, 1),
            PixelFormatSubsampling.Yuv422 => (1, 0),
            PixelFormatSubsampling.Yuv444 => (0, 0),
            PixelFormatSubsampling.Yuv440 => (0, 1),
            PixelFormatSubsampling.Yuv411 => (2, 0),
            PixelFormatSubsampling.Yuv410 => (2, 2),
            PixelFormatSubsampling.Mono => (0, 0),
            _ => (0, 0)
        };

        int cx = Math.Max(3, (lx >> hSub) | 1);
        int cy = Math.Max(3, (ly >> vSub) | 1);
        return (cx, cy);
    }

    public static bool HasSupportedChroma(JsonElement stream)
    {
        string? pixelFormat = TryGetString(stream, "pix_fmt");
        if (string.IsNullOrWhiteSpace(pixelFormat)) return false;

        PixelFormatDescriptor format = PixelFormatDescriptor.Create(pixelFormat);
        if (format.Has("444") || format.LooksLikeRgb || format.LooksLikeGray)
            return true;

        string? chromaLocation = TryGetString(stream, "chroma_location");
        return format.LooksLikeYuv
            && (chromaLocation?.Equals("left", StringComparison.OrdinalIgnoreCase) == true
                || chromaLocation?.Equals("topleft", StringComparison.OrdinalIgnoreCase) == true);
    }

    public static int GetBitDepth(JsonElement stream)
    {
        if (TryGetInt(stream, "bits_per_raw_sample", out int rawBits)) return rawBits;
        if (TryGetInt(stream, "bits_per_sample", out int sampleBits)) return sampleBits;

        return PixelFormatDescriptor.Create(TryGetString(stream, "pix_fmt")).LegacyScanDepth;
    }

    public static int GetResolutionScaleStep(string? pixelFormat) =>
        GetResolutionScaleStep(PixelFormatDescriptor.Create(pixelFormat));

    public static int GetResolutionScaleStep(PixelFormatDescriptor format)
    {
        if (format.Raw.Length == 0) return 2;
        if (format.LooksLikeRgb) return 1;
        return format.Has("411") ? 4 : 2;
    }
}
