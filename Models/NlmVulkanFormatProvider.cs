using System;
using System.Collections.Generic;

namespace OneColumnEncoder.Models;

public static class NlmVulkanFormatProvider
{
    private static readonly HashSet<string> Supported8BitFormats = new(StringComparer.OrdinalIgnoreCase)
    {
        "yuv410p", "yuv411p", "yuv420p", "yuv422p", "yuv440p", "yuv444p",
        "yuvj444p", "yuvj440p", "yuvj422p", "yuvj420p", "yuvj411p",
        "gray", "gbrp"
    };

    private static readonly HashSet<string> Supported10BitFormats = new(StringComparer.OrdinalIgnoreCase)
    {
        "yuv410p10le", "yuv411p10le", "yuv420p10le", "yuv422p10le", "yuv440p10le", "yuv444p10le",
        "gray10le", "gbrp10le"
    };

    private static readonly HashSet<string> SupportedSubsamplings = new(StringComparer.Ordinal)
    {
        "410", "411", "420", "422", "440", "444"
    };

    /// <summary>
    /// True when <paramref name="pixFmt"/> can be uploaded to nlmeans_vulkan without a
    /// preceding conversion filter. Callers should use this to avoid emitting a redundant
    /// <c>format=...</c> before <c>hwupload</c>.
    /// </summary>
    /// <param name="pixFmt">pix_fmt of source such as yuv420p、rgb24、bgra、yuv422p10le</param>
    public static bool IsNlmeansCompatible(string? pixFmt) =>
        !string.IsNullOrWhiteSpace(pixFmt) &&
        IsSupported(PixelFormatDescriptor.Create(pixFmt).Normalized);

    /// <summary>
    /// Ensure upload format can be read by nlmeans_vulkan
    /// </summary>
    /// <param name="sourcePixFmt">pix_fmt of source such as yuv420p、rgb24、bgra、yuv422p10le</param>
    /// <returns>new pix_fmt if incompatible, which becomes a conversion ffmpeg filter parameter</returns>
    public static string ResolveUploadFormat(string? sourcePixFmt)
    {
        if (string.IsNullOrWhiteSpace(sourcePixFmt))
            return "yuv420p";

        PixelFormatDescriptor format = PixelFormatDescriptor.Create(sourcePixFmt);
        string fmt = format.Normalized;

        // 1. If already in supported list, use directly
        if (IsSupported(fmt))
            return fmt;

        // 2. Parse format
        if (!format.IsRecognizedName)
            return "yuv420p"; // fallback

        string family = format.NameFamilyToken;

        // 3. Determine bit depth
        int targetBitDepth = ResolveTargetBitDepth(format);
        bool use10Bit = targetBitDepth == 10;

        // 4. Map based on format family
        if (family == "gray")
            return use10Bit ? "gray10le" : "gray";

        // RGB/BGR/GBRP series → gbrp or gbrp10le
        if (family.StartsWith("rgb", StringComparison.Ordinal) ||
            family.StartsWith("bgr", StringComparison.Ordinal) ||
            family.StartsWith("argb", StringComparison.Ordinal) ||
            family.StartsWith("abgr", StringComparison.Ordinal) ||
            family.StartsWith("gbrp", StringComparison.Ordinal) ||
            family.StartsWith("gbra", StringComparison.Ordinal))
            return use10Bit ? "gbrp10le" : "gbrp";

        // YUV/NV/P series → resolve subsampling
        string resolvedSub = ResolveSubsampling(format);
        string candidate = use10Bit ? $"yuv{resolvedSub}p10le" : $"yuv{resolvedSub}p";

        // Validate candidate format is in supported list
        if (IsSupported(candidate))
            return candidate;

        // Fallback to 420
        return use10Bit ? "yuv420p10le" : "yuv420p";
    }

