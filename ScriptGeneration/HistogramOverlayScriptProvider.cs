using System.IO;

namespace OneColumnEncoder.ScriptGeneration;

/// <summary>
/// Builds the histogram overlay sections for the preview scripts. The VapourSynth overlay
/// follows the source frame (width ratio plus native histogram aspect, limited by the
/// source height/margins), and numpy draws the three plane histograms directly at that native
/// output size instead of upscaling the 256px histogram plugin strip. Resizes that change bit
/// depth are unreliable in this VapourSynth build, so the scope is computed at the source depth
/// and the composite happens in numpy. No FFmpeg process is involved in the VapourSynth preview
/// line. The panel is opaque (the source frame never shows through): each graph gets a colored
/// background identifying its plane and the histogram bars are drawn white on top, like the
/// scope reference. The AviSynth overlay is a self-contained function call inserted after the
/// filter chain, so the implicit Last update forwards the composited clip to the output.
/// </summary>
public static class HistogramOverlayScriptProvider
{
    public const string PluginFileName = "histogram_vs.dll";

    public static string PluginPath => Path.Combine(LsmashPluginPathProvider.PluginsDirectory, PluginFileName);

    private const string AvsHistogramFunction = """
function AddHist(clip c) {
    # Panel width = 17% of the current frame width height follows the
    # 843:600 panel aspect. Both shrink together when the source frame minus the 24px
    # margins cannot fit the panel.
    aw = Max(2, c.Width - 48)
    ah = Max(2, c.Height - 48)
    hw = Max(2, Round(c.Width * 0.17))
    hh = Max(2, Round(hw * 843.0 / 600.0))
    fit = Min(1.0, Min(aw / Float(hw), ah / Float(hh)))
    # YUV 4:2:0 resizers require even dimensions.
    hw = Max(2, Floor(hw * fit / 2.0) * 2)
    hh = Max(2, Floor(hh * fit / 2.0) * 2)

    # Histogram only (keepsource=false), aligned with the source bit depth (8-12).
    # markers=true (default) keeps the per-plane colored backgrounds and the calibration marks;
    # crop the reserved marker strip away before stretching the graph into the panel.
    hb = Min(12, Max(8, c.BitsPerComponent))
    hist = c.Histogram(mode="levels", keepsource=false, bits=hb)
    hist = hist.Crop(0, 0, 0, -16)
    hist = hist.BicubicResize(hw, hh)

    # Top-right corner with a 24px margin; Overlay keeps the base clip format.
    return Overlay(c, hist, x=Max(0, c.Width - hw - 24), y=24)
}
""";

    /// <summary>
    /// Wraps an AviSynth script body with the histogram helper and calls it as a standalone
    /// expression after the body, so AviSynth's implicit Last update feeds the composited clip
    /// to the output without assigning any variable.
    /// </summary>
    public static string BuildAvsHistogramScript(string script) =>
        $"{AvsHistogramFunction.ReplaceLineEndings("\r\n")}\r\n{script}\r\nAddHist(Last)";

