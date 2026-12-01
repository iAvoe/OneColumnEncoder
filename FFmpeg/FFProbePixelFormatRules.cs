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
/// Applies pixel-format rules used by ffprobe-based validation and filtering
/// </summary>
public static class FFProbePixelFormatRules
{
    public static ChromaSubsampling GetChromaSubsampling(string? pixelFormat)
    {
        if (string.IsNullOrWhiteSpace(pixelFormat)) return ChromaSubsampling.Unknown;

        string format = pixelFormat.Trim();
        if (format.Contains("444", StringComparison.OrdinalIgnoreCase))
            return IsYuv(format) ? ChromaSubsampling.Yuv444 : ChromaSubsampling.Unknown;

        if (format.Contains("422", StringComparison.OrdinalIgnoreCase)
            || format.Contains("nv16", StringComparison.OrdinalIgnoreCase)
            || format.Contains("p210", StringComparison.OrdinalIgnoreCase)
            || format.Contains("p216", StringComparison.OrdinalIgnoreCase))
            return ChromaSubsampling.Yuv422;

        if (format.Contains("420", StringComparison.OrdinalIgnoreCase)
            || format.Contains("nv12", StringComparison.OrdinalIgnoreCase)
            || format.Contains("nv21", StringComparison.OrdinalIgnoreCase)
            || format.Contains("p010", StringComparison.OrdinalIgnoreCase)
            || format.Contains("p016", StringComparison.OrdinalIgnoreCase))
            return ChromaSubsampling.Yuv420;

        return IsYuv(format) ? ChromaSubsampling.Other : ChromaSubsampling.Unknown;
    }

    public static bool IsYuv(string? pixelFormat)
    {
        if (string.IsNullOrWhiteSpace(pixelFormat)) return false;

        string format = pixelFormat.Trim();
        return format.Contains("yuv", StringComparison.OrdinalIgnoreCase)
            || format.Contains("nv12", StringComparison.OrdinalIgnoreCase)
            || format.Contains("nv21", StringComparison.OrdinalIgnoreCase)
            || format.Contains("nv16", StringComparison.OrdinalIgnoreCase)
            || format.Contains("p010", StringComparison.OrdinalIgnoreCase)
            || format.Contains("p016", StringComparison.OrdinalIgnoreCase)
            || format.Contains("p210", StringComparison.OrdinalIgnoreCase)
            || format.Contains("p216", StringComparison.OrdinalIgnoreCase);
    }

    public static string? GetYuv420PixelFormat(int bitDepth) => bitDepth switch
    {
        8 => "yuv420p",
        9 => "yuv420p9le",
        10 => "yuv420p10le",
        12 => "yuv420p12le",
        14 => "yuv420p14le",
        16 => "yuv420p16le",
        _ => null
    };

    public static string? GetYuv422PixelFormat(int bitDepth) => bitDepth switch
    {
        8 => "yuv422p",
        9 => "yuv422p9le",
        10 => "yuv422p10le",
        12 => "yuv422p12le",
        14 => "yuv422p14le",
        16 => "yuv422p16le",
        _ => null
    };