    /// <summary>
    /// Formats the y4m pipe can carry without conversion. The ffmpeg yuv4mpegpipe muxer
    /// (run with -strict unofficial by the pipeline) and the x264/x265 y4m readers all
    /// accept these. Limited to the 8/10-bit formats nlmeans_vulkan can hand over.
    /// </summary>
    private static readonly HashSet<string> Y4mCompatibleFormats = new(StringComparer.OrdinalIgnoreCase)
    {
        // 8-bit planar
        "yuv420p", "yuv422p", "yuv444p",
        "yuvj420p", "yuvj422p", "yuvj444p",
        "gray",
        // 10-bit (allowed by -strict unofficial)
        "yuv420p10le", "yuv422p10le", "yuv444p10le",
        "gray10le"
    };

    private static readonly HashSet<string> Y4mCompatible10BitFormats = new(StringComparer.OrdinalIgnoreCase)
    {
        "yuv420p10le", "yuv422p10le", "yuv444p10le", "gray10le"
    };

    /// <summary>
    /// True when the y4m pipe can carry <paramref name="pixFmt"/> unchanged, so the caller
    /// can skip the conversion filter after <c>hwdownload</c>.
    /// </summary>
    /// <param name="pixFmt">pix_fmt that reaches the y4m pipe, i.e. the nlmeans upload format</param>
    /// <param name="allow10BitOutput">whether to allow 10-bit output; default true</param>
    public static bool IsY4mCompatible(string? pixFmt, bool allow10BitOutput = true)
    {
        if (string.IsNullOrWhiteSpace(pixFmt))
            return false;

        string fmt = PixelFormatDescriptor.Create(pixFmt).Normalized;
        return Y4mCompatibleFormats.Contains(fmt) &&
            (allow10BitOutput || !Y4mCompatible10BitFormats.Contains(fmt));
    }

    /// <summary>
    /// Ensure output format can be read by y4m pipeline after hwdownload.
    /// If the format reaching the pipe is already y4m-compatible it is returned unchanged,
    /// so the caller does not add a second conversion. Previously a yuv422p10le source
    /// produced "format=yuv422p10le,format=yuv420p10le", dropping quality and wasting time.
    /// </summary>
    /// <param name="sourcePixFmt">pix_fmt that reaches the y4m pipe, i.e. the nlmeans upload format</param>
    /// <param name="allow10BitOutput">whether to allow 10-bit output; default true</param>
    /// <returns>pix_fmt compatible with y4m pipe</returns>
    public static string ResolveY4mOutputFormat(string? sourcePixFmt, bool allow10BitOutput = true)
    {
        if (string.IsNullOrWhiteSpace(sourcePixFmt))
            return "yuv420p";

        PixelFormatDescriptor format = PixelFormatDescriptor.Create(sourcePixFmt);
        string fmt = format.Normalized;

        // Already accepted by the y4m pipe: keep it so the caller can skip the extra conversion.
        if (IsY4mCompatible(fmt, allow10BitOutput))
            return fmt;

        // Not pipe-compatible (or 10-bit while disallowed): convert once to the safest format.
        return allow10BitOutput && Is10BitFormat(format) ? "yuv420p10le" : "yuv420p";
    }

    private static bool Is10BitFormat(PixelFormatDescriptor format) =>
        format.Depth >= 10
        // Common semi-planar/10-bit naming fallback (e.g., p010 / p210)
        || format.Has("10le")
        || format.StartsWith("p010")
        || format.StartsWith("p210");

    private static int ResolveTargetBitDepth(PixelFormatDescriptor format)
    {
        // nlmeans_vulkan supports 8 and 10 bit; >10 downgrade to 10
        if (format.Depth > 0)
            return format.Depth >= 10 ? 10 : 8;

        // Common semi-planar/10-bit naming fallback (e.g., p010 / p210 / y210)
        if (format.NameFamilyToken.StartsWith("p01", StringComparison.Ordinal) ||
            format.NameFamilyToken.StartsWith("p21", StringComparison.Ordinal) ||
            format.Normalized.Contains("10", StringComparison.Ordinal))
            return 10;

        return 8;
    }

