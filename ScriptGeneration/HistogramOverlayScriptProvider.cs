using System.IO;

namespace OneColumnEncoder.ScriptGeneration;

/// <summary>
/// Builds the histogram overlay sections for the preview scripts. VapourSynth renders the scope
/// with the bundled histogram_vs.dll (core.hist.Levels) at the integer scale closest to the
/// 17%-of-width panel target, then crops its scope strip and composites it at the same top-right
/// panel geometry as the AviSynth helper. The panel keeps the graph's native width and only
/// stretches its height with point (nearest-neighbor) resize, so the histogram bars and
/// calibration marks stay crisp instead of turning blurry; the width is point-resized only when
/// the 24px margins force the whole panel to shrink. No FFmpeg process is involved in the
/// VapourSynth preview line. The AviSynth overlay is a self-contained function call inserted
/// after the filter chain, so the implicit Last update forwards the composited clip to the output.
/// </summary>
public static class HistogramOverlayScriptProvider
{
    public const string PluginFileName = "histogram_vs.dll";

    public static string PluginPath => Path.Combine(LsmashPluginPathProvider.PluginsDirectory, PluginFileName);
    private const string AvsHistogramFunctionTemplate = """
function AddHist(clip c) {
    # Target 512px (scale=2); fall back only to 256px (scale=1) when the 24px margins
    # cannot fit the 512px panel. No fractional fit-shrinking is applied to the width.
    aw = Max(2, c.Width - 48)
    ah = Max(2, c.Height - 48)
    hw2 = 512
    # YUV 4:2:0 resizers require even dimensions (512 -> 720, 256 -> 360).
    hh2 = Max(2, Round(hw2 * 843.0 / 600.0 / 2.0) * 2)
    scale = (hw2 <= aw && hh2 <= ah) ? 2 : 1
    hw = 256 * scale
    hh = Max(2, Round(hw * 843.0 / 600.0 / 2.0) * 2)

    # Histogram only (keepsource=false). bits=8 gives a 256-bin, 256px-wide graph;
    # AviSynth Histogram() has no scale parameter, so PointResize performs the integer
    # horizontal magnification (1x/2x) plus height stretch to the 843:600 panel aspect.
    # AviSynth has no log scaling, so its bars stay linear while VS keeps log=1.
    # Crop the reserved 16-row strip away before scaling the 240-row graph into the panel.
    hist = __HISTOGRAM_SOURCE__.Histogram(mode="levels", factor=88, bits=8, keepsource=false)
    hist = hist.Crop(0, 0, 0, -16)
    hist = hist.PointResize(hw, hh)

    # Top-right corner with a 24px margin; Overlay keeps the base clip format.
    return Overlay(c, hist, x=Max(0, c.Width - hw - 24), y=Min(24, Max(0, c.Height - hh)))
}
""";

    /// <summary>
    /// Wraps an AviSynth script body with the histogram helper and calls it as a standalone
    /// expression after the body, so AviSynth's implicit Last update feeds the composited clip
    /// to the output without assigning any variable. RGB mode converts the histogram source to
    /// planar RGB so Histogram("levels") draws the colored R/G/B bars; the base clip stays as-is.
    /// </summary>
    public static string BuildAvsHistogramScript(string script, bool histogramRgbEnabled = false)
    {
        string histogramSource = histogramRgbEnabled ? "c.ConvertToPlanarRGB()" : "c";
        string helper = AvsHistogramFunctionTemplate
            .Replace("__HISTOGRAM_SOURCE__", histogramSource)
            .ReplaceLineEndings("\r\n");
        return $"{helper}\r\n{script}\r\nAddHist(Last)";
    }

    /// <summary>
    /// Builds the VapourSynth histogram overlay section: loads the bundled histogram plugin when
    /// missing, renders the Levels scope at the integer scale closest to the 17%-of-width panel
    /// target, keeps that native width while point-stretching only the graph height into the
    /// panel, and composites it top-right over both the A (ref) and B (src) preview clips.
    /// </summary>
    public static string BuildVpyHistogramScript()
    {
        return $"""
if not hasattr(core, "hist"):
    core.std.LoadPlugin(r"{PluginPath}")

# Histogram overlay 
HIST_TARGET_SCALE = 2
HIST_ASPECT = 843.0 / 600.0
HIST_NATIVE_W = 256
HIST_STRIP_H = 240
MARGIN = 24
HIST_FACTOR = 80.0
HIST_LOG = 1
HIST_TICKS = 3
HIST_RANGEBARS = 1
import numpy as np

def build_overlay(clip):
    base_bits = clip.format.bits_per_sample
    is_rgb_src = clip.format.color_family == vs.RGB
    if is_rgb_src:
        base = clip
    else:
        # YUV444 keeps the scope's colored backgrounds and calibration marks crisp.
        depth = "S" if clip.format.sample_type == vs.FLOAT else str(base_bits)
        base = core.resize.Bicubic(clip, format=getattr(vs, "YUV444P" + depth))

    avail_w = max(2, clip.width - 2 * MARGIN)
    avail_h = max(2, clip.height - 2 * MARGIN)

    # Target scale=2 (512px)£»resolution retreat by lowering scale (2 -> 1) , avoid using fit to resize
    hist_scale = HIST_TARGET_SCALE
    while hist_scale > 1:
        cand_w = HIST_NATIVE_W * hist_scale
        cand_h = max(2, int(round(cand_w * HIST_ASPECT)))
        if cand_w <= avail_w and cand_h <= avail_h:
            break
        hist_scale -= 1

    hist_w = HIST_NATIVE_W * hist_scale
    hist_h = max(2, int(round(hist_w * HIST_ASPECT)))

    # Very small resolution uses scale=1 (256px), give up if still too large
    if hist_w > base.width or hist_h > base.height:
        return clip

    hist_full = core.hist.Levels(
        base, factor=HIST_FACTOR, log=HIST_LOG, ticks=HIST_TICKS, rangebars=HIST_RANGEBARS,
        scale=hist_scale)
    hist_crop = core.std.CropRel(
        hist_full, left=base.width, right=0, top=0,
        bottom=max(0, hist_full.height - HIST_STRIP_H))

    # Skip width= passes, decide horizontal resolution entirely by Levels(scale=...); only stretch vertically when needed
    if hist_crop.height != hist_h:
        hist = core.resize.Point(hist_crop, height=hist_h)
    else:
        hist = hist_crop

    left = max(0, base.width - hist_w - MARGIN)
    top = min(MARGIN, max(0, base.height - hist_h))

    def blend(n, f):
        out = f[0].copy()
        h = f[1]
        for p in range(base.format.num_planes):
            region = np.asarray(out[p])[top:top + hist_h, left:left + hist_w]
            region[...] = np.asarray(h[p])
        return out

    out = core.std.ModifyFrame(base, [base, hist], blend)
    if base.format.id == clip.format.id:
        return out
    return core.resize.Bicubic(out, format=clip.format)

ref = build_overlay(ref)
ref.set_output(0)
src = build_overlay(src)
""";
    }
}
