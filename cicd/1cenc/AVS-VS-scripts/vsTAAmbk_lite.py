import functools
import vapoursynth as vs

MODULE_NAME = 'vsTAAmbk'


def _depth(clip, bits):
    """Replace mvf.Depth for integer GRAY/YUV bit depth conversion using built-in resize (fmtc fallback)."""
    fmt = clip.format
    if fmt.bits_per_sample == bits:
        return clip
    dither_type = 'none' if bits > fmt.bits_per_sample else 'error_diffusion'
    try:
        target_fmt = vs.core.query_video_format(
            fmt.color_family, fmt.sample_type, bits, fmt.subsampling_w, fmt.subsampling_h
        )
    except AttributeError:
        target_fmt = vs.core.register_format(
            fmt.color_family, fmt.sample_type, bits, fmt.subsampling_w, fmt.subsampling_h
        )
    try:
        return vs.core.resize.Bicubic(clip, format=target_fmt.id, dither_type=dither_type)
    except vs.Error:
        dmode = 1 if bits > fmt.bits_per_sample else 3
        return vs.core.fmtc.bitdepth(clip, bits=bits, fulls=False, fulld=False, dmode=dmode)


def _limit_filter(flt, src, thr=1.0, elast=2.0):
    """Inline replacement for mvf.LimitFilter(flt, src, ref=None, thr=1.0, elast=2.0, force_expr=True)."""
    if flt.format.id != src.format.id:
        raise ValueError(MODULE_NAME + ': _limit_filter: flt and src format mismatch.')
    if flt.width != src.width or flt.height != src.height:
        raise ValueError(MODULE_NAME + ': _limit_filter: flt and src resolution mismatch.')

    fmt = flt.format
    value_range = (1 << fmt.bits_per_sample) - 1 if fmt.sample_type == vs.INTEGER else 1
    thr_scaled = thr * value_range / 255.0

    if thr_scaled <= 0:
        return src
    if thr_scaled >= value_range:
        return flt
    if elast <= 1:
        expr = f'x y - abs {thr_scaled} <= x y ?'
    else:
        thr_2 = thr_scaled * elast
        thr_slope = 1.0 / (thr_2 - thr_scaled)
        expr = (
            f'x y - abs {thr_scaled} <= x '
            f'x y - abs {thr_2} >= y '
            f'y x y - {thr_2} x y - abs - * {thr_slope} * + ? ?'
        )
    return vs.core.std.Expr([flt, src], expr)


def _awarp_thin(clip, depth, thresh=128):
    """Approximate warp.AWarpSharp2 using awarp.AWarp with a normalized Sobel + blur edge mask."""
    core = vs.core
    fmt = clip.format
    is_yuv = fmt.color_family == vs.YUV
    planes = [0] if is_yuv else None
    peak = (1 << fmt.bits_per_sample) - 1 if fmt.sample_type == vs.INTEGER else 1.0
    # Match ASobel's 8-bit thresh (default 128): map gradient >= thresh*peak/255 to peak
    norm_scale = 255.0 / max(1.0, min(255.0, float(thresh)))

    gx = core.std.Convolution(clip, [-1, 0, 1, -2, 0, 2, -1, 0, 1], planes=planes, saturate=False)
    gy = core.std.Convolution(clip, [-1, -2, -1, 0, 0, 0, 1, 2, 1], planes=planes, saturate=False)
    # std.Expr computes in float internally, so sqrt(gx^2 + gy^2) is safe for 8-16 bit int and 32-bit float
    mag_expr = f'x x * y y * + sqrt {norm_scale} * 0 max {peak} min'
    edge = core.std.Expr([gx, gy], [mag_expr, ''] if is_yuv else mag_expr)
    # divisor defaults to weight sum (16), keeping mask normalized in [0, peak]
    mask = core.std.Convolution(edge, [1, 2, 1, 2, 4, 2, 1, 2, 1], planes=planes)
    return core.awarp.AWarp(clip, mask, depth_h=int(depth))


