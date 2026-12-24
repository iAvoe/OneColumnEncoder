using System.IO;

namespace OneColumnEncoder.ScriptGeneration;

/// <summary>
/// Builds the VapourSynth-side histogram overlay section for the preview script. The new
/// histogram_vs.dll plugin provides core.hist.Levels; numpy draws the top-right panel.
/// Resizes that change bit depth are unreliable in this VapourSynth build, so the scope is
/// computed at the source depth and the composite happens in numpy. No FFmpeg process is
/// involved in the VapourSynth preview line. The panel is opaque (the source frame never
/// shows through): each graph gets a colored background identifying its plane and the
/// histogram bars are drawn white on top, like the scope reference.
/// </summary>
public static class HistogramOverlayScriptProvider
{
    public const string PluginFileName = "histogram_vs.dll";

    public static string PluginPath => Path.Combine(LsmashPluginPathProvider.PluginsDirectory, PluginFileName);

    public static string BuildOverlaySection()
    {
        return $"""
if not hasattr(core, "hist"):
    core.std.LoadPlugin(r"{PluginPath}")
import numpy as np

# ===== Histogram overlay (VapourSynth script only) =====
# hist.Levels draws three 256x64 graphs (one per plane, 16px gaps) in the top
# 240 rows of the 256px scope strip it appends on the right; the rest is black.
# Its integer samples are packed as raw values (val << (bps - 8)), which the
# numpy blend below unpacks back to the source range.
HIST_W = 600
HIST_H = 843
HIST_STRIP_H = 240
MARGIN = 24
HIST_FACTOR = 80.0
HIST_LOG = 1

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
    is_rgb_src = clip.format.subsampling_h == -3
    if is_rgb_src:
        base = clip
    else:
        base = core.resize.Bicubic(clip, format=getattr(vs, "YUV444P" + str(base_bits)))
    # hist.Levels packs integer samples as raw values (val << (bps - 8)); frames store
    # MSB-aligned limited-range values, which scale exactly by << (bps - 8).
    scale8 = 1 << max(0, base_bits - 8)
    white_raw = 235 * scale8

    # Scope chain stays at the source depth: depth-changing resizes saturate in this
    # VapourSynth build, so Levels runs on the native-depth clip directly.
    small_w = max(2, int(round(256 * clip.width / clip.height)))
    small_w = (small_w // 2) * 2
    small = core.resize.Bilinear(clip, width=small_w, height=256, format=base.format)
    hist_full = core.hist.Levels(small, factor=HIST_FACTOR, log=HIST_LOG)
    hist_crop = core.std.CropRel(hist_full, left=small_w, right=0, top=0, bottom=hist_full.height - HIST_STRIP_H)
    hist_w = min(HIST_W, max(64, clip.width - 2 * MARGIN - 1))
    hist_h = min(HIST_H, max(48, int(round(HIST_H * hist_w / HIST_W))), max(64, clip.height - 2 * MARGIN - 1))
    hist = core.resize.Bilinear(hist_crop, width=hist_w, height=hist_h, format=base.format)

    left = base.width - hist_w - MARGIN
    top = MARGIN

    # Opaque panel: colored background per graph (rows 0-63/80-143/160-223 of the strip
    # are graphs, the rest are gaps), white bars mixed in by the scope's own luma.
    scale = hist_h / float(HIST_STRIP_H)
    strip_row = np.arange(hist_h) / scale
    graph = (strip_row // 80).astype(np.int64)
    in_graph = (strip_row % 80) < 64
    half = (np.arange(hist_w) >= hist_w // 2).astype(np.int64)
    cid = np.where(in_graph[:, None], graph[:, None] * 2 + half[None, :], -1)

    rows8 = np.array(BG_RGB if is_rgb_src else BG_ROWS, dtype=np.float32)
    if not is_rgb_src:
        rows8 = rows8 * scale8
    white = np.array([255.0] * 3 if is_rgb_src else [235.0, 128.0, 128.0]) * (1.0 if is_rgb_src else scale8)
    bg = rows8[cid + 1]

    def blend(n, f):
        out = f[0].copy()
        t = np.clip(np.asarray(f[1][0]).astype(np.float32) / white_raw, 0.0, 1.0)
        for p in range(3):
            region = np.asarray(out[p])[top:top + hist_h, left:left + hist_w]
            filled = bg[..., p] * (1.0 - t) + white[p] * t
            region[...] = np.rint(filled).astype(region.dtype)
        return out

    return core.resize.Bicubic(core.std.ModifyFrame(base, [base, hist], blend), format=clip.format)

ref = build_overlay(ref)
ref.set_output(0)
src = build_overlay(src)
""";
    }
}