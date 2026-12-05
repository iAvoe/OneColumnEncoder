using System.Text.RegularExpressions;
using OneColumnEncoder.Models;

namespace OneColumnEncoder.FFmpeg;

/// <summary>
/// Coarse pixel-format family used by filter and pipeline decisions.
/// </summary>
public enum PixelFormatFamily
{
    Unknown,
    Gray,
    YuvPlanar,
    YuvPlanarWithAlpha,
    YuvSemiPlanar,
    PlanarRgb,
    PackedRgb
}

/// <summary>
/// Chroma subsampling resolved from an ffmpeg pixel-format name.
/// </summary>
public enum PixelFormatSubsampling
{
    Unknown,
    Mono,
    Yuv410,
    Yuv411,
    Yuv420,
    Yuv422,
    Yuv440,
    Yuv444,
    YuvOther
}

/// <summary>
/// Parsed view of an ffmpeg pixel-format name (e.g. <c>yuv422p10le</c>).
///
/// The name-based <see cref="Has"/> / <see cref="StartsWith"/> checks deliberately mirror
/// the historical <c>string.Contains</c> rules so callers can be migrated without changing
/// any generated command. Two legacy scans are kept on purpose because they disagree with
/// each other and with <see cref="Depth"/>; they are documented per property and are
/// candidates for a later, deliberate fix:
/// <list type="bullet">
/// <item><see cref="LegacyScanDepth"/> — <c>FFProbePixelFormatRules.GetBitDepth</c> order (9,10,12,14,16).</item>
/// <item><see cref="SuffixScanDepth"/> — <c>PipeBufferSizeConverter</c> order (10le/12le/14le/16le).</item>
/// </list>
/// </summary>
public sealed class PixelFormatDescriptor
{
    private static readonly PixelFormatDescriptor EmptyInstance = new(null);

    /// <summary>Descriptor for a missing/blank pixel format.</summary>
    public static PixelFormatDescriptor Empty => EmptyInstance;

    public static PixelFormatDescriptor Create(string? pixelFormat) =>
        string.IsNullOrWhiteSpace(pixelFormat) ? EmptyInstance : new PixelFormatDescriptor(pixelFormat);

    private PixelFormatDescriptor(string? pixelFormat)
    {
        Raw = pixelFormat?.Trim() ?? string.Empty;
        Normalized = Raw.ToLowerInvariant();

        // Name facts. These replace the scattered string.Contains checks one-for-one.
        LooksLikeYuv = Has("yuv");
        LooksLikeRgb = Has("rgb") || Has("bgr") || Has("gbr");
        LooksLikeGray = Has("gray");
        IsPackedRgb = LooksLikeRgb && !Has("gbr");
        HasAlpha = StartsWith("yuva") || StartsWith("gbrap") || StartsWith("rgba")
            || StartsWith("bgra") || Normalized == "argb" || Normalized == "abgr";

        bool semiPlanarLike = Has("nv12") || Has("nv21") || Has("nv16")
            || Has("p010") || Has("p016") || Has("p210") || Has("p216");
        IsYuvName = LooksLikeYuv || semiPlanarLike;

        Family = Normalized.Length == 0
            ? PixelFormatFamily.Unknown
            : LooksLikeYuv
                ? (HasAlpha ? PixelFormatFamily.YuvPlanarWithAlpha : PixelFormatFamily.YuvPlanar)
                : LooksLikeGray
                    ? PixelFormatFamily.Gray
                    : IsPackedRgb
                        ? PixelFormatFamily.PackedRgb
                        : Has("gbr")
                            ? PixelFormatFamily.PlanarRgb
                            : semiPlanarLike
                                ? PixelFormatFamily.YuvSemiPlanar
                                : PixelFormatFamily.Unknown;

        // Same branch order as the historical GetChromaSubsampling, including the rule that
        // "444" only counts for YUV names and that unknown-but-YUV names become YuvOther.
        Subsampling = Normalized.Length == 0
            ? PixelFormatSubsampling.Unknown
            : Has("444")
                ? (IsYuvName ? PixelFormatSubsampling.Yuv444 : PixelFormatSubsampling.Unknown)
                : Has("422") || Has("nv16") || Has("p210") || Has("p216")
                    ? PixelFormatSubsampling.Yuv422
                    : Has("420") || Has("nv12") || Has("nv21") || Has("p010") || Has("p016")
                        ? PixelFormatSubsampling.Yuv420
                        : LooksLikeYuv
                            ? PixelFormatSubsampling.YuvOther
                            : PixelFormatSubsampling.Unknown;

        // Name-parsed depth (0 when the name does not encode one, e.g. p010le or rgb24).
        Match match = Normalized.Length == 0
            ? Match.Empty
            : RegexProviderM.PixelFormatRegex().Match(Normalized);
        IsRecognizedName = match.Success;
        if (match.Success)
        {
            NameFamilyToken = match.Groups["family"].Value.ToLowerInvariant();
            NameSubsamplingToken = match.Groups["sub"].Value;
            Depth = int.TryParse(match.Groups["depth"].Value, out int depth) ? depth : 0;
        }

        // Quirk: GetBitDepth scans bare digits in this order, so bgr48le resolves to 8.
        LegacyScanDepth = Has("9") ? 9
            : Has("10") ? 10
            : Has("12") ? 12
            : Has("14") ? 14
            : Has("16") ? 16
            : Normalized.Length == 0 ? 0 : 8;

        // Quirk: PipeBufferSizeConverter only understands explicit little/big-endian suffixes.
        SuffixScanDepth = Has("10le") || Has("10be") ? 10
            : Has("12le") || Has("12be") ? 12
            : Has("14le") || Has("14be") ? 14
            : Has("16le") || Has("16be") ? 16
            : 8;

        double bytesPerChannel = SuffixScanDepth / 8.0;
        LegacyBytesPerPixel = Has("gray") || Has("yuv400p") ? bytesPerChannel
            : Has("rgb") || Has("gbr") || Has("bgr") || Has("444") ? 3 * bytesPerChannel
            : Has("422") || Has("nv16") ? 2 * bytesPerChannel
            : 1.5 * bytesPerChannel;

        // Quirk: encoder chroma-location arguments are skipped only for these families.
        // Mirrors the old GetChromaSubsamplingDepth(...) > 0 test (411/420/422 and nv/p
        // semi-planar names count as subsampled; 444/rgb/gray/400 do not).
        HasSubsampledChroma = Normalized.Length != 0
            && (Has("411")
                || (!Has("444") && !LooksLikeRgb && !Has("gray") && !Has("400")
                    && (Has("420") || Has("422")
                        || Has("nv12") || Has("nv16") || Has("nv21")
                        || Has("p010") || Has("p016") || Has("p210") || Has("p216"))));
    }