class Clip:
    def __init__(self, clip):
        self.core = vs.core
        self.clip = clip
        if not isinstance(clip, vs.VideoNode):
            raise TypeError(MODULE_NAME + ': clip is invalid.')
        self.clip_width = clip.width
        self.clip_height = clip.height
        self.clip_bits = clip.format.bits_per_sample
        self.clip_color_family = clip.format.color_family
        self.clip_sample_type = clip.format.sample_type
        self.clip_id = clip.format.id
        self.clip_subsample_w = clip.format.subsampling_w
        self.clip_subsample_h = clip.format.subsampling_h
        self.clip_is_gray = clip.format.num_planes == 1


class AAParent(Clip):
    def __init__(self, clip, strength=0.0, down8=False):
        super(AAParent, self).__init__(clip)
        self.aa_clip = self.clip
        self.dfactor = 1 - max(min(strength, 0.5), 0)
        self.dw = round(self.clip_width * self.dfactor / 4) * 4
        self.dh = round(self.clip_height * self.dfactor / 4) * 4
        self.down8 = down8
        self.process_depth = self.clip_bits
        if down8 is True:
            self.down_8()
        if self.dfactor != 1:
            self.aa_clip = self.resize(self.aa_clip, self.dw, self.dh, shift=0)
        if self.clip_color_family is vs.GRAY:
            if self.clip_sample_type is not vs.INTEGER:
                raise TypeError(MODULE_NAME + ': clip must be integer format.')
        else:
            raise TypeError(MODULE_NAME + ': clip must be GRAY family.')

    def resize(self, clip, w, h, shift):
        try:
            resized = self.core.resize.Spline36(clip, w, h, src_top=shift)
        except vs.Error:
            resized = self.core.fmtc.resample(clip, w, h, sy=shift)
            if resized.format.bits_per_sample != self.process_depth:
                resized = _depth(resized, self.process_depth)
        return resized

    def down_8(self):
        self.process_depth = 8
        self.aa_clip = _depth(self.aa_clip, 8)

    def output(self, aaed):
        if self.process_depth != self.clip_bits:
            # 与完整版 mvf.LimitFilter(self.clip, Depth(aaed)) 顺序一致：
            # 小差异留第 1 参数（原片）——AA 未改变的平坦区域用原片补回 8-bit 往返的量化损失；
            # 大差异留第 2 参数（AA 结果）——边缘采用 AA。写反则边缘 AA 被原片取消
            return _limit_filter(self.clip, _depth(aaed, self.clip_bits), thr=1.0, elast=2.0)
        return aaed


class AAEedi3(AAParent):
    def __init__(self, clip, strength=0, down8=False, **args):
        super(AAEedi3, self).__init__(clip, strength, down8)
        self.eedi3_args = {
            'alpha': args.get('alpha', 0.5),
            'beta': args.get('beta', 0.2),
            'gamma': args.get('gamma', 20),
            'nrad': args.get('nrad', 3),
            'mdis': args.get('mdis', 30),
        }

        if not (hasattr(self.core, 'vszip') and hasattr(self.core.vszip, 'EEDI3')):
            raise RuntimeError(MODULE_NAME + ': vszip plugin (vszip.EEDI3) is required.')
        self.eedi3 = self.core.vszip.EEDI3

    def out(self):
        aaed = self.eedi3(self.aa_clip, field=1, dh=True, **self.eedi3_args)
        aaed = self.resize(aaed, self.dw, self.clip_height, shift=-0.5)
        aaed = self.core.std.Transpose(aaed)
        aaed = self.eedi3(aaed, field=1, dh=True, **self.eedi3_args)
        aaed = self.resize(aaed, self.clip_height, self.clip_width, shift=-0.5)
        aaed = self.core.std.Transpose(aaed)
        return self.output(aaed)