    /// <summary>
    /// Matches RGB formats in both planar (gbrp*) and packed/interleaved (rgb*, bgr*, argb, abgr) layouts.
    /// </summary>
    public static bool IsRgb(string? pixelFormat)
    {
        if (string.IsNullOrWhiteSpace(pixelFormat)) return false;

        string format = pixelFormat.Trim();
        return format.Contains("rgb", StringComparison.OrdinalIgnoreCase)
            || format.Contains("bgr", StringComparison.OrdinalIgnoreCase)
            || format.Contains("gbr", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Matches packed/interleaved RGB formats such as bgr0 or bgra. LSMASH reports
    /// planar RGB sources with the gbr* prefix, so anything else that is RGB is packed.
    /// </summary>
    public static bool IsPackedRgb(string? pixelFormat) =>
        IsRgb(pixelFormat) && !pixelFormat!.Contains("gbr", StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// Returns the LSMASH output format name (the <c>format</c> argument of
    /// LWLibavSource) for a packed RGB source. LSMASH can directly decode
    /// packed RGB to YUV444, avoiding RGB planar intermediate and fmtconv conversion.
    /// Returns null when the source is already planar or not RGB.
    /// </summary>
    public static string? GetPackedRgbSourceFormat(string? pixelFormat, int bitDepth)
    {
        if (!IsPackedRgb(pixelFormat)) return null;

        // ffprobe does not always expose bits_per_raw_sample for packed RGB, so the
        // depth encoded in the format name (bgr48, rgb30, x2rgb10, ...) is the floor.
        int depth = Math.Max(bitDepth, GetPackedRgbBitDepthFromName(pixelFormat!));
        
        // Convert packed RGB directly to YUV444 at source level to avoid vspipe Y4M limitation.
        return depth switch
        {
            > 10 => "YUV444P16",
            9 or 10 => "YUV444P10",
            _ => "YUV444P8"
        };
    }

    private static int GetPackedRgbBitDepthFromName(string pixelFormat)
    {
        if (pixelFormat.Contains("64", StringComparison.OrdinalIgnoreCase)
            || pixelFormat.Contains("48", StringComparison.OrdinalIgnoreCase)
            || pixelFormat.Contains("16", StringComparison.OrdinalIgnoreCase))
            return 16;
        if (pixelFormat.Contains("14", StringComparison.OrdinalIgnoreCase)) return 14;
        if (pixelFormat.Contains("12", StringComparison.OrdinalIgnoreCase)) return 12;
        if (pixelFormat.Contains("10", StringComparison.OrdinalIgnoreCase)
            || pixelFormat.Contains("30", StringComparison.OrdinalIgnoreCase))
            return 10;
        if (pixelFormat.Contains("9", StringComparison.OrdinalIgnoreCase)
            || pixelFormat.Contains("27", StringComparison.OrdinalIgnoreCase))
            return 9;
        return 8;
    }

    public static bool IsYuvRgbOrGray(string? pixelFormat)
    {
        if (string.IsNullOrWhiteSpace(pixelFormat)) return false;

        return pixelFormat.Contains("yuv", StringComparison.OrdinalIgnoreCase)
            || IsRgb(pixelFormat)
            || pixelFormat.Contains("gray", StringComparison.OrdinalIgnoreCase);
    }

    public static bool HasSupportedChroma(JsonElement stream)
    {
        string? pixelFormat = TryGetString(stream, "pix_fmt");
        if (string.IsNullOrWhiteSpace(pixelFormat)) return false;

        if (pixelFormat.Contains("444", StringComparison.OrdinalIgnoreCase)
            || IsRgb(pixelFormat)
            || pixelFormat.Contains("gray", StringComparison.OrdinalIgnoreCase))
            return true;

        string? chromaLocation = TryGetString(stream, "chroma_location");
        return pixelFormat.Contains("yuv", StringComparison.OrdinalIgnoreCase)
            && (chromaLocation?.Equals("left", StringComparison.OrdinalIgnoreCase) == true
                || chromaLocation?.Equals("topleft", StringComparison.OrdinalIgnoreCase) == true);
    }

    public static int GetBitDepth(JsonElement stream)
    {
        if (TryGetInt(stream, "bits_per_raw_sample", out int rawBits)) return rawBits;
        if (TryGetInt(stream, "bits_per_sample", out int sampleBits)) return sampleBits;

        string pixFmt = TryGetString(stream, "pix_fmt") ?? string.Empty;
        if (pixFmt.Contains("9", StringComparison.OrdinalIgnoreCase)) return 9;
        if (pixFmt.Contains("10", StringComparison.OrdinalIgnoreCase)) return 10;
        if (pixFmt.Contains("12", StringComparison.OrdinalIgnoreCase)) return 12;
        if (pixFmt.Contains("14", StringComparison.OrdinalIgnoreCase)) return 14;
        if (pixFmt.Contains("16", StringComparison.OrdinalIgnoreCase)) return 16;
        return string.IsNullOrWhiteSpace(pixFmt) ? 0 : 8;
    }

    public static int GetChromaSubsamplingDepth(string? pixelFormat)
    {
        if (string.IsNullOrWhiteSpace(pixelFormat)) return -2;
        if (pixelFormat.Contains("411", StringComparison.OrdinalIgnoreCase)) return 2;
        if (pixelFormat.Contains("444", StringComparison.OrdinalIgnoreCase)
            || IsRgb(pixelFormat)
            || pixelFormat.Contains("gray", StringComparison.OrdinalIgnoreCase)
            || pixelFormat.Contains("400", StringComparison.OrdinalIgnoreCase))
            return 0;
        if (pixelFormat.Contains("420", StringComparison.OrdinalIgnoreCase)
            || pixelFormat.Contains("422", StringComparison.OrdinalIgnoreCase)
            || pixelFormat.Contains("nv12", StringComparison.OrdinalIgnoreCase)
            || pixelFormat.Contains("nv16", StringComparison.OrdinalIgnoreCase)
            || pixelFormat.Contains("nv21", StringComparison.OrdinalIgnoreCase)
            || pixelFormat.Contains("p010", StringComparison.OrdinalIgnoreCase)
            || pixelFormat.Contains("p016", StringComparison.OrdinalIgnoreCase)
            || pixelFormat.Contains("p210", StringComparison.OrdinalIgnoreCase)
            || pixelFormat.Contains("p216", StringComparison.OrdinalIgnoreCase))
            return 1;
        return -2;
    }

    public static int GetResolutionScaleStep(string? pixelFormat)
    {
        if (string.IsNullOrWhiteSpace(pixelFormat)) return 2;
        if (pixelFormat.Contains("rgb", StringComparison.OrdinalIgnoreCase)
            || pixelFormat.Contains("gbr", StringComparison.OrdinalIgnoreCase)
            || pixelFormat.Contains("bgr", StringComparison.OrdinalIgnoreCase))
            return 1;
        return pixelFormat.Contains("411", StringComparison.OrdinalIgnoreCase) ? 4 : 2;
    }
}