    /// <summary>Trimmed pixel-format name as reported by ffprobe.</summary>
    public string Raw { get; }

    /// <summary>Lower-case form used by every name check.</summary>
    public string Normalized { get; }

    /// <summary>Coarse family; see <see cref="PixelFormatFamily"/> for the mapping rules.</summary>
    public PixelFormatFamily Family { get; }

    /// <summary>Resolved chroma subsampling (historical <c>GetChromaSubsampling</c> semantics).</summary>
    public PixelFormatSubsampling Subsampling { get; }

    /// <summary>Bit depth encoded in the name (0 when absent, e.g. <c>p010le</c>).</summary>
    public int Depth { get; }

    /// <summary>Regex family group text (e.g. <c>yuv</c>, <c>gbrp</c>, <c>p010</c>); empty if unrecognised.</summary>
    public string NameFamilyToken { get; } = string.Empty;

    /// <summary>Regex subsampling group text (420/422/444/410/411); empty when absent.</summary>
    public string NameSubsamplingToken { get; } = string.Empty;

    /// <summary>True when <c>RegexProviderM.PixelFormatRegex</c> recognised the name.</summary>
    public bool IsRecognizedName { get; }

    public bool LooksLikeYuv { get; }
    public bool LooksLikeRgb { get; }
    public bool LooksLikeGray { get; }
    /// <summary>Historical <c>IsYuv</c>: <c>yuv*</c> plus the nv/p semi-planar names.</summary>
    public bool IsYuvName { get; }
    public bool IsPackedRgb { get; }
    public bool HasAlpha { get; }

    /// <summary>Legacy <c>GetBitDepth</c> name scan (documented quirk, see type remarks).</summary>
    public int LegacyScanDepth { get; }

    /// <summary>Legacy <c>PipeBufferSizeConverter</c> suffix scan (documented quirk).</summary>
    public int SuffixScanDepth { get; }

    /// <summary>Legacy bytes-per-pixel estimate (documented quirk: ignores bits_per_raw_sample).</summary>
    public double LegacyBytesPerPixel { get; }

    /// <summary>True when encoder chroma-location arguments should be emitted.</summary>
    public bool HasSubsampledChroma { get; }

    /// <summary>Name-level token test, equivalent to the historical case-insensitive <c>Contains</c>.</summary>
    public bool Has(string token) => Normalized.Contains(token, StringComparison.Ordinal);

    /// <summary>Name-level prefix test, equivalent to the historical case-insensitive <c>StartsWith</c>.</summary>
    public bool StartsWith(string token) => Normalized.StartsWith(token, StringComparison.Ordinal);
}

/// <summary>
/// Builds ffmpeg pixel-format names from resolved subsampling + bit depth.
/// </summary>
public static class PixelFormatNames
{
    /// <summary>
    /// Returns the planar YUV name for a 4:2:0 or 4:2:2 target, or null for unsupported depths.
    /// </summary>
    public static string? Yuv(PixelFormatSubsampling subsampling, int bitDepth) => subsampling switch
    {
        PixelFormatSubsampling.Yuv420 => bitDepth switch
        {
            8 => "yuv420p",
            9 => "yuv420p9le",
            10 => "yuv420p10le",
            12 => "yuv420p12le",
            14 => "yuv420p14le",
            16 => "yuv420p16le",
            _ => null
        },
        PixelFormatSubsampling.Yuv422 => bitDepth switch
        {
            8 => "yuv422p",
            9 => "yuv422p9le",
            10 => "yuv422p10le",
            12 => "yuv422p12le",
            14 => "yuv422p14le",
            16 => "yuv422p16le",
            _ => null
        },
        _ => null
    };
}