class AANnedi3(AAParent):
    def __init__(self, clip, strength=0, down8=False, **args):
        super(AANnedi3, self).__init__(clip, strength, down8)
        # Keep the defaults used by vsTAAmbk's original AANnedi3 rather than
        # vszip.NNEDI3's own defaults (nsize=6, qual=1). Parameter meanings and
        # value ranges match classic nnedi3/znedi3: nsize 0-6, nns 0-4,
        # qual 1-2, etype 0-1, pscrn 0-4.
        self.nnedi3_args = {
            'nsize': args.get('nsize', 3),
            'nns': args.get('nns', 1),
            'qual': args.get('qual', 2),
        }
        for key in ('etype', 'pscrn', 'int16_predictor'):
            if key in args:
                self.nnedi3_args[key] = args[key]

        if not (hasattr(self.core, 'vszip') and hasattr(self.core.vszip, 'NNEDI3')):
            raise RuntimeError(MODULE_NAME + ': vszip plugin (vszip.NNEDI3) is required.')
        self.nnedi3 = self.core.vszip.NNEDI3

    def out(self):
        aaed = self.nnedi3(self.aa_clip, field=1, dh=True, **self.nnedi3_args)
        aaed = self.resize(aaed, self.clip_width, self.clip_height, shift=-0.5)
        aaed = self.core.std.Transpose(aaed)
        aaed = self.nnedi3(aaed, field=1, dh=True, **self.nnedi3_args)
        aaed = self.resize(aaed, self.clip_height, self.clip_width, shift=-0.5)
        aaed = self.core.std.Transpose(aaed)
        return self.output(aaed)


def mask_sobel(mthr, **kwargs):
    core = vs.core
    canny = core.tcanny.TCanny
    mask_kwargs = {
        'sigma': kwargs.get('sigma', 1.0),
        't_h': kwargs.get('t_h', 8.0),
        't_l': kwargs.get('t_l', 1.0),
    }

    if canny.signature.find('gmmax') >= 0:
        mask_kwargs['gmmax'] = kwargs.get('gmmax', max(1, min(255, mthr)))
    else:
        mask_kwargs['scale'] = kwargs.get('scale', 255 / max(1, min(255, mthr)))

    return lambda clip: canny(clip, mode=1, op=2, **mask_kwargs)


def mask_prewitt(mthr, **kwargs):
    core = vs.core

    def wrapper(clip):
        eemask_1 = core.std.Convolution(clip, [1, 1, 0, 1, 0, -1, 0, -1, -1], divisor=1, saturate=False)
        eemask_2 = core.std.Convolution(clip, [1, 1, 1, 0, 0, 0, -1, -1, -1], divisor=1, saturate=False)
        eemask_3 = core.std.Convolution(clip, [1, 0, -1, 1, 0, -1, 1, 0, -1], divisor=1, saturate=False)
        eemask_4 = core.std.Convolution(clip, [0, -1, -1, 1, 0, -1, 1, 1, 0], divisor=1, saturate=False)
        eemask = core.std.Expr([eemask_1, eemask_2, eemask_3, eemask_4], 'x y max z max a max')
        eemask = core.std.Expr(eemask, 'x %d <= x 2 / x 1.4 pow ?' % mthr).zsmooth.RemoveGrain(4).std.Inflate()
        return eemask

    return wrapper


def mask_canny_continuous(mthr, **kwargs):
    core = vs.core
    canny = core.tcanny.TCanny
    mask_kwargs = {
        'sigma': kwargs.get('sigma', 1.0),
        't_h': kwargs.get('t_h', 8.0),
        't_l': kwargs.get('t_l', 1.0),
    }
    return lambda clip: (canny(clip, mode=1, **mask_kwargs)
                         .std.Expr('x %d <= x 2 / x 2 * ?' % mthr)
                         .zsmooth.RemoveGrain(20 if clip.width > 1100 else 11))


def mask_canny_binarized(mthr, **kwargs):
    core = vs.core
    canny = core.tcanny.TCanny
    mask_kwargs = {
        'sigma': kwargs.get('sigma', max(min(0.01772 * mthr + 0.4823, 5.0), 0.5)),
        't_h': kwargs.get('t_h', 8.0),
        't_l': kwargs.get('t_l', 1.0),
    }
    return lambda clip: canny(clip, mode=0, **mask_kwargs).std.Maximum()