    public static string BuildOverlaySection()
    {
        return """
# ===== Histogram overlay (VapourSynth script only) =====
# Panel sizing follows the source frame: width is a fraction of source width, height uses
# the panel aspect, then both shrink together when source height/width minus margins cannot fit.
HIST_WIDTH_RATIO = 600.0 / 3840.0
HIST_ASPECT = 843.0 / 600.0
HIST_SAMPLE_H = 256
HIST_STRIP_H = 240
MARGIN = 24
HIST_FACTOR = 80.0
HIST_LOG = 1
import numpy as np

# Opaque panel backgrounds, 8-bit limited-range YUV / plain RGB per graph half:
# gap rows, luma graph (neutral), U graph (olive | purple), V graph (teal | red).
BG_ROWS = [(47, 128, 128),
           (68, 128, 128), (68, 128, 128),
           (92, 99, 125), (98, 162, 128),
           (100, 127, 94), (81, 119, 168)]
BG_RGB = [(36, 36, 36),
          (60, 60, 60), (60, 60, 60),
          (84, 96, 28), (96, 88, 168),
          (36, 116, 96), (148, 56, 56)]

def build_overlay(clip):
    base_bits = clip.format.bits_per_sample
    is_rgb_src = clip.format.color_family == vs.RGB
    if is_rgb_src:
        base = clip
    else:
        base = core.resize.Bicubic(clip, format=getattr(vs, "YUV444P" + str(base_bits)))
    # Integer samples are MSB-aligned in VapourSynth, so scale8 maps raw samples back to
    # the 8-bit code range used for histogram bins and panel colors.
    scale8 = 1 << max(0, base_bits - 8)
    rows8 = np.array(BG_RGB if is_rgb_src else BG_ROWS, dtype=np.float32)
    if not is_rgb_src:
        rows8 = rows8 * scale8
    white = np.array([255.0] * 3 if is_rgb_src else [235.0, 128.0, 128.0]) * (1.0 if is_rgb_src else scale8)

    avail_w = max(1, clip.width - 2 * MARGIN)
    avail_h = max(1, clip.height - 2 * MARGIN)
    hist_w = clip.width * HIST_WIDTH_RATIO
    hist_h = hist_w * HIST_ASPECT
    fit = min(1.0, avail_w / hist_w, avail_h / hist_h)
    hist_w = min(avail_w, max(1, int(round(hist_w * fit))))
    hist_h = min(avail_h, max(1, int(round(hist_h * fit))))

    left = base.width - hist_w - MARGIN
    top = MARGIN

    # Opaque panel: colored background per graph (rows 0-63/80-143/160-223 of the
    # 240-row reference are graphs, the rest are gaps), white bars drawn natively at
    # the target panel resolution below.
    scale = hist_h / float(HIST_STRIP_H)
    strip_row = np.arange(hist_h) / scale
    graph = (strip_row // 80).astype(np.int64)
    in_graph = (strip_row % 80) < 64
    half = (np.arange(hist_w) >= hist_w // 2).astype(np.int64)
    cid = np.where(in_graph[:, None], graph[:, None] * 2 + half[None, :], -1)
    bg = rows8[cid + 1]

    bin_x = np.minimum(255, (np.arange(hist_w) * 256) // hist_w)
    row_idx = np.arange(hist_h)[:, None]
    bands = []
    for g in range(3):
        y0 = int(round(g * 80 * hist_h / float(HIST_STRIP_H)))
        y1 = int(round((g * 80 + 64) * hist_h / float(HIST_STRIP_H)))
        bands.append((y0, max(y0, y1)))

    # Histogram statistics come from a small resized copy; the bars themselves are then
    # drawn at the final panel resolution so there is no upscale blur/distortion.
    sample_w = max(2, int(round(HIST_SAMPLE_H * clip.width / clip.height)))
    sample_w = (sample_w // 2) * 2
    sample = core.resize.Bilinear(clip, width=sample_w, height=HIST_SAMPLE_H, format=base.format)

    def blend(n, f):
        bars = np.zeros((hist_h, hist_w), dtype=bool)
        sample_frame = f[1]
        for p in range(3):
            arr = np.asarray(sample_frame[p])
            total = arr.shape[0] * arr.shape[1]
            if scale8 > 1:
                shift = base_bits - 8
                bins = ((arr.astype(np.uint32) + (scale8 >> 1)) >> shift).ravel()
            else:
                bins = arr.ravel()
            counts = np.bincount(bins, minlength=256)
            clampval = int(total * HIST_FACTOR / 100.0)
            counts = np.minimum(counts, max(0, clampval))
            maxval = float(counts.max())
            if maxval <= 0.0:
                continue
            if HIST_LOG:
                frac = np.log2(counts.astype(np.float64) + 1.0) / np.log2(maxval + 1.0)
            else:
                frac = counts.astype(np.float64) / maxval
            y0, y1 = bands[p]
            band_h = y1 - y0
            if band_h <= 0:
                continue
            bar_h = np.rint(frac[bin_x] * band_h).astype(np.int64)
            bars[y0:y1, :] = row_idx[y0:y1] >= (y1 - bar_h)[None, :]

        out = f[0].copy()
        for p in range(3):
            region = np.asarray(out[p])[top:top + hist_h, left:left + hist_w]
            filled = np.where(bars, white[p], bg[..., p])
            region[...] = np.rint(filled).astype(region.dtype)
        return out

    return core.resize.Bicubic(core.std.ModifyFrame(base, [base, sample], blend), format=clip.format)

ref = build_overlay(ref)
ref.set_output(0)
src = build_overlay(src)
""";
    }
}
