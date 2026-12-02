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
    /// 解析 hwupload 前（滤镜输入）的 format 参数值，确保兼容 nlmeans_vulkan。
    /// </summary>
    /// <param name="sourcePixFmt">源像素格式，如 yuv420p、rgb24、bgra、yuv422p10le 等</param>
    /// <returns>兼容 nlmeans_vulkan 的格式</returns>
    public static string ResolveUploadFormat(string? sourcePixFmt)
    {
        if (string.IsNullOrWhiteSpace(sourcePixFmt))
        {
            return "yuv420p";
        }

        string fmt = sourcePixFmt.Trim().ToLowerInvariant();

        // 1. If already in supported list, use directly
        if (Supported8BitFormats.Contains(fmt) || Supported10BitFormats.Contains(fmt))
        {
            return fmt;
        }

        // 2. Parse format
        Match match = RegexProviderM.PixelFormatRegex().Match(fmt);
        if (!match.Success)
        {
            return "yuv420p"; // fallback
        }

        string family = match.Groups["family"].Value.ToLowerInvariant();
        string sub = match.Groups["sub"].Value;
        string depthStr = match.Groups["depth"].Value;

        // 3. Determine bit depth
        int targetBitDepth = ResolveTargetBitDepth(family, fmt, depthStr);
        bool use10Bit = targetBitDepth == 10;

        // 4. Map based on format family
        if (family == "gray")
        {
            return use10Bit ? "gray10le" : "gray";
        }

        // RGB/BGR/GBRP series -> gbrp or gbrp10le
        if (family.StartsWith("rgb", StringComparison.Ordinal) ||
            family.StartsWith("bgr", StringComparison.Ordinal) ||
            family.StartsWith("argb", StringComparison.Ordinal) ||
            family.StartsWith("abgr", StringComparison.Ordinal) ||
            family.StartsWith("gbrp", StringComparison.Ordinal) ||
            family.StartsWith("gbra", StringComparison.Ordinal))
        {
            return use10Bit ? "gbrp10le" : "gbrp";
        }

        // YUV/NV/P series -> resolve subsampling
        string resolvedSub = ResolveSubsampling(family, fmt, sub);
        string candidate = use10Bit ? $"yuv{resolvedSub}p10le" : $"yuv{resolvedSub}p";

        // Validate candidate format is in supported list
        if (IsSupported(candidate))
        {
            return candidate;
        }

        // Fallback to 420
        return use10Bit ? "yuv420p10le" : "yuv420p";
    }

    /// <summary>
    /// 解析 hwdownload 后（y4m 管道输出）的 format 参数值，确保兼容 y4m 管道。
    /// </summary>
    /// <param name="sourcePixFmt">源像素格式</param>
    /// <param name="allow10BitOutput">是否允许 10-bit 输出；默认 true</param>
    /// <returns>兼容 y4m 的格式</returns>
    public static string ResolveY4mOutputFormat(string? sourcePixFmt, bool allow10BitOutput = true)
    {
        if (!allow10BitOutput)
        {
            return "yuv420p";
        }

        if (string.IsNullOrWhiteSpace(sourcePixFmt))
        {
            return "yuv420p";
        }

        string fmt = sourcePixFmt.Trim().ToLowerInvariant();

        // Parse bit depth
        Match match = RegexProviderM.PixelFormatRegex().Match(fmt);
        if (match.Success)
        {
            string depthStr = match.Groups["depth"].Value;
            if (int.TryParse(depthStr, out int depth) && depth >= 10)
            {
                return "yuv420p10le";
            }
        }

        // Check common 10-bit formats
        if (fmt.Contains("10le", StringComparison.Ordinal) ||
            fmt.StartsWith("p010", StringComparison.Ordinal) ||
            fmt.StartsWith("p210", StringComparison.Ordinal))
        {
            return "yuv420p10le";
        }

        return "yuv420p";
    }

    private static int ResolveTargetBitDepth(string family, string rawPixFmt, string depthStr)
    {
        if (int.TryParse(depthStr, out int parsedDepth))
        {
            // nlmeans_vulkan supports 8 and 10 bit; >10 downgrade to 10
            return parsedDepth >= 10 ? 10 : 8;
        }

        // Common semi-planar/10-bit naming fallback (e.g., p010 / p210 / y210)
        if (family.StartsWith("p01", StringComparison.Ordinal) ||
            family.StartsWith("p21", StringComparison.Ordinal) ||
            rawPixFmt.Contains("10", StringComparison.Ordinal))
        {
            return 10;
        }

        return 8;
    }

    private static string ResolveSubsampling(string family, string fmt, string sub)
    {
        // If regex already captured subsampling
        if (!string.IsNullOrEmpty(sub) && SupportedSubsamplings.Contains(sub))
        {
            return sub;
        }

        // Common NV/P format mappings
        if (fmt.StartsWith("nv12", StringComparison.Ordinal) ||
            fmt.StartsWith("nv21", StringComparison.Ordinal) ||
            fmt.StartsWith("p010", StringComparison.Ordinal) ||
            fmt.StartsWith("p016", StringComparison.Ordinal))
        {
            return "420";
        }

        if (fmt.StartsWith("nv16", StringComparison.Ordinal) ||
            fmt.StartsWith("nv61", StringComparison.Ordinal) ||
            fmt.StartsWith("p210", StringComparison.Ordinal) ||
            fmt.StartsWith("p216", StringComparison.Ordinal))
        {
            return "422";
        }

        if (fmt.StartsWith("nv24", StringComparison.Ordinal) ||
            fmt.StartsWith("nv42", StringComparison.Ordinal))
        {
            return "444";
        }

        // Default to 420
        return "420";
    }

    private static bool IsSupported(string fmt)
    {
        return Supported8BitFormats.Contains(fmt) || Supported10BitFormats.Contains(fmt);
    }
}