def mask_tedge(mthr, **kwargs):
    """
    Mainly based on Avisynth's plugin TEMmod(type=2) (https://github.com/chikuzen/TEMmod)
    """
    core = vs.core
    mthr /= 5

    def wrapper(clip):
        fake16 = core.std.Expr(clip, 'x', eval('vs.' + clip.format.name.upper()[:-1] + '16'))
        ix = core.std.Convolution(fake16, [12, -74, 0, 74, -12], saturate=False, mode='h')
        iy = core.std.Convolution(fake16, [-12, 74, 0, -74, 12], saturate=False, mode='v')
        mask = core.std.Expr([ix, iy], 'x x * y y * + 0.0001 * sqrt 255.0 158.1 / * 0.5 +',
                             eval('vs.' + fake16.format.name.upper()[:-2] + '8'))
        mask = core.std.Expr(mask, 'x %f <= x 2 / x 16 * ?' % mthr)
        mask = core.std.Deflate(mask).zsmooth.RemoveGrain(20 if clip.width > 1100 else 11)
        return mask

    return wrapper


def mask_robert(mthr, **kwargs):
    core = vs.core

    def wrapper(clip):
        m1 = core.std.Convolution(clip, [0, 0, 0, 0, -1, 0, 0, 0, 1], saturate=False)
        m2 = core.std.Convolution(clip, [0, 0, 0, 0, 0, -1, 0, 1, 0], saturate=False)
        mask = core.std.Expr([m1, m2], 'x y max').std.Expr('x %d < x 255 ?' % mthr).std.Inflate()
        return mask

    return wrapper