    private static string ResolveSubsampling(PixelFormatDescriptor format)
    {
        // If the name already captured subsampling
        string sub = format.NameSubsamplingToken;
        if (!string.IsNullOrEmpty(sub) && SupportedSubsamplings.Contains(sub))
            return sub;

        // Common NV/P format mappings
        if (format.StartsWith("nv12") ||
            format.StartsWith("nv21") ||
            format.StartsWith("p010") ||
            format.StartsWith("p016"))
            return "420";

        if (format.StartsWith("nv16") ||
            format.StartsWith("nv61") ||
            format.StartsWith("p210") ||
            format.StartsWith("p216"))
            return "422";

        if (format.StartsWith("nv24") ||
            format.StartsWith("nv42"))
            return "444";

        // Default to 420
        return "420";
    }

    private static bool IsSupported(string fmt) =>
        Supported8BitFormats.Contains(fmt) || Supported10BitFormats.Contains(fmt);

    /// <summary>
    /// 16-bit formats used for the processing chain. Only these families have a 16-bit name;
    /// the rarer 410/411/440 subsamplings have none, so they use the 4:2:0 name.
    /// </summary>
    private static readonly HashSet<string> Processing16BitFormats = new(StringComparer.OrdinalIgnoreCase)
    {
        "yuv420p16le", "yuv422p16le", "yuv444p16le", "gray16le", "gbrp16le"
    };

    /// <summary>
    /// True when <paramref name="pixFmt"/> is already 16-bit, so the chain needs neither the
    /// <c>format=...16le</c> envelope before <c>hwupload</c> nor the restore pair after
    /// <c>hwdownload</c>.
    /// </summary>
    public static bool Is16BitFormat(string? pixFmt)
    {
        if (string.IsNullOrWhiteSpace(pixFmt))
            return false;

        PixelFormatDescriptor format = PixelFormatDescriptor.Create(pixFmt);
        return format.Depth >= 16 || format.Has("16le") || format.Has("16be");
    }

    /// <summary>
    /// Format the whole chain runs in. Everything is converted to 16-bit because that path
    /// keeps the most quality; the selective 8-bit shortcuts dropped precision.
    /// </summary>
    /// <param name="sourcePixFmt">pix_fmt of source such as yuv420p、rgb24、bgra、yuv422p10le</param>
    public static string Resolve16BitFormat(string? sourcePixFmt)
    {
        if (string.IsNullOrWhiteSpace(sourcePixFmt))
            return "yuv420p16le";

        PixelFormatDescriptor format = PixelFormatDescriptor.Create(sourcePixFmt);
        if (!format.IsRecognizedName)
            return "yuv420p16le"; // fallback

        string family = format.NameFamilyToken;

        if (family.StartsWith("gray", StringComparison.Ordinal))
            return "gray16le";

        // RGB/BGR/GBRP series -> gbrp16le
        if (family.StartsWith("rgb", StringComparison.Ordinal) ||
            family.StartsWith("bgr", StringComparison.Ordinal) ||
            family.StartsWith("argb", StringComparison.Ordinal) ||
            family.StartsWith("abgr", StringComparison.Ordinal) ||
            family.StartsWith("gbrp", StringComparison.Ordinal) ||
            family.StartsWith("gbra", StringComparison.Ordinal))
            return "gbrp16le";

        // YUV/NV/P series -> keep the source subsampling when a 16-bit name exists for it
        string candidate = $"yuv{ResolveSubsampling(format)}p16le";
        return Processing16BitFormats.Contains(candidate) ? candidate : "yuv420p16le";
    }

    /// <summary>
    /// Format to restore after <c>hwdownload</c>: the source's own family and bit depth, but
    /// always one the y4m pipe can carry, so an RGB or 410/411/440 source is not handed
    /// straight back to the muxer.
    /// </summary>
    /// <param name="sourcePixFmt">pix_fmt of source such as yuv420p、rgb24、bgra、yuv422p10le</param>
    public static string ResolveRestoreFormat(string? sourcePixFmt) =>
        ResolveY4mOutputFormat(ResolveUploadFormat(sourcePixFmt));
}
