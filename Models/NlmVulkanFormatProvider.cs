using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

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
    /// Ensure upload format can be read by nlmeans_vulkan
    /// </summary>
    /// <param name="sourcePixFmt">pix_fmt of source such as yuv420p、rgb24、bgra、yuv422p10le</param>
    /// <returns>new pix_fmt if incompatible, which becomes a conversion ffmpeg filter parameter</returns>
    public static string ResolveUploadFormat(string? sourcePixFmt)
    {
        if (string.IsNullOrWhiteSpace(sourcePixFmt))
            return "yuv420p";

        string fmt = sourcePixFmt.Trim().ToLowerInvariant();

        // 1. If already in supported list, use directly
        if (Supported8BitFormats.Contains(fmt) || Supported10BitFormats.Contains(fmt))
            return fmt;

        // 2. Parse format
        Match match = RegexProviderM.PixelFormatRegex().Match(fmt);
        if (!match.Success)
            return "yuv420p"; // fallback

        string family = match.Groups["family"].Value.ToLowerInvariant();
        string sub = match.Groups["sub"].Value;
        string depthStr = match.Groups["depth"].Value;

        // 3. Determine bit depth
        int targetBitDepth = ResolveTargetBitDepth(family, fmt, depthStr);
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
        string resolvedSub = ResolveSubsampling(fmt, sub);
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

        string fmt = sourcePixFmt.Trim().ToLowerInvariant();

        // Already accepted by the y4m pipe: keep it so the caller can skip the extra conversion.
        if (Y4mCompatibleFormats.Contains(fmt) &&
            (allow10BitOutput || !Y4mCompatible10BitFormats.Contains(fmt)))
            return fmt;

        // Not pipe-compatible (or 10-bit while disallowed): convert once to the safest format.
        return allow10BitOutput && Is10BitFormat(fmt) ? "yuv420p10le" : "yuv420p";
    }

    private static bool Is10BitFormat(string fmt)
    {
        Match match = RegexProviderM.PixelFormatRegex().Match(fmt);
        if (match.Success &&
            int.TryParse(match.Groups["depth"].Value, out int depth) && depth >= 10)
            return true;

        // Common semi-planar/10-bit naming fallback (e.g., p010 / p210)
        return fmt.Contains("10le", StringComparison.Ordinal) ||
               fmt.StartsWith("p010", StringComparison.Ordinal) ||
               fmt.StartsWith("p210", StringComparison.Ordinal);
    }

    private static int ResolveTargetBitDepth(string family, string rawPixFmt, string depthStr)
    {
        // nlmeans_vulkan supports 8 and 10 bit; >10 downgrade to 10
        if (int.TryParse(depthStr, out int parsedDepth))
            return parsedDepth >= 10 ? 10 : 8;

        // Common semi-planar/10-bit naming fallback (e.g., p010 / p210 / y210)
        if (family.StartsWith("p01", StringComparison.Ordinal) ||
            family.StartsWith("p21", StringComparison.Ordinal) ||
            rawPixFmt.Contains("10", StringComparison.Ordinal))
            return 10;

        return 8;
    }

    private static string ResolveSubsampling(string fmt, string sub)
    {
        // If regex already captured subsampling
        if (!string.IsNullOrEmpty(sub) && SupportedSubsamplings.Contains(sub))
            return sub;

        // Common NV/P format mappings
        if (fmt.StartsWith("nv12", StringComparison.Ordinal) ||
            fmt.StartsWith("nv21", StringComparison.Ordinal) ||
            fmt.StartsWith("p010", StringComparison.Ordinal) ||
            fmt.StartsWith("p016", StringComparison.Ordinal))
            return "420";

        if (fmt.StartsWith("nv16", StringComparison.Ordinal) ||
            fmt.StartsWith("nv61", StringComparison.Ordinal) ||
            fmt.StartsWith("p210", StringComparison.Ordinal) ||
            fmt.StartsWith("p216", StringComparison.Ordinal))
            return "422";

        if (fmt.StartsWith("nv24", StringComparison.Ordinal) ||
            fmt.StartsWith("nv42", StringComparison.Ordinal))
            return "444";

        // Default to 420
        return "420";
    }

    private static bool IsSupported(string fmt) =>
        Supported8BitFormats.Contains(fmt) || Supported10BitFormats.Contains(fmt);
}