def mask_lthresh(clip, mthrs, lthreshes, mask_kernel, inexpand, **kwargs):
    core = vs.core
    gray8 = _depth(clip, 8) if clip.format.bits_per_sample != 8 else clip
    gray8 = core.std.ShufflePlanes(gray8, 0, vs.GRAY) if clip.format.color_family != vs.GRAY else gray8
    mthrs = mthrs if isinstance(mthrs, (list, tuple)) else [mthrs]
    lthreshes = lthreshes if isinstance(lthreshes, (list, tuple)) else [lthreshes]
    inexpand = inexpand if isinstance(inexpand, (list, tuple)) and len(inexpand) >= 2 else [inexpand, 0]

    mask_kernels = [mask_kernel(mthr, **kwargs) for mthr in mthrs]
    masks = [kernel(gray8) for kernel in mask_kernels]
    mask = ((len(mthrs) - len(lthreshes) == 1) and functools.reduce(
        lambda x, y: core.std.Expr([x, y, gray8], 'z %d < x y ?' % lthreshes[masks.index(y) - 1]), masks)) or masks[0]
    mask = [mask] + [core.std.Maximum] * inexpand[0]
    mask = functools.reduce(lambda x, y: y(x), mask)
    mask = [mask] + [core.std.Minimum] * inexpand[1]
    mask = functools.reduce(lambda x, y: y(x), mask)

    bps = clip.format.bits_per_sample
    mask = (bps > 8 and core.std.Expr(mask, 'x %d *' % (((1 << clip.format.bits_per_sample) - 1) // 255),
                                      eval('vs.GRAY' + str(bps)))) or mask
    return lambda clip_a, clip_b, show=False: (show is False and core.std.MaskedMerge(clip_a, clip_b, mask)) or mask


def mask_fadetxt(clip, lthr=225, cthr=(2, 2), expand=2, fade_num=(5, 5), apply_range=None):
    core = vs.core
    if clip.format.color_family != vs.YUV:
        raise TypeError(MODULE_NAME + ': fadetxt mask: only yuv clips are supported.')
    w = clip.width
    h = clip.height
    bps = clip.format.bits_per_sample
    ceil = (1 << bps) - 1
    neutral = 1 << (bps - 1)
    frame_count = clip.num_frames

    yuv = [core.std.ShufflePlanes(clip, i, vs.GRAY) for i in range(clip.format.num_planes)]
    try:
        yuv444 = [core.resize.Bicubic(plane, w, h, src_left=0.25) if yuv.index(plane) > 0 else plane for plane in yuv]
    except vs.Error:
        yuv444 = [_depth(core.fmtc.resample(plane, w, h, sx=0.25), bps)
                  if yuv.index(plane) > 0 else plane for plane in yuv]
    cthr_u = cthr if not isinstance(cthr, (list, tuple)) else cthr[0]
    cthr_v = cthr if not isinstance(cthr, (list, tuple)) else cthr[1]
    expr = 'x %d > y %d - abs %d < and z %d - abs %d < and %d 0 ?' % (lthr, neutral, cthr_u, neutral, cthr_v, ceil)
    mask = core.std.Expr(yuv444, expr)
    mask = [mask] + [core.std.Maximum] * expand
    mask = functools.reduce(lambda x, y: y(x), mask)

    if fade_num != 0:
        def shift_backward(n, mask_clip, num):
            return mask_clip[frame_count - 1] if n + num > frame_count - 1 else mask_clip[n + num]

        def shift_forward(n, mask_clip, num):
            return mask_clip[0] if n - num < 0 else mask_clip[n - num]

        fade_in_num = fade_num if not isinstance(fade_num, (list, tuple)) else fade_num[0]
        fade_out_num = fade_num if not isinstance(fade_num, (list, tuple)) else fade_num[1]
        fade_in = core.std.FrameEval(mask, functools.partial(shift_backward, mask_clip=mask, num=fade_in_num))
        fade_out = core.std.FrameEval(mask, functools.partial(shift_forward, mask_clip=mask, num=fade_out_num))
        mask = core.std.Expr([mask, fade_in, fade_out], 'x y max z max')
        if apply_range is not None and isinstance(apply_range, (list, tuple)):
            try:
                blank = core.std.BlankClip(mask)
                if 0 in apply_range:
                    mask = mask[apply_range[0]:apply_range[1]] + blank[apply_range[1]:]
                elif frame_count in apply_range:
                    mask = blank[0:apply_range[0]] + mask[apply_range[0]:apply_range[1]]
                else:
                    mask = blank[0:apply_range[0]] + mask[apply_range[0]:apply_range[1]] + blank[apply_range[1]:]
            except vs.Error:
                raise ValueError(MODULE_NAME + ': incorrect apply range setting. Possibly end less than start')
            except IndexError:
                raise ValueError(MODULE_NAME + ': incorrect apply range setting. '
                                               'Apply range must be a tuple/list with 2 elements')
    return mask


def temporal_stabilize(clip, src, delta=3, pel=1, retain=0.6):
    core = vs.core
    clip_bits = clip.format.bits_per_sample
    src_bits = src.format.bits_per_sample
    if clip_bits != src_bits:
        raise ValueError(MODULE_NAME + ': temporal_stabilize: bits depth of clip and src mismatch.')
    if delta not in [1, 2, 3]:
        raise ValueError(MODULE_NAME + ': temporal_stabilize: delta (1~3) invalid.')

    diff = core.std.MakeDiff(src, clip)
    clip_super = core.mvu.Super(clip, blksize=16, overlap=8, pel=pel)
    diff_super = core.mvu.Super(diff, blksize=16, overlap=8, pel=pel, onelevel=True)

    vectors = core.mvu.AnalyseMany(clip_super, radius=delta)
    diff_stabilized = core.mvu.Degrain(diff, diff_super, vectors)

    neutral = 1 << (clip_bits - 1)
    expr = 'x {neutral} - abs y {neutral} - abs < x y ?'.format(neutral=neutral)
    diff_stabilized_limited = core.std.Expr([diff, diff_stabilized], expr)
    diff_stabilized = core.std.Merge(diff_stabilized_limited, diff_stabilized, retain)
    clip_stabilized = core.std.MakeDiff(src, diff_stabilized)
    return clip_stabilized


def soothe(clip, src, keep=24):
    core = vs.core
    clip_bits = clip.format.bits_per_sample
    src_bits = src.format.bits_per_sample
    if clip_bits != src_bits:
        raise ValueError(MODULE_NAME + ': soothe: bits depth of clip and src mismatch.')

    neutral = 1 << (clip_bits - 1)
    ceil = (1 << clip_bits) - 1
    multiple = ceil // 255
    const = 100 * multiple
    kp = keep * multiple

    diff = core.std.MakeDiff(src, clip)
    diff_soften = core.std.AverageFrames(diff, weights=[1, 1, 1], scenechange=32)
    diff_soothed_expr = (
        'x {neutral} - y {neutral} - * 0 < x {neutral} - {const} / {kp} * {neutral} + '
        'x {neutral} - abs y {neutral} - abs > '
        'x {kp} * y {const} {kp} - * + {const} / x ? ?'
    ).format(neutral=neutral, const=const, kp=kp)
    diff_soothed = core.std.Expr([diff, diff_soften], diff_soothed_expr)
    clip_soothed = core.std.MakeDiff(src, diff_soothed)

    return clip_soothed


def aa_cycle(clip, aa_class, cycle, *args, **kwargs):
    aaed = aa_class(clip, *args, **kwargs).out()
    return aaed if cycle <= 0 else aa_cycle(aaed, aa_class, cycle - 1, *args, **kwargs)


def TAAmbk(clip, aatype=3, aatypeu=None, aatypev=None, strength=0.0, cycle=0, mtype=None, mclip=None,
           mthr=None, mlthresh=None, mpand=(0, 0), txtmask=0, txtfade=0, thin=0, sharp=0,
           aarepair=0, postaa=None, src=None, stabilize=0, down8=True, showmask=0, **kwargs):
    core = vs.core

    aatypeu = aatype if aatypeu is None else aatypeu
    aatypev = aatype if aatypev is None else aatypev
    if mtype is None:
        mtype = 0 if not any((aatype, aatypeu, aatypev)) else 1
    if postaa is None:
        postaa = True if 0.4 < abs(sharp) < 1 else False
    if src is None:
        src = clip
    else:
        if clip.format.id != src.format.id:
            raise ValueError(MODULE_NAME + ': clip format and src format mismatch.')
        elif clip.width != src.width or clip.height != src.height:
            raise ValueError(MODULE_NAME + ': clip resolution and src resolution mismatch.')

    edge_enhanced_clip = (thin != 0 and _awarp_thin(clip, thin, thresh=kwargs.get('awarp_thresh', 128)) or clip)

    aa_kernel = {
        0: lambda c, *args, **kw: type('', (), {'out': lambda: c}),
        2: AAEedi3,
        3: AANnedi3,
        'Eedi3': AAEedi3,
        'Nnedi3': AANnedi3,
    }

    def _resolve_aa_class(aa_val):
        if aa_val not in aa_kernel:
            raise ValueError(
                MODULE_NAME + ': only Eedi3 (2 / "Eedi3"), Nnedi3 (3 / "Nnedi3") or disabled (0) is supported.')
        return aa_kernel[aa_val]

    if clip.format.color_family is vs.YUV:
        yuv = [core.std.ShufflePlanes(edge_enhanced_clip, i, vs.GRAY) for i in range(clip.format.num_planes)]
        aatypes = [aatype, aatypeu, aatypev]
        aa_classes = [_resolve_aa_class(t) for t in aatypes]
        aa_clips = [
            aa_cycle(
                plane, aa_class, cycle, strength if i == 0 else 0, down8, **kwargs
            )
            for i, (plane, aa_class) in enumerate(zip(yuv, aa_classes))
        ]
        aaed_clip = core.std.ShufflePlanes(aa_clips, [0, 0, 0], vs.YUV)
    elif clip.format.color_family is vs.GRAY:
        aa_class = _resolve_aa_class(aatype)
        aaed_clip = aa_cycle(
            edge_enhanced_clip, aa_class, cycle, strength, down8, **kwargs
        )
    else:
        raise ValueError(MODULE_NAME + ': Unsupported color family.')

    abs_sharp = abs(sharp)
    if sharp >= 1 or (-1 < sharp < 0):
        raise ValueError(MODULE_NAME + ': LSFmod (havsfunc) has been removed. Use 0 <= sharp < 1 or sharp == -1.')
    elif sharp > 0:
        per = int(40 * abs_sharp)
        matrix = [-1, -2, -1, -2, 52 - per, -2, -1, -2, -1]
        sharped_clip = core.std.Convolution(aaed_clip, matrix)
    elif sharp == 0:
        sharped_clip = aaed_clip
    elif sharp == -1:
        blured = core.zsmooth.RemoveGrain(aaed_clip, mode=20 if aaed_clip.width > 1100 else 11)
        diff = core.std.MakeDiff(aaed_clip, blured)
        diff = core.zsmooth.Repair(diff, core.std.MakeDiff(src, aaed_clip), mode=13)
        sharped_clip = core.std.MergeDiff(aaed_clip, diff)
    else:
        sharped_clip = aaed_clip

    postaa_clip = sharped_clip if postaa is False else soothe(sharped_clip, src, 24)
    repaired_clip = ((aarepair > 0 and core.zsmooth.Repair(src, postaa_clip, aarepair)) or
                     (aarepair < 0 and core.zsmooth.Repair(postaa_clip, src, -aarepair)) or postaa_clip)
    stabilized_clip = repaired_clip if stabilize == 0 else temporal_stabilize(repaired_clip, src, stabilize)

    if mclip is not None:
        try:
            masked_clip = core.std.MaskedMerge(src, stabilized_clip, mclip, first_plane=True)
            masker = type('', (), {'__call__': lambda *args, **kwargs: mclip})()
        except vs.Error:
            raise RuntimeError(
                MODULE_NAME + ': Something wrong with your mclip. Maybe format, resolution or bit_depth mismatch.')
    else:
        mask_kernel = {
            0: lambda: lambda a, b, *args, **kwargs: b,
            1: lambda: mask_lthresh(clip, mthr, mlthresh, mask_sobel, mpand, **kwargs),
            2: lambda: mask_lthresh(clip, mthr, mlthresh, mask_robert, mpand, **kwargs),
            3: lambda: mask_lthresh(clip, mthr, mlthresh, mask_prewitt, mpand, **kwargs),
            4: lambda: mask_lthresh(clip, mthr, mlthresh, mask_tedge, mpand, **kwargs),
            5: lambda: mask_lthresh(clip, mthr, mlthresh, mask_canny_continuous, mpand, **kwargs),
            6: lambda: mask_lthresh(clip, mthr, mlthresh, mask_canny_continuous, mpand, **kwargs),
            'Sobel': lambda: mask_lthresh(clip, mthr, mlthresh, mask_sobel, mpand, **kwargs),
            'Canny': lambda: mask_lthresh(clip, mthr, mlthresh, mask_canny_binarized, mpand, **kwargs),
            'Prewitt': lambda: mask_lthresh(clip, mthr, mlthresh, mask_prewitt, mpand, **kwargs),
            'Robert': lambda: mask_lthresh(clip, mthr, mlthresh, mask_robert, mpand, **kwargs),
            'TEdge': lambda: mask_lthresh(clip, mthr, mlthresh, mask_tedge, mpand, **kwargs),
            'Canny_Old': lambda: mask_lthresh(clip, mthr, mlthresh, mask_canny_continuous, mpand, **kwargs),
            'Unknown': lambda: exec('raise ValueError(MODULE_NAME + ": unknown mtype")')
        }
        mtype = 5 if mtype is None else mtype
        mthr = (24,) if mthr is None else mthr
        masker = mask_kernel.get(mtype, mask_kernel['Unknown'])()
        masked_clip = masker(src, stabilized_clip)

    if txtmask > 0 and clip.format.color_family is not vs.GRAY:
        text_mask = mask_fadetxt(clip, lthr=txtmask, fade_num=txtfade)
        txt_protected_clip = core.std.MaskedMerge(masked_clip, src, text_mask, first_plane=True)
    else:
        text_mask = src
        txt_protected_clip = masked_clip

    final_output = ((showmask == -1 and text_mask) or
                    (showmask == 1 and masker(None, src, show=True)) or
                    (showmask == 2 and core.std.StackVertical([core.std.ShufflePlanes([masker(None, src, show=True),
                                                               core.std.BlankClip(src)], [0, 1, 2], vs.YUV), src])) or
                    (showmask == 3 and core.std.Interleave([core.std.ShufflePlanes([masker(None, src, show=True),
                                                           core.std.BlankClip(src)], [0, 1, 2], vs.YUV), src])) or
                    txt_protected_clip)
    return final_output