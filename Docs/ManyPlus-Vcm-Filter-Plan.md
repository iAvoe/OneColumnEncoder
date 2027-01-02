# manyPlus.dll / vcm.dll — FilterScribe introduction plan

Audit only. No filter code has been added yet. Sources: `Parameters_avisynth_manyPlus.md`
(legacy manyPlus doc) & `Parameters_vapoursynth_vcm.md` (vcm).

## Verified starting points

- Free Rotate already ships: AviSynth `Turn()` from `manyPlus.dll`, VapourSynth
  `core.vcm.Rotate()` from `vcm.dll` (`FilterScribeVM.AvsFreeRotateFilter` /
  `VpyFreeRotateFilter`, `ManyPlusPluginPath` / `VcmPluginPath`). `Turn` / `Rotate`
  are therefore **done**, not new work. Their interpolation quality is already
  fixed at the best value (`q=4` AVS / `intq=3` VCM) with no control — the
  precedent for every other `q`/`intq` filter below.
- **Interpolation quality is always the best value, never a control**: `q=4`
  (Lanczos, the last value) for `Fisheye`, `DeBarrel`/`Barrel` and `IFishI`
  (both backends where present); `intq=3` (Lanczos) for VCM `Reform`; and
  `resize="lanczos"` for AVS `Reform`. Emit the constant in the generated
  string; no slider, `ValueText`, or translation entry for these parameters.
- Duplicate `LoadPlugin` prevention already exists: `AppendScriptFilter` →
  `DropExistingPluginLoads` drops whole-line loads already present in the script,
  and `BuildPluginLoadDisplay` summarises loads as one `$ LoadPlugin: …` row.
  Every new plugin filter reuses this — prefix each generated string with its
  `LoadPlugin(...)` / `core.std.LoadPlugin(...)` line exactly as Free Rotate does.
- Existing conventions to reuse: per-backend state (`Avs*` / `Vpy*` properties,
  hqdn3d precedent), `Selected*` tab dispatch, per-tab `StackPanel`s inside one
  `Expander` (`FilterGroupExpander` + `FilterGroupTitle`), `InsertSelectedFilterCommand`,
  `Notify*` on every setter, `LangProviderBase.NAText` for the unsupported tab,
  `HintPanel` for constraints, and `FilterScribeModalLangProvider` keys
  (`en` / `zh-cn` / `zh-tw`, copy to other languages).
- `libfftw3f-3.dll` is present in both
  `cicd/1cenc/x64-AVS-VS-plugins` and `cicd/1cenc/x86-AVS-VS-plugins`.
  AviSynth frequency-domain filters are no longer dependency-blocked (still
  `MT_SERIALIZED`); array/file/second-clip issues below remain. VCM's
  frequency filters need no external DLL — verify at runtime.
- `vcm.dll` is bundled only in the **x64** folder (`manyPlus.dll` is in both).
  The existing `VcmPluginPath` falls back to the x86 folder on 32-bit processes,
  where the file is missing. Fix/verify before adding more VCM rows.
- No FFmpeg equivalent exists for any of these plugins: every group is
  script-only (`IsScriptTabSelected`, `N/A` on the FFmpeg tab).

## Control mapping (Ready filters use only existing controls)

| Parameter kind            | Control                                                                                                                                                                                                         |
|---------------------------|-----------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| Integer                   | `IntegerSlider`; `Step="2"` with an odd `Minimum` gives odd-only values (`RatioToValue` snaps from `Minimum`)                                                                                                   |
| Float                     | `IntegerSlider` in tenths (hundredths only where ≤ 99 points fit), formatted with `FormatHundredths` / `FormatTrimmedDecimal` — the Free Rotate / hqdn3d precedent. No float slider is needed for Ready filters |
| Boolean                   | `CheckBox` (`FilterCheckBox` / `FilterOptionCheckBox`); conditional parameter → `FilterOptionalSlider` (checkbox reveals the slider)                                                                            |
| Enum, ≤ 4 values          | Single-select `CheckBox` row (the `IsRotate90/180/270` precedent)                                                                                                                                               |
| Enum (DeBarrel / IFishI)  | `ComboBox` — first use in the modal: DeBarrel `method` (2 values) and `pin` (2 values); IFishI `method` (10 values)                                                                                             |
| Plane mask                | 3 `CheckBox`es (Y/U/V or R/G/B) generating the `int[]`                                                                                                                                                          |
| Rectangle / range         | `IntegerMinMaxSlider` (`MinimumGap` enforces `lx < lx+wd`, Crop precedent)                                                                                                                                      |
| Dimension-dependent bound | `HasSource` / `SourceWidth` / `SourceHeight` (and `_getTotalFrames` for frame numbers); fall back to the documented fixed default when no source is loaded                                                      |

**Second-clip rule**: no UI control ever provides a second clip. A filter
is included only when the second clip may be the input clip itself
(`Reform` `bkg` — the original clip is a valid background, e.g.
`Reform(last, last, …)`): generate VCM `bkg = src` / AVS second
positional `last`. If the second clip **must** be a different clip
(`Bokeh`/`F2QBokeh` `clipb` must be a blurred version — the input clip
as `clipb` is a no-op; `Neural` training clip, `Hist` type 2 matching
clip, `F2QCorr` `bclip`), the filter goes to **Excluded**.

Multi-context filters (cascaded filter specs — `F1Quiver`, `F2Quiver`,
and `F1QClean` option 1) are **Excluded**: no variable-length `int[]`
list UI is built for them. `F1QLimit`/`F2QLimit` ship with a **single**
frequency / fspec group only (multi-group use is excluded).
`IntegerMinMaxSlider` is used only for true intervals (start/end,
`from`/`upto`). The only new control needed for a Ready filter is the
`ComboBox` (DeBarrel `method`/`pin`, IFishI `method`). New controls are still needed only
for Unsure filters below: an enum picker for > 4 values, a file-path row,
and a second-clip selector.
A float slider is deferred — `IsLogarithmic` on `IntegerSlider` covers
the only extreme range (`F2QSharp` `scale`).

### IntegerSlider density convention: try to achieve less than 100 value points

Control density harms usability.

- **Coarsen first.** Use the coarsest step that still feels useful: tenths
  instead of hundredths (`sd` 0.1–3.0, `boost` 0.5–5.0, `th`/`thresh` in
  0.05 steps), `Step="5"` for `limit` (1–100 → 20 points), `Step="2"` for
  odd-only ranges. Hundredths are allowed only when the range is ≤ 99 points
  (`wn` 0.01–0.99 → 99 points).
- **Negative values go to a checkbox toggle.** The slider holds the magnitude
  only and a `Negative` CheckBox (Free Rotate precedent) flips the sign:
  `F2QBlur`/`F2QSharp` `y` (magnitude 0–`H/8`).
- **Extreme values go to a checkbox toggle.** `F2QSharp` `scale` (0.01–
  1,000,000) becomes an integer slider 1–100 plus a `Scale ×1000` CheckBox
  (→ 1,000–100,000); values below 1 and above 100,000 are not offered.
- **Unavoidable dense sliders stay dense.** Dimension-bound extents
  (`x` ≤ `W/8`, `y` ≤ `H/8` at HD) and `IntegerMinMaxSlider` ranges
  (`F1QClean` `fromf`/`upto` 0–512) cannot be coarsened without losing
  precision — keep them, as with the Resize sliders.

### Slider tick and margin rules

**Ticks** — every `IntegerSlider` and `FilterOptionalSlider` binds
`TickLabels`; a slider with no tick binding is a defect. Plain integer
ranges use `GenerateRangeTickLabels(min, max)` (5 ticks, `TickCount="5"`);
small ranges use an explicit list (`0–5` → 6 ticks, `TickCount="6"`).
Scaled or formatted labels (tenths/hundredths, name lists) additionally
bind paired `TickLabelValues` holding the raw tick values — without them
the labels are positioned by parsing their leading number and cluster at
the left end (the `GBlur` `sd` / `F2QSharp` `wn` precedent). Examples:
`Mean` `tol` (`0.02–1.0`, scaled hundredths), `Veed` `rad`/`str`,
`SaltPepper` `feedback`/`tol`.

**Margin** — the first control after a `FilterGroupTitle` gets top `10`
(`Margin="0 10 0 0"` for sliders; when the first control is an option row,
override the `FilterOptionRow` style's `1 5 0 0` with `Margin="1 10 0 0"`,
as in `SaltPepper`). Subsequent controls get top `5` (`Margin="0 5 0 0"`,
or the `FilterCheckBoxBlock` / `FilterOptionRow` style defaults).
`FilterOptionalSlider` takes no outer `Margin` — its internal checkbox and
slider already carry `0 5 0 0`. No explicit `Padding` is written anywhere;
the common style leaves it implicit at `0`.

### Inter-slider interference

Sliders interfere through the VM only: a driver setter recomputes a sibling's
range or value and clamps it; XAML only binds `IsEnabled` / `Visibility` /
`Tag`. Never push in code-behind. Precedents: `CropHorizontalMinValue` /
`CropHorizontalMaxValue` clamp against the opposite boundary plus minimum
width, Resolution aspect-lock pushes the sibling (`SetResolutionHeight` →
`SetResolutionWidthFromHeight`), `FilterOptionalSlider` reveals a slider
behind a checkbox, and `FilterShownWhenTrue`/`FilterShownWhenFalse` show
controls by `Tag`.

Three mechanisms, in order of preference:

1. **Push / clamp** — the driver setter clamps or recomputes the sibling so
   an invalid state can never be emitted. The sibling's setter clamps against
   the driver's current value, and the driver setter notifies the sibling's
   `Minimum`/`Maximum`/`Value` plus the generated string. Use `SetProperty`
   (returns false when unchanged) to avoid push loops.
2. **Enable / disable** — a mode checkbox gates a dependent slider.
   `Visibility` (via `Tag` styles or `BoolToVisibility`) when the value is
   irrelevant in that mode (pool rows, `y` when circular); `IsEnabled` when
   the value is retained but not emitted; `FilterOptionalSlider` for the
   checkbox-reveals-slider case.
3. **Bound derivation** — a sibling's `Maximum`/`Minimum` is a function of
   the driver and/or `HasSource` (`W/8`, `W/4`, `W/2`). Changing the driver
   re-clamps the sibling's current value and notifies its bounds.

Gate instead of push when no sensible pushed value exists (e.g. `x`/`y`
both 0, no plane enabled): `CanInsert` disables the row.

| Filter     | Driver → driven                                                                                                                                   | Mechanism                                                                                                              |
|------------|---------------------------------------------------------------------------------------------------------------------------------------------------|------------------------------------------------------------------------------------------------------------------------|
| Veed       | P/M-limit individual checkbox → U/G, V/B sliders                                                                                                  | Enable: reveal hidden sliders and unbind them; shared mode keeps them bound to Y/R (push on Y/R change)                |
| SaltPepper | `avg` → `feedback`                                                                                                                                | Enable via `FilterOptionalSlider`                                                                                      |
| DeJitter   | `jmax` → `wsyn` maximum (`W - jmax`)                                                                                                              | Bound derivation + clamp                                                                                               |
| F1QClean   | `span` → `fromf`/`upto` bounds; `IntegerMinMaxSlider` `MinimumGap = span`                                                                         | Bound derivation + push                                                                                                |
| F1QLimit   | `span` → single `freqs` slider bounds (`10+span/2 … 502-span/2`)                                                                                  | Bound derivation + clamp                                                                                               |
| F2QLimit   | `grid` → `inner` maximum                                                                                                                          | Bound derivation + clamp                                                                                               |
| Fisheye    | `HasSource` → `xo`/`yo` maximum (`W`/`H`) and defaults (`W/2`, `H/2`)                                                                             | Bound derivation; `CanInsert` requires source                                                                          |
| IFishI     | `HasSource` → `xo`/`yo`/`fdia` percent→pixel conversion and hover values (see IFishI spec below); `method` → `fk` range/step and `rix` visibility | Bound derivation (percent sliders); enable/hide: `rix` hidden for `method` 1–3, `fk` rebinds on `method` change        |
| F2QBlur    | `line` (linear/circular) → `y`                                                                                                                    | Enable: hide `y` when circular; `x`/`y` both 0 → gate                                                                  |
| F2QSharp   | `line` → `y`; `ham` → `frad`                                                                                                                      | Hide `y` when circular; `frad` via `FilterOptionalSlider`                                                              |
| DeBarrel   | `method` → `a`/`b` visibility + binding; each of `a`/`b`/`c` → the other two maxima (`min(0.5, 1 − other − next)`, capped at 0.1)                 | Enable (hide `a`/`b` + bind to `c` in Division); bound derivation + push/clamp in Brown–Conrady (see pseudocode below) |
| Morph      | `opt` → `iter`                                                                                                                                    | Enable via `FilterOptionalSlider` gated by `opt ∈ {dilate, erode}`                                                     |


## Groups

- **Denoise** (existing `Expander`): hqdn3d / NLM / VSZipCL only.
  Spatial manyPlus/VCM denoise is split into two separate `Expander`s,
  each visible only on its own tab: **Denoise (ManyPlus)** (AVS only:
  Fan, Median, Mean, DeJitter, StepFilter, Veed, SaltPepper) and
  **Denoise (VCM)** (VapourSynth only: same seven). GBlur stays in the
  BlurSharpen expander (implemented with the blur batch).
- **Denoise (Frequency Domain)** (own `Expander`, script tabs only —
  AviSynth / VapourSynth): `F1QClean` (both), `F1QLimit` (VCM only,
  single group), `F2QLimit` (VCM only, single group). These are
  frequency-domain *implementations* grouped by effect — removing
  unwanted frequency bands / capping frequency peaks is noise
  suppression, like `Veed`'s P/M-limit — not by implementation domain
  (same rationale as `F2QBlur` / `F2QSharp` in BlurSharpen).
  `F1Quiver` / `F2Quiver` are multi-context — Excluded.
- **ColorTone** (existing, under "Color Grading & Stylization"): `TweakHist`
  type 1 (equalization only, AVS only).
- **BlurSharpen** (existing, under the `PhaseStylizeTitle` H2 "Color Grading &
  Stylization"): `F2QBlur` (both), `F2QSharp` (both), and `Morph`
  (AVS only) as the **last** `FilterGroupTitle` subsection, after Blur /
  ASharp / CAS / Unsharp.
- **Geometry** (new, 几何校正 / 幾何校正): `Reform`, `Fisheye`, `DeBarrel` / `Barrel`,
  `IFishI` (AVS only) — all Ready. Free Rotate stays its own expander.

Frequency-domain implementation notes (applies wherever the filters above are
grouped): ranges/UI follow `FrequencyDomain.md` / `FrequencyDomain_ZH.md`,
which cover **VCM API v4 only** — do not apply them to manyPlus legacy
filters (`F1QTest`, `F2Qlimit` differ). F1 scale is `0–512` (512 = Nyquist);
F2 half-axis limit is `256` (old error text saying `250` is outdated). All
VCM frequency filters require constant, nonzero dimensions in RGB/YUV/Gray.
`test` enters spectrum display mode and `gamma` is read only in test mode;
`morph` enables homomorphic (log-domain) filtering. manyPlus frequency
filters load `libfftw3f-3.dll` from the avs2yuv / avs2pipemod directory
(search range too narrow to reach `1cenc/x64-AVS-VS-plugins`): the
`FilterScribe` checks on **inserting** a frequency filter into the AVS
script (once per session, advisory — declining never blocks the insert)
and offers to copy the bundled DLL next to each known avs2yuv /
avs2pipemod executable. The source folder follows process bitness
(`x64-AVS-VS-plugins` vs `x86-AVS-VS-plugins`) because both ship the
same file name — only the matching build can be copied. VCM frequency
filters need no such check. **Every AviSynth manyPlus frequency-domain
filter (F1/F2 series) must be preceded by
`AssumeFrameBased().SeparateFields()`** (after the `LoadPlugin` line,
before the filter call). Done: `F2QBlur`, `F2QSharp`, `F1QClean`;
`F1Quiver`, `F1QTest`, `F2Quiver`,
`F2QTest`, `F2QBokeh`, `F2QCorrelation` are Excluded — the marker
applies if any is ever revived, but do not implement them without
re-deciding the exclusion. VCM frequency filters need no such line.

## Ready (implementable with existing controls)

Per-backend state is separate wherever the signatures diverge (name pairs:
`DeBarrel`/`Barrel`, `F2QCorr`/`F2QCorrelation`,
`F2QLimit`/`F2Qlimit`). Rows already implemented stay here as the spec
record and are also listed under Finished.

| Filter           | AVS                                  | VCM                                                | Controls / notes                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                 |
|------------------|--------------------------------------|----------------------------------------------------|------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| ~~Fan~~             | ✓                                    | ✓                                                  | `span` Step 2 (VCM 3–51; AVS ≤ `W/4`, dynamic), `edge`/`uv` CheckBoxes, `plus`/`minus` tenths 0–5 (0.0–0.5)                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                      |
| ~~GBlur~~            | ✓ (`rad` 3–32, `sd`, `u`/`v`)        | ✓ (`ksize` Step 2, 3–11, `sd`)                     | `sd` tenths 1–30 (0.1–3.0); hint on ineffective `ksize`/`sd` combos (VCM)                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                        |
| ~~Median~~          | ✓ (`maxgrid` Step 2, `yy`/`uu`/`vv`) | ✓ (`maxgrid` Step 2, `plane[3]` from 3 CheckBoxes) | Require ≥ 1 plane enabled                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                        |
| ~~Mean~~            | ✓ (`grid` Step 2, `tol`, `uv`)       | ✓ (`grid` Step 2, `tol`)                           | `tol` hundredths 2–100 (0.02–1.0; defaults differ: AVS 0.1, VCM 0.05)                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                      |
| ~~Veed~~            | ✓                                    | ✓                                                  | Defaults (override VCM doc defaults of `str`/`rad` 5, `planes`/`limits` 1/3): AVS `rad=4, str=4, ry=false, gu=true, bv=true, pry=2, pgu=2, pbv=2`; VCM `str=4, rad=4, planes=[0,1,1], plimit=[2,2,2], mlimit=[2,2,2]`. `str`/`rad` `IntegerSlider` (AVS `str` 1–10, `rad` 1–8; VCM `str`/`rad` 1–8). Planes `0`/`1`/`2` CheckBoxes (VSZipCL deband layout) toggle `ry`/`gu`/`bv` (AVS) / `planes` (VCM); require ≥ 1 plane enabled. P-limit: 3 `IntegerSlider`s 0–10 (`pry`/`pgu`/`pbv` AVS, `plimit` VCM) — by default only the Y/R slider shows and the U/G and V/B sliders are hidden and bound to it (one value emitted for all three); the "Use individual P-limit" CheckBox reveals the two hidden sliders and unbinds them. VCM `mlimit` is the same 3-slider shared/individual scheme with its own "Use individual M-limit" CheckBox. `fl` ignored (AVS) |
| ~~SaltPepper~~      | ✓                                    | ✓                                                  | AVS: `opt` single-select (salt/pepper/both), `uv`, `avg`, `feedback` 0–10 via `FilterOptionalSlider` (gated by `avg`). VCM: Planes `0`/`1`/`2` CheckBoxes (VSZipCL deband layout) — checked → `3` (both), unchecked → `0` (bypass); `tol` 0–5, `avg`. Salt-only/pepper-only per plane are not offered. Verify the undocumented `tol` in AVS examples against the DLL                                                                                                                                                                                                                                                                                                                                                                                                                                                                                             |
| ~~DeJitter~~        | ✓                                    | ✓                                                  | `jmax` dynamic ≤ `W/4`, `th`/`thresh` in 0.05 steps (1–10), `wsyn` dynamic ≤ `W - jmax`. Requires full-resolution planes: YUV420/YUV422 sources are wrapped in fmtconv `resample` (spline36, `cplace="left"`, `cplace_in`/`cplaces` for 422) up to YUV444, filtered, then converted back to the source subsampling. Gray sources skip the wrapper (single full-resolution plane, accepted directly)                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                          |
| ~~StepFilter~~      | ✓                                    | ✓                                                  | `add`, `boost` tenths 5–50 (0.5–5.0), `segmenthor`/`segmentvert` dynamic ≤ `W/2`/`H/2`, `clip` (AVS) / `limit` (VCM) CheckBoxes. `segment = 0` (full frame) omitted initially
| TweakHist         | ✓ type 1 only                        | —                                                  | `type=1` equalization, `limit` Step 5 (AVS 1–100), `rgb` single-select (AVS). Types 2–4 permanently excluded (see Excluded)                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                    |
| ~~F1QClean~~         | ✓ option 0 only                      | ✓                                                  | AVS: prefix the call with `AssumeFrameBased().SeparateFields()`. `from`/`upto` via `IntegerMinMaxSlider` on the **half scale 0–256** (manyPlus Nyquist is 256, unlike VCM's full 0–512), `span` 5–49, `option=0` fixed, `limit` omitted; `from` in `span/2 … 256-span/2-span`, `upto` in `from+span … 256-span/2` (VM clamps/validates). VCM: `fromf`/`upto` via `IntegerMinMaxSlider` — `fromf` must lie in `10+span/2 … 245-span/2`, `upto` in `fromf+span … 502-span` (track 0–512, VM clamps/validates); `span` Step 2 (odd), 3–63                                                                                                                                                                                                                                                                                                                                                                                                                                                                               |
| ~~F1QLimit~~         | —                                    | ✓                                                  | Single frequency group only (multi-group excluded). `span` `IntegerSlider` 3–63 Step 2 (odd), default 15; `limit` `IntegerSlider` 0–99 Step 1, default 50; single `freqs` `IntegerSlider` `10+span/2 … 502-span/2` Step 2, default 256 (center frequency) — bounds re-clamped when `span` changes. No AviSynth counterpart                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                       |
| ~~F2QLimit~~         | —                                    | ✓                                                  | Single fspec group only (multi-group excluded). `grid` `IntegerSlider` 1–50 Step 1, default 10; `inner` `IntegerSlider` 0–`grid` Step 1, default `grid/10` (integer division, initially 1); `warn` dropdown (default 1: 0 Accept all / 1 Reject frequency origin point / 2 Also reject frequency axes); fspec as 3 `IntegerSlider`s — `horizontal` 0–255 Step 1 default 64, `vertical` −256–255 Step 1 default 64, `limit` 0–99 Step 1 default 50. No AviSynth counterpart                                                                                                                                                                                                                                                                                                                                                                                       |
| ~~F2QBlur~~          | ✓ line/focus only                    | ✓                                                  | AVS call preceded by `AssumeFrameBased().SeparateFields()`. `psf`/`line` single-select (line/focus), `x` dynamic ≤ `W/8` (≥ 1 when focus), `y` magnitude 0–`H/8` + `Negative` CheckBox (hidden when focus), `x`/`y` not both 0. `psf="file"` / `txt` ignored; `spike` (not implemented) omitted                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                  |
| ~~F2QSharp~~         | ✓ line/focus only                    | ✓                                                  | AVS: call preceded by `AssumeFrameBased().SeparateFields()`; `psf` single-select (line/focus), `wn` hundredths 1–99 (0.01–0.99), `x` dynamic ≤ `W/8`, `y` magnitude + `Negative` CheckBox, `scale` integer 1–100 + `Scale ×1000` CheckBox, `frad` 10–50, `ham`/`uv` CheckBoxes. `psf="file"` / `txt` ignored. VCM: `line` CheckBox (1 linear / 0 circular), same `wn`/`x`/`y`/`scale`/`frad` scheme, `frad` gated by `ham` via `FilterOptionalSlider`, and one merged Planes `0`/`1`/`2` control (default `[1,1,1]`) emitted as both `rgb` and `yuv` (input format decides which is read); ≥ 1 enabled                                                                                                                                                                                                                                                           |
| ~~Morph~~            | ✓                                    | —                                                  | Last subsection of BlurSharpen, AVS only. `opt` IntegerSlider 0–4 (`dilate`/`erode`/`open`/`close`/`median`), `str` IntegerSlider 0–9 (`square`/`plus`/`x`/`y`/`z`/`H`/`-`/`l`/`l45`/`l135`) with `ValueText` = name, `iter` 1–6 via `FilterOptionalSlider` gated by `opt ∈ {dilate, erode}`. `str="file"` / `file` ignored. Luma-only (YUV formats; RGB rejected) — hint                                                                                                                                                                                                                                                                                                                                                                                                                                                                                        |
| Reform           | ✓                                    | ✓                                                  | Background = input clip itself (VCM `bkg = src`, AVS second positional `last`). `norm` on (normalized hundredths) on both backends: `quad` 8 `IntegerSlider`s 0–100 (hundredths, clockwise TL/TR/BR/BL), `rect` via two `IntegerMinMaxSlider`s 0–100 (X and Y ranges, default full frame 0–100). VCM: `intq=3` fixed (Lanczos, no control), `q2r` CheckBox. AVS: `resize="lanczos"` fixed (no control), `qr` CheckBox. `CanInsert` gates on distinct quad corners, nonzero rect, convexity/nondegeneracy. Hint: use `Grid` to calibrate coordinates
| Fisheye         | ✓                                    | ✓                                                  | `method` `IntegerSlider` 1–5 Step 1, default 3, `ValueText` = translated name (正射 / 线性 / 等立体角 / 全景 / 径向); `xo` `IntegerSlider` 0–`W` Step 10, default `W/2`; `yo` `IntegerSlider` 0–`H` Step 10, default `H/2` (both require `HasSource`); `rix` `IntegerSlider` ticks 20–30 (×0.05, 1.0–1.5), default 23 (1.15); `fov` `IntegerSlider` 40–170 Step 5, default 120; `q=4` fixed (Lanczos, no control). `frad`, `sqr`, `test`, `dim`, `dots` ignored (defaults used) |                                                                                                                                                                                                                                                                             |
| IFishI         | ✓                                    | —                                                  | AVS only. `method` `ComboBox` 1–10, default 5; `xo`/`yo` percent `IntegerSlider`s 0–100, default 50; `fdia` percent `IntegerSlider` 0–100, default auto (omitted until dragged); `fk` rebinding by `method` (see IFishI spec below); `rix` hidden for `method` 1–3; `q=4` fixed (Lanczos, no control). `test`/`dots`/`dim` ignored. Input limited to RGB, Y or YUV444 |
| DeBarrel / Barrel | ✓ | ✓ | Shared UI (VCM `abc=[a,b,c]`, AVS `a`/`b`/`c`; AVS `pin` bool). `method` `ComboBox` (1 Brown–Conrady / 2 Division), default Division (overrides AVS doc default 1); `pin` `ComboBox` (0 Barrel Correction / 1 Pincushion Correction), default 0. `q=4` fixed (Lanczos, no control). `test`/`dots`/`dim` ignored. `abc` binding and dynamic maxima: see pseudocode below |

### DeBarrel / Barrel — `abc` binding pseudocode (VM only, no code-behind)

All three coefficients are `IntegerSlider` ticks × 0.005. Initial values:
`a = b = c = tick 1` (0.005). XAML binds only `IsEnabled` / `Visibility`
(`Tag`); every push/clamp below runs in `FilterScribeVM` setters.

```text
// Brown-Conrady (method = 1): a, b, c visible, independent
//   nominal range 0–0.1 → ticks 0–20
// Division (method = 2): a, b hidden and bound to c; only c visible
//   range 0–0.495 → ticks 0–99 (100 points; spec-mandated step 0.005)

// Dynamic maximum for one slider, in value units:
//   Max(x) = min(0.1, min(0.5, 1 − other − nextOther))
// The 0.1 cap dominates in practice (others ≤ 0.1 ⇒ 1 − others ≥ 0.8);
// the min(0.5, …) form is kept so the a+b+c ≤ 1 invariant is enforced
// even if the nominal cap is ever raised. In ticks:
//   MaxTick(x) = min(20, 200 − otherTick − nextTick)

SetMethod(newMethod):
  if newMethod == Division:
    A = B = C            // snapshot c into the hidden sliders
    hide A, B; C.Maximum = 99
  else:                  // Brown-Conrady
    if C > 20: A = B = C = 20   // clamp the bound triple into 0–0.1
    show A, B; recompute all three maxima

SetA/SetB/SetC(newTick):    // Brown-Conrady only; A/B setters unreachable in Division
  x = clamp(newTick, 0, MaxTick(x))          // clamp against the other two
  for each other slider y:
    y = min(y, MaxTick(y))                  // shrink siblings that now exceed their max
  notify: A/B/C Value, A/B/C Maximum, generated string

SetC(newTick):              // Division only
  C = clamp(newTick, 0, 99)
  A = B = C                                // bound: emitted as [c, c, c]
  notify: A/B/C Value, generated string

Emit: VCM  abc = [A, B, C] (× 0.005), method, pin, q = 4
      AVS  a = A, b = B, c = C (× 0.005), method, pin (bool), q = 4
```

### IFishI — UI spec (AVS only)

`IFishI` ships alone (it is a superset of `Barrel` + `Fisheye`); the
separate `Barrel`/`Fisheye` rows still ship too. `q=4` fixed (Lanczos,
no control); `test`/`dots`/`dim` ignored. Input limited to RGB, Y or
YUV444. `method` numbering differs from the VapourSynth `Fisheye`
mapping — do not share a mapping table; `IFishI` has no radial mode
and no `fov`.

| Parameter | Control / range                   | Default / emission                                                                                                                                                                                                                                                                                                               |
|-----------|-----------------------------------|----------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| `method`  | `ComboBox`, 1–10                  | 5. 1 Barrel correction, 2 Pincushion correction, 3 Fisheye correction (orthographic), 4 Fisheye correction (linear), 5 Fisheye correction (equisolid), 6 Fisheye correction (panoramic), 7 Add fisheye effect (orthographic), 8 Add fisheye effect (linear), 9 Add fisheye effect (equisolid), 10 Add fisheye effect (panoramic) |
| `xo`      | `IntegerSlider`, 0–100 (%) Step 1 | 50. Emit `xo = W * p // 100`; hover shows the actual pixel value. Requires `HasSource`                                                                                                                                                                                                                                           |
| `yo`      | `IntegerSlider`, 0–100 (%) Step 1 | 50. Emit `yo = H * p // 100`; hover shows the actual pixel value. Requires `HasSource`                                                                                                                                                                                                                                           |
| `fdia`    | `IntegerSlider`, 0–100 (%) Step 1 | Auto (not emitted until the user drags it — a touched flag, like `FilterOptionalSlider` gating). Emit `fdia = 128 + (2 * max(W, H) - 128) * p // 100`. Untouched: slider/hover show the value corresponding to the plugin default `W`; `fdia` is omitted from the generated string                                               |
| `fk`      | `IntegerSlider`, ticks × 0.05     | 2.5. `method` 1–2: distortion strength, 1–10 Step 1. `method` 3–10: focal-length coefficient, 1.0–4.0 Step 0.05. Range/step rebind on `method` change; `fk` normally 2.0–3.0 (1.0–4.0 is adjustment headroom)                                                                                                                    |
| `rix`     | `IntegerSlider`, ticks × 0.05     | 1.15, range 1.0–1.5 Step 0.05. Hidden for `method` 1–3 (retained but not emitted)                                                                                                                                                                                                                                                |

`xo`/`yo` are restricted to the frame (0–100 %) for consistency with
`Fisheye`, even though the plugin itself allows centres outside the
frame. `fdia`'s upper bound `2 * max(W, H)` is the UI bound — twice
the former `Fisheye` radius ceiling, and the `128` floor matches the
plugin minimum diameter.

### Fisheye output size → SrcReviser preset (plan only)

`Fisheye` (both backends) can change the output size to a square; the
`SrcReviser` gets a new preset mirroring the existing Free Rotate
preset (`GetFreeRotateResolution()` → `UseFreeRotateResolutionCommand` /
`FreeRotateResolutionText` / `HasFreeRotate`, new
`SrcReviser.FisheyeResolutionLabel` key). `IFishI` gets no preset (no
`fov`/`frad`; it preserves dimensions).

Compute it from the current `Fisheye` state (`method`, `xo`, `yo`,
`fov`, `rix`; `frad` omitted → the default below). Enable the row only
when `HasSource` and the `Fisheye` filter is the active/inserted one
for the current tab (like `HasCropFilter` / `HasUpscaleOutput` gating);
otherwise return `(0, 0)` so the row stays disabled. `side` is
`2 * int(...)`, hence always even — satisfying `SrcReviser`'s
even-dimension requirement. When the circle only partially covers the
frame the output is unchanged, so the preset duplicates Current and
must stay disabled; on `frad < 64`, a disjoint circle, or `s >= 1`
there is no usable preset either (insertion itself would fail).

```python
from math import sin, tan, atan, asin, pi

def fisheye_output_size(W, H, method=3, xo=None, yo=None,
                        frad=None, fov=120.0, rix=1.15):
    xo = W // 2 if xo is None else xo
    yo = H // 2 if yo is None else yo
    if frad is None:
        frad = max(abs(xo), abs(W - xo), abs(yo), abs(H - yo))
    if frad < 64:
        raise ValueError("frad 必须 ≥ 64")

    full = (xo - frad >= 0 and xo + frad < W and
            yo - frad >= 0 and yo + frad < H)
    if not full:
        # 圆与画面完全不相交时报错
        dx = xo - min(max(xo, 0), W - 1)
        dy = yo - min(max(yo, 0), H - 1)
        if dx * dx + dy * dy > frad * frad:
            raise ValueError("鱼眼圆与画面不相交")
        return W, H

    phi = fov * pi / 360
    g = {1: sin(phi), 2: phi, 3: 2 * sin(phi / 2),
         4: 2 * tan(phi / 2), 5: tan(phi)}[method]
    f = frad / g
    s = sin(atan(frad / f)) * rix
    if s >= 1:   # 插件会钳制 asin 参数，算出的尺寸将大到不可用
        raise ValueError("fov / rix 组合过大")
    side = 2 * int(f * tan(asin(s)))
    return side, side
```

Wire-up (future implementation, not done here): new
`fisheyeWidth`/`fisheyeHeight` constructor parameters on
`SrcReviserVM`, `UseFisheyeResolutionCommand` / `HasFisheye` /
`FisheyeResolutionText` / `FisheyeResolutionLabel`, `IsRotated`
notification and `OnLanguageChanged` updates following the
`FreeRotate*` pattern (the square result is unaffected by rotation).

## Unsure (decision or new control required)

None remaining. The `IFishI` decision is resolved: ship `IFishI`
alone, AVS only, with the UI spec above (Ready).

## Excluded

- `F1Quiver` / `F2Quiver` (both): multiple filter contexts — cascaded
  quartet/quintet specs (≤ 16/32 pairs, ≤ 12 quintets). No variable-length
  list UI is built for them.
- `F1QLimit` / `F2QLimit` multi-group use (both): more than one frequency /
  fspec group — multi-context, like the Quivers. Single-group use ships
  (VCM only; see Ready). (`F1QClean` option 1, multiple frequencies, is
  likewise excluded; only option 0 ships.)
- `Amp` / `SegAmp` (both): per-channel `sh`/`sm` plus a second `sclip` —
  unintuitive for a simple sharpen/smooth effect. (AVS `SegAmp` without
  `sclip` was Ready in the previous draft; now excluded on the same grounds.)
- `minvar` / `Variance` (both): required reference rectangle and frame with
  no sensible default.
- `MBlur` (both): test-purpose filter — authored to produce blurred test
  images for plugin testing, not an encode filter.
- `Neural` (both): training-clip / weights-file workflow; not really a
  video filter. Its second clip (training target) must be a different clip.
- `Bokeh` / `F2QBokeh` (both): `clipb` must be a heavily blurred version
  of the input — the input clip itself as `clipb` is a no-op, so a second
  clip is mandatory.
- `Hist` (VCM only, all types): excluded — VapourSynth already ships a
  histogram-equalization filter, so the plugin version is redundant,
  including type 1 (equalization). Types 2–4 are additionally blocked:
  type 2 needs a second matching clip + `mf` frame (no second-clip
  picker); types 3–4 need a table of pairs (2–20 VCM).
- `TweakHist` types 2–4 (AVS only): permanently excluded — equalization
  (type 1) only. Type 2 needs a second matching clip + `mf` frame (no
  second-clip picker); types 3–4 need a table of pairs (≤ 25 AVS).
- `ColorBox` (VCM): test-clip generator, no input clip, fixed 640×480.
- `Grid` (both): overlay only. Keep as a calibration aid mentioned in
  `Reform`/`Fisheye` hints, not a filter row.
- `Pattern` (both): test-pattern overlay only.
- `Jitter` (both): introduces VHS-style jitter — degrades, test only.
- `Circles` (both): dimmed dotted-circle overlay — calibration aid only.
- `F1QTest` (AVS), `F2QTest` (AVS), and the `test` modes of `F1Quiver` /
  `F2Quiver` (VCM): spectrum displays only.
- `F2QCorrelation` / `F2QCorr` (both): diagnostic correlation image and
  `txt` displacement measurements, second clip required — a measurement
  tool, not an encode filter.

## Translation plan

Bare-bone draft: every Ready filter and parameter gets an `en` label plus
`zh-cn` and `zh-tw`; `fr`/`es`/`ja`/`ru`/`de`/`ko`/`pt-br` first drafts are
in the "Other languages" section below (pending native-speaker review).
Keys follow
`SrcScribe.<Filter>Title` / `SrcScribe.<Filter><Param>Label`.
Weird plugin names are translated by meaning, not transliterated
(e.g. `Veed` → "Noise de-sheen" / 去除绿色低电平噪声).
Terminology conventions (zh-cn / zh-tw): Filter 滤波器 / 濾波器,
Filtering 滤波 / 濾波, Noise 噪声 / 雜訊, Distortion 畸变 / 畸變,
Correction 校正 / 校正, Transform 变换 / 轉換, Projection 投影 / 投影,
Kernel 卷积核 / 卷積核 (or 核), Plane 平面 / 平面, Component 分量 / 分量,
Channel 通道 / 通道, Threshold 阈值 / 閾值, Limit 限制 / 限制,
Limiter 限幅器 / 限幅器, Radius 半径 / 半徑, Extent 范围 / 範圍,
Iteration 迭代 / 迭代. Keep same-named parameters distinct by context
(e.g. `str` = Strength 强度 for Veed vs Structure 结构元素 for Morph);
do not force one translation for a shared parameter name.

### Single-word terms → `LangProviderBase` (marked, not yet wired)

Filtered out of the tables below: English labels that are exactly one word,
generic/reusable across the UI, and not already in `LangProviderBase.CommonData`.
They are registered in `LangProviderBase` (`CommonData` for all languages +
accessor properties, marked `TODO(manyPlus-vcm)`) and must not be duplicated
in `FilterScribeModalLangProvider`. Multi-word, slash-combined, and
filter-specific labels stay in the tables below.

| Term          | en            | zh-cn  | zh-tw  |
|---------------|---------------|--------|--------|
| Denoise       | Denoise       | 降噪   | 降噪   |
| Geometry      | Geometry      | 几何   | 幾何   |
| Blur          | Blur          | 模糊   | 模糊   |
| Sharpen       | Sharpen       | 锐化   | 銳化   |
| Range         | Range         | 范围   | 範圍   |
| Radius        | Radius        | 半径   | 半徑   |
| Kernel        | Kernel        | 核     | 核     |
| Tolerance     | Tolerance     | 容差   | 容差   |
| Strength      | Strength      | 强度   | 強度   |
| Planes        | Planes        | 平面   | 平面   |
| Mode          | Mode          | 模式   | 模式   |
| Threshold     | Threshold     | 阈值   | 閾值   |
| Boost         | Boost         | 增益   | 增益   |
| Type          | Type          | 类型   | 類型   |
| Channel       | Channel       | 通道   | 通道   |
| Operation     | Operation     | 操作   | 操作   |
| Interpolation | Interpolation | 插值   | 插值   |
| Scale         | Scale         | 缩放   | 縮放   |
| Limit         | Limit         | 限制   | 限制   |
| Frequency     | Frequency     | 频率   | 頻率   |
| Horizontal    | Horizontal    | 水平   | 水平   |
| Vertical      | Vertical      | 垂直   | 垂直   |
| Center        | Center        | 中心   | 中心   |
| Morphology    | Morphology    | 形态学 | 形態學 |

### Function names

| Filter            | en                           | zh-cn              | zh-tw              |
|-------------------|------------------------------|--------------------|--------------------|
| Fan               | Line-noise filter            | 横向条纹噪声消除   | 橫向條紋雜訊消除   |
| GBlur             | Gaussian blur                | 高斯模糊           | 高斯模糊           |
| Median            | Adaptive median              | 自适应中值滤波     | 自適應中值濾波     |
| Mean              | Neighborhood mean            | 邻域均值滤波       | 鄰域均值濾波       |
| Veed              | Noise de-sheen               | 去除绿色低电平噪声 | 去除綠色低電平雜訊 |
| SaltPepper        | Salt & pepper removal        | 椒盐噪声去除       | 椒鹽雜訊去除       |
| DeJitter          | Jitter correction            | 抖动校正           | 抖動校正           |
| StepFilter        | Step-noise filter            | 阶梯噪声滤波       | 階梯雜訊濾波       |
| Hist / TweakHist  | Histogram equalization       | 直方图均衡化       | 直方圖均衡化       |
| F1QClean          | 1D frequency clean           | 一维频域清理       | 一維頻域清理       |
| F2QBlur           | 2D frequency blur            | 二维频域模糊       | 二維頻域模糊       |
| F2QSharp          | Frequency-domain sharpen     | 频域锐化           | 頻域銳化           |
| F1QLimit          | Row peak limiter             | 行频谱峰值限幅     | 行頻譜峰值限幅     |
| F2QLimit          | 2D peak limiter              | 二维频谱峰值限幅   | 二維頻譜峰值限幅   |
| F2QCorr           | Cross-correlation            | 互相关分析         | 互相關分析         |
| Fisheye           | Fisheye correction           | 鱼眼校正           | 魚眼校正           |
| IFishI            | Lens distortion correction   | 镜头畸变校正       | 鏡頭畸變校正       |
| Reform            | Quadrilateral reform         | 四边形变换         | 四邊形變換         |
| DeBarrel / Barrel | Radial Distortion Correction | 径向畸变校正       | 徑向畸變校正       |
| Morph             | Morphology                   | 形态学处理         | 形態學處理         |

### Parameter names (shared across backends; AVS/VCM variants share the label)

| Param                          | en                              | zh-cn                    | zh-tw                    |
|--------------------------------|---------------------------------|--------------------------|--------------------------|
| `span`                         | Range                           | 范围                     | 範圍                     |
| `rad` / `ksize`                | Radius / kernel                 | 半径 / 核大小            | 半徑 / 核大小            |
| `sd`                           | Standard deviation              | 标准差                   | 標準差                   |
| `maxgrid`                      | Max grid                        | 最大网格尺寸             | 最大網格尺寸             |
| `grid`                         | Grid size                       | 网格尺寸                 | 網格尺寸                 |
| `tol`                          | Tolerance                       | 容差                     | 容差                     |
| `edge`                         | Preserve edges                  | 边缘保留                 | 邊緣保留                 |
| `plus` / `minus`               | Plus / minus tolerance          | 正向 / 负向容差          | 正向 / 負向容差          |
| `u` / `v` / `yy` / `uu` / `vv` | U / V / Y plane                 | U / V / Y 分量           | U / V / Y 分量           |
| `uv`                           | Process UV                      | 处理 UV 分量             | 處理 UV 分量             |
| `str` (Veed)                   | Strength                        | 强度                     | 強度                     |
| `ry` / `gu` / `bv`             | R/Y / G/U / B/V plane           | R/Y / G/U / B/V 分量     | R/Y / G/U / B/V 分量     |
| `pry` / `pgu` / `pbv`          | R/Y / G/U / B/V limit           | R/Y / G/U / B/V 正向限幅 | R/Y / G/U / B/V 正向限幅 |
| `planes`                       | Planes                          | 平面                     | 平面                     |
| `plimit`                       | P-limit (positive)              | 正向限幅                 | 正向限幅                 |
| `mlimit`                       | M-limit (negative)              | 负向限幅                 | 負向限幅                 |
| Use individual P-limit         | Individual P-limits             | 独立正向限幅             | 獨立正向限幅             |
| Use individual M-limit         | Individual M-limits             | 独立负向限幅             | 獨立負向限幅             |
| `opt`                          | Mode                            | 模式                     | 模式                     |
| `avg`                          | Use average                     | 使用平均值               | 使用平均值               |
| `feedback`                     | Feedback loops                  | 反馈迭代次数             | 反饋迭代次數             |
| `jmax`                         | Max jitter                      | 最大抖动量               | 最大抖動量               |
| `th` / `thresh`                | Threshold                       | 阈值                     | 閾值                     |
| `wsyn`                         | Sync width                      | 同步窗口宽度             | 同步視窗寬度             |
| `add`                          | Additive noise                  | 加性噪声                 | 加性噪聲                 |
| `boost`                        | Boost                           | 增益                     | 增益                     |
| `segmenthor` / `segmentvert`   | Horizontal / vertical segment   | 水平 / 垂直分段          | 水平 / 垂直分段          |
| `clip` / `limit`               | Clipped values / limit          | 裁剪值 / 限制            | 裁剪值 / 限制            |
| `type`                         | Type                            | 类型                     | 類型                     |
| `line` / `psf`                 | Linear / point spread function  | 线性 / 点扩散函数        | 線性 / 點擴散函數        |
| `x` / `y`                      | X / Y extent                    | X / Y 范围               | X / Y 範圍               |
| `wn`                           | White noise                     | 白噪声                   | 白雜訊                   |
| `scale`                        | Scale                           | 缩放                     | 縮放                     |
| `frad`                         | Filter radius                   | 滤波半径                 | 濾波半徑                 |
| `ham`                          | Hamming window                  | 汉明窗                   | 漢明窗                   |
| `fromf` / `upto` / `from`      | From / up to frequency          | 起始 / 截止频率          | 起始 / 截止頻率          |
| `window`                       | Local window                    | 局部窗口                 | 局部窗口                 |
| `rgb`                          | Channel                         | 颜色通道                 | 色彩通道                 |
| `opt` (Morph)                  | Operation                       | 操作                     | 操作                     |
| `str` (Morph)                  | Structure                       | 结构元素                 | 結構元素                 |
| `iter`                         | Iterations                      | 迭代次数                 | 迭代次數                 |
| `rgb` / `yuv`                  | RGB / YUV channels              | RGB / YUV 通道           | RGB / YUV 通道           |
| `norm`                         | Normalized coordinates          | 归一化坐标               | 正規化座標               |
| `rect` / `quad`                | Rectangle / quadrilateral       | 矩形 / 四边形            | 矩形 / 四邊形            |
| `q2r` / `qr`                   | Quad to rect                    | 四边形到矩形             | 四邊形至矩形             |
| `freqs`                        | Center frequency                | 中心频率                 | 中心頻率                 |
| `inner`                        | Inner limiting region           | 内部限幅区域             | 內部限幅區域             |
| `warn`                         | Origin/axis handling            | 原点 / 频率轴处理        | 原點 / 頻率軸處理        |
| `fspec` horizontal / vertical  | Horizontal / vertical frequency | 水平 / 垂直频率          | 水平 / 垂直頻率          |
| `method` (Fisheye)             | Projection method               | 投影类型                 | 投影類型                 |
| `xo` / `yo`                    | Center X / Y                    | 中心点 X / Y             | 中心點 X / Y             |
| `rix`                          | Refractive-index coefficient    | 折射率系数               | 折射率係數               |
| `fov`                          | Field of view                   | 视场角                   | 視場角                   |
| `method` (DeBarrel)            | Correction method               | 校正方法                 | 校正方法                 |
| `pin`                          | Distortion type                 | 畸变方向                 | 畸變方向                 |
| `a` / `b` / `c` / `abc`        | Coefficient A / B / C           | 畸变系数 A / B / C       | 畸變係數 A / B / C       |
| `method` (IFishI)              | Correction / effect method      | 校正 / 效果类型          | 校正 / 效果類型          |
| `fk` (IFishI, methods 1–2)     | Distortion strength             | 畸变强度                 | 畸變強度                 |
| `fk` (IFishI, methods 3–10)    | Focal-length coefficient        | 焦距系数                 | 焦距係數                 |
| `fdia` (IFishI)                | Diameter                        | 直径                     | 直徑                     |

### Value display names

| Value               | en                                | zh-cn                  | zh-tw                  |
|---------------------|-----------------------------------|------------------------|------------------------|
| Fisheye `method` 1  | Orthographic                      | 正交投影               | 正交投影               |
| Fisheye `method` 2  | Linear                            | 线性投影               | 線性投影               |
| Fisheye `method` 3  | Equisolid                         | 等立体角投影           | 等立體角投影           |
| Fisheye `method` 4  | Panoramic                         | 全景投影               | 全景投影               |
| Fisheye `method` 5  | Radial                            | 径向投影               | 徑向投影               |
| F2QLimit `warn` 0   | Accept all                        | 全部允许               | 全部允許               |
| F2QLimit `warn` 1   | Reject frequency origin point     | 排除频域原点           | 排除頻域原點           |
| F2QLimit `warn` 2   | Also reject frequency axes        | 同时排除频域坐标轴     | 同時排除頻域座標軸     |
| DeBarrel `method` 1 | Brown-Conrady                     | Brown–Conrady 模型     | Brown–Conrady 模型     |
| DeBarrel `method` 2 | Division                          | 除法模型               | 除法模型               |
| DeBarrel `pin` 0    | Barrel Correction                 | 桶形畸变校正           | 桶狀畸變校正           |
| DeBarrel `pin` 1    | Pincushion Correction             | 枕形畸变校正           | 枕狀畸變校正           |
| IFishI `method` 1   | Barrel correction                 | 桶形畸变校正           | 桶狀畸變校正           |
| IFishI `method` 2   | Pincushion correction             | 枕形畸变校正           | 枕狀畸變校正           |
| IFishI `method` 3   | Fisheye correction (orthographic) | 鱼眼校正（正射）         | 魚眼校正（正射）         |
| IFishI `method` 4   | Fisheye correction (linear)       | 鱼眼校正（线性）         | 魚眼校正（線性）         |
| IFishI `method` 5   | Fisheye correction (equisolid)    | 鱼眼校正（等立体角）     | 魚眼校正（等立體角）     |
| IFishI `method` 6   | Fisheye correction (panoramic)    | 鱼眼校正（全景）         | 魚眼校正（全景）         |
| IFishI `method` 7   | Add fisheye effect (orthographic) | 添加鱼眼效果（正射）     | 添加魚眼效果（正射）     |
| IFishI `method` 8   | Add fisheye effect (linear)       | 添加鱼眼效果（线性）     | 添加魚眼效果（線性）     |
| IFishI `method` 9   | Add fisheye effect (equisolid)    | 添加鱼眼效果（等立体角） | 添加魚眼效果（等立體角） |
| IFishI `method` 10  | Add fisheye effect (panoramic)    | 添加鱼眼效果（全景）     | 添加魚眼效果（全景）     |

### Other languages (first draft)

First-draft translations for `fr`, `es`, `ja`, `ru`, `de`, `ko` and `pt-br`,
to be reviewed by native speakers for UI length, naturalness and term
consistency before merging into the providers. Until merged, other languages
still copy `en` in `FilterScribeModalLangProvider` (except the provisional
`LangProviderBase` entries). English plugin names, parameter codes and model
names are kept as-is; `Division` is always a model name, `PSF` keeps its
Point Spread Function meaning, and `Kernel`/`Limit`/`Plane`/`Channel` are
translated by context, not word-for-word. The five Fisheye projection names
are kept as technical names.

#### 1. LangProviderBase — common terms

| Key           | en            | fr                 | es                 | ja       | ru                 | de                  | ko     | pt-br            |
|---------------|---------------|--------------------|--------------------|----------|--------------------|---------------------|--------|------------------|
| Denoise       | Denoise       | Réduction du bruit | Reducción de ruido | ノイズ除去  | Шумоподавление     | Rauschunterdrückung | 노이즈 제거 | Redução de ruído |
| Geometry      | Geometry      | Géométrie          | Geometría          | ジオメトリ    | Геометрия          | Geometrie           | 기하학    | Geometria        |
| Blur          | Blur          | Flou               | Desenfoque         | ぼかし      | Размытие           | Weichzeichnung      | 흐림     | Desfoque         |
| Sharpen       | Sharpen       | Netteté            | Nitidez            | シャープ化   | Повышение резкости | Schärfen            | 선명화    | Nitidez          |
| Range         | Range         | Plage              | Rango              | 範囲     | Диапазон           | Bereich             | 범위     | Intervalo        |
| Radius        | Radius        | Rayon              | Radio              | 半径     | Радиус             | Radius              | 반경     | Raio             |
| Kernel        | Kernel        | Noyau              | Núcleo             | カーネル     | Ядро               | Kernel              | 커널     | Núcleo           |
| Tolerance     | Tolerance     | Tolérance          | Tolerancia         | 許容誤差 | Допуск             | Toleranz            | 허용 오차  | Tolerância       |
| Strength      | Strength      | Intensité          | Intensidad         | 強度     | Сила               | Stärke              | 강도     | Intensidade      |
| Planes        | Planes        | Plans              | Planos             | プレーン     | Плоскости          | Ebenen              | 평면     | Planos           |
| Mode          | Mode          | Mode               | Modo               | モード      | Режим              | Modus               | 모드     | Modo             |
| Threshold     | Threshold     | Seuil              | Umbral             | しきい値    | Порог              | Schwellenwert       | 임계값    | Limite           |
| Boost         | Boost         | Amplification      | Realce             | ブースト     | Усиление           | Verstärkung         | 증폭     | Reforço          |
| Type          | Type          | Type               | Tipo               | 種類     | Тип                | Typ                 | 유형     | Tipo             |
| Channel       | Channel       | Canal              | Canal              | チャンネル    | Канал              | Kanal               | 채널     | Canal            |
| Operation     | Operation     | Opération          | Operación          | 操作     | Операция           | Vorgang             | 연산     | Operação         |
| Interpolation | Interpolation | Interpolation      | Interpolación      | 補間     | Интерполяция       | Interpolation       | 보간     | Interpolação     |
| Scale         | Scale         | Échelle            | Escala             | スケール     | Масштаб            | Skalierung          | 배율     | Escala           |
| Limit         | Limit         | Limite             | Límite             | 制限     | Ограничение        | Begrenzung          | 제한     | Limite           |
| Frequency     | Frequency     | Fréquence          | Frecuencia         | 周波数   | Частота            | Frequenz            | 주파수    | Frequência       |
| Horizontal    | Horizontal    | Horizontal         | Horizontal         | 水平     | Горизонтальный     | Horizontal          | 수평     | Horizontal       |
| Vertical      | Vertical      | Vertical           | Vertical           | 垂直     | Вертикальный       | Vertikal            | 수직     | Vertical         |
| Center        | Center        | Centre             | Centro             | 中心     | Центр              | Zentrum             | 중심     | Centro           |
| Morphology    | Morphology    | Morphologie        | Morfología         | モルフォロジー  | Морфология         | Morphologie         | 형태학    | Morfologia       |

#### 2. Function names

| Key               | en                           | fr                                          | es                                          | ja                      | ru                                         | de                                          | ko             | pt-br                                   |
|-------------------|------------------------------|---------------------------------------------|---------------------------------------------|-------------------------|--------------------------------------------|---------------------------------------------|----------------|-----------------------------------------|
| Fan               | Line-noise filter            | Suppression du bruit en bandes horizontales | Eliminación de ruido en bandas horizontales | 水平縞ノイズ除去           | Удаление горизонтальных полосовых шумов    | Entfernung horizontaler Streifenstörungen   | 수평 줄무늬 노이즈 제거  | Remoção de ruído em faixas horizontais  |
| GBlur             | Gaussian blur                | Flou gaussien                               | Desenfoque gaussiano                        | ガウスぼかし                  | Гауссово размытие                          | Gaußsche Weichzeichnung                     | 가우시안 블러        | Desfoque gaussiano                      |
| Median            | Adaptive median              | Filtre médian adaptatif                     | Filtro mediano adaptativo                   | 適応型メディアンフィルター        | Адаптивный медианный фильтр                | Adaptiver Medianfilter                      | 적응형 중앙값 필터     | Filtro mediano adaptativo               |
| Mean              | Neighborhood mean            | Moyenne de voisinage                        | Media del vecindario                        | 近傍平均                | Среднее по окрестности                     | Nachbarschaftsmittelwert                    | 주변 평균          | Média da vizinhança                     |
| Veed              | Noise de-sheen               | Suppression du bruit vert de faible niveau  | Eliminación de ruido verde de bajo nivel    | 低レベルの緑色ノイズ除去       | Удаление низкоуровневого зелёного шума     | Entfernung niederpegeligen grünen Rauschens | 저레벨 녹색 노이즈 제거  | Remoção de ruído verde de baixo nível   |
| SaltPepper        | Salt & pepper removal        | Suppression du bruit impulsionnel           | Eliminación de ruido de sal y pimienta      | ごま塩ノイズ除去             | Удаление импульсного шума                  | Salz-und-Pfeffer-Rauschunterdrückung        | 소금-후추 노이즈 제거   | Remoção de ruído sal e pimenta          |
| DeJitter          | Jitter correction            | Correction du tremblement                   | Corrección de fluctuaciones                 | ジッター補正                | Коррекция дрожания                         | Jitter-Korrektur                            | 지터 보정          | Correção de tremulação                  |
| StepFilter        | Step-noise filter            | Filtre de bruit en escalier                 | Filtro de ruido escalonado                  | 階段状ノイズフィルター          | Фильтр ступенчатого шума                   | Stufenrauschfilter                          | 계단형 노이즈 필터     | Filtro de ruído em degraus              |
| Hist / TweakHist  | Histogram equalization       | Égalisation d'histogramme                   | Ecualización del histograma                 | ヒストグラム均等化            | Эквализация гистограммы                    | Histogrammausgleich                         | 히스토그램 평활화      | Equalização de histograma               |
| F1QClean          | 1D frequency clean           | Nettoyage fréquentiel 1D                    | Limpieza frecuencial 1D                     | 1次元周波数領域のノイズ除去 | Очистка в частотной области 1D             | 1D-Frequenzbereichsbereinigung              | 1차원 주파수 영역 정리  | Limpeza no domínio da frequência 1D     |
| F2QBlur           | 2D frequency blur            | Flou fréquentiel 2D                         | Desenfoque frecuencial 2D                   | 2次元周波数領域のぼかし     | Размытие в частотной области 2D            | 2D-Frequenzbereichsweichzeichnung           | 2차원 주파수 영역 블러  | Desfoque no domínio da frequência 2D    |
| F2QSharp          | Frequency-domain sharpen     | Netteté dans le domaine fréquentiel         | Enfoque en el dominio de la frecuencia      | 周波数領域のシャープ化       | Повышение резкости в частотной области     | Schärfung im Frequenzbereich                | 주파수 영역 선명화     | Nitidez no domínio da frequência        |
| F1QLimit          | Row peak limiter             | Limiteur des pics spectraux par ligne       | Limitador de picos espectrales por línea    | 行スペクトルピークリミッター         | Ограничитель спектральных пиков по строкам | Zeilenweiser Spektralspitzenbegrenzer       | 행 스펙트럼 피크 제한   | Limitador de picos espectrais por linha |
| F2QLimit          | 2D peak limiter              | Limiteur de pics spectraux 2D               | Limitador de picos espectrales 2D           | 2次元スペクトルピークリミッター      | Ограничитель спектральных пиков 2D         | 2D-Spektralspitzenbegrenzer                 | 2차원 스펙트럼 피크 제한 | Limitador de picos espectrais 2D        |
| F2QCorr           | Cross-correlation            | Analyse de corrélation croisée              | Análisis de correlación cruzada             | 相互相関解析            | Анализ взаимной корреляции                 | Kreuzkorrelationsanalyse                    | 상호 상관 분석       | Análise de correlação cruzada           |
| Fisheye           | Fisheye correction           | Correction de l'effet fisheye               | Corrección de ojo de pez                    | 魚眼補正                | Коррекция эффекта «рыбий глаз»             | Fisheye-Korrektur                           | 어안 왜곡 보정       | Correção de olho de peixe               |
| Reform            | Quadrilateral reform         | Transformation quadrilatérale               | Transformación cuadrilateral                | 四辺形変換              | Четырёхугольное преобразование             | Vierecktransformation                       | 사각형 변환         | Transformação quadrilateral             |
| DeBarrel / Barrel | Radial Distortion Correction | Correction de la distorsion radiale         | Corrección de la distorsión radial          | 放射状歪み補正           | Коррекция радиальной дисторсии             | Radiale Verzeichnungskorrektur              | 방사형 왜곡 보정      | Correção de distorção radial            |
| Morph             | Morphology                   | Traitement morphologique                    | Procesamiento morfológico                   | モルフォロジー処理             | Морфологическая обработка                  | Morphologische Verarbeitung                 | 형태학적 처리        | Processamento morfológico               |

#### 3. Parameter names

| Key                            | en                              | fr                                           | es                                         | ja                      | ru                                                | de                                           | ko                  | pt-br                                    |
|--------------------------------|---------------------------------|----------------------------------------------|--------------------------------------------|-------------------------|---------------------------------------------------|----------------------------------------------|---------------------|------------------------------------------|
| `span`                         | Range                           | Plage                                        | Rango                                      | 範囲                    | Диапазон                                          | Bereich                                      | 범위                  | Intervalo                                |
| `rad` / `ksize`                | Radius / kernel                 | Rayon / taille du noyau                      | Radio / tamaño del núcleo                  | 半径 / カーネルサイズ          | Радиус / размер ядра                              | Radius / Kernelgröße                         | 반경 / 커널 크기          | Raio / tamanho do núcleo                 |
| `sd`                           | Standard deviation              | Écart-type                                   | Desviación estándar                        | 標準偏差                | Стандартное отклонение                            | Standardabweichung                           | 표준 편차               | Desvio padrão                            |
| `maxgrid`                      | Max grid                        | Taille maximale de la grille                 | Tamaño máximo de la cuadrícula             | 最大グリッドサイズ             | Максимальный размер сетки                         | Maximale Rastergröße                         | 최대 그리드 크기           | Tamanho máximo da grade                  |
| `grid`                         | Grid size                       | Taille de la grille                          | Tamaño de la cuadrícula                    | グリッドサイズ                 | Размер сетки                                      | Rastergröße                                  | 그리드 크기              | Tamanho da grade                         |
| `tol`                          | Tolerance                       | Tolérance                                    | Tolerancia                                 | 許容誤差                | Допуск                                            | Toleranz                                     | 허용 오차               | Tolerância                               |
| `edge`                         | Preserve edges                  | Préserver les contours                       | Conservar los bordes                       | エッジを保持                | Сохранять границы                                 | Kanten erhalten                              | 가장자리 보존             | Preservar bordas                         |
| `plus` / `minus`               | Plus / minus tolerance          | Tolérance positive / négative                | Tolerancia positiva / negativa             | 正 / 負の許容誤差        | Положительный / отрицательный допуск              | Positive / negative Toleranz                 | 양수 / 음수 허용 오차       | Tolerância positiva / negativa           |
| `u` / `v` / `yy` / `uu` / `vv` | U / V / Y plane                 | Plans U / V / Y                              | Componentes U / V / Y                      | U / V / Y 成分          | Компоненты U / V / Y                              | U- / V- / Y-Komponente                       | U / V / Y 성분        | Componentes U / V / Y                    |
| `uv`                           | Process UV                      | Traiter les composantes UV                   | Procesar componentes UV                    | UV 成分を処理            | Обрабатывать компоненты UV                        | UV-Komponenten verarbeiten                   | UV 성분 처리            | Processar componentes UV                 |
| `str` (Veed)                   | Strength                        | Intensité                                    | Intensidad                                 | 強度                    | Интенсивность                                     | Stärke                                       | 강도                  | Intensidade                              |
| `ry` / `gu` / `bv`             | R/Y / G/U / B/V plane           | Composantes R/Y, G/U, B/V                    | Componentes R/Y, G/U, B/V                  | R/Y・G/U・B/V 成分        | Компоненты R/Y, G/U, B/V                          | R/Y-, G/U-, B/V-Komponenten                  | R/Y, G/U, B/V 성분    | Componentes R/Y, G/U, B/V                |
| `pry` / `pgu` / `pbv`          | R/Y / G/U / B/V limit           | Limite positif R/Y, G/U, B/V                 | Límite positivo R/Y, G/U, B/V              | R/Y・G/U・B/V 正側制限    | Положительный предел R/Y, G/U, B/V                | Positive Begrenzung R/Y, G/U, B/V            | R/Y, G/U, B/V 양의 제한 | Limite positivo R/Y, G/U, B/V            |
| `planes`                       | Planes                          | Plans                                        | Planos                                     | プレーン                    | Плоскости                                         | Ebenen                                       | 평면                  | Planos                                   |
| `plimit`                       | P-limit (positive)              | Limite positif                               | Límite positivo                            | 正側制限                | Положительный предел                              | Positive Begrenzung                          | 양의 제한               | Limite positivo                          |
| `mlimit`                       | M-limit (negative)              | Limite négatif                               | Límite negativo                            | 負側制限                | Отрицательный предел                              | Negative Begrenzung                          | 음의 제한               | Limite negativo                          |
| Use individual P-limit         | Individual P-limits             | Utiliser des limites positives individuelles | Usar límites positivos individuales        | 正側制限を個別に設定      | Использовать индивидуальные положительные пределы | Individuelle positive Begrenzungen verwenden | 양의 제한 개별 설정         | Usar limites positivos individuais       |
| Use individual M-limit         | Individual M-limits             | Utiliser des limites négatives individuelles | Usar límites negativos individuales        | 負側制限を個別に設定      | Использовать индивидуальные отрицательные пределы | Individuelle negative Begrenzungen verwenden | 음의 제한 개별 설정         | Usar limites negativos individuais       |
| `opt`                          | Mode                            | Mode                                         | Modo                                       | モード                     | Режим                                             | Modus                                        | 모드                  | Modo                                     |
| `avg`                          | Use average                     | Utiliser la moyenne                          | Usar el promedio                           | 平均値を使用             | Использовать среднее значение                     | Mittelwert verwenden                         | 평균값 사용              | Usar a média                             |
| `feedback`                     | Feedback loops                  | Nombre de rétroactions                       | Número de iteraciones de retroalimentación | フィードバック反復回数         | Число циклов обратной связи                       | Anzahl der Rückkopplungsschleifen            | 피드백 반복 횟수           | Número de ciclos de realimentação        |
| `jmax`                         | Max jitter                      | Tremblement maximal                          | Fluctuación máxima                         | 最大ジッター量              | Максимальная величина дрожания                    | Maximale Jitter-Stärke                       | 최대 지터량              | Tremulação máxima                        |
| `th` / `thresh`                | Threshold                       | Seuil                                        | Umbral                                     | しきい値                   | Порог                                             | Schwellenwert                                | 임계값                 | Limite                                   |
| `wsyn`                         | Sync width                      | Largeur de la fenêtre de synchronisation     | Ancho de la ventana de sincronización      | 同期ウィンドウ幅             | Ширина окна синхронизации                         | Synchronisationsfensterbreite                | 동기화 창 너비            | Largura da janela de sincronização       |
| `add`                          | Additive noise                  | Bruit additif                                | Ruido aditivo                              | 加法性ノイズ               | Аддитивный шум                                    | Additives Rauschen                           | 가산 노이즈              | Ruído aditivo                            |
| `boost`                        | Boost                           | Amplification                                | Realce                                     | ブースト                    | Усиление                                          | Verstärkung                                  | 증폭                  | Reforço                                  |
| `segmenthor` / `segmentvert`   | Horizontal / vertical segment   | Segmentation horizontale / verticale         | Segmentación horizontal / vertical         | 水平 / 垂直分割         | Горизонтальное / вертикальное разбиение           | Horizontale / vertikale Segmentierung        | 수평 / 수직 분할          | Segmentação horizontal / vertical        |
| `clip` / `limit`               | Clipped values / limit          | Valeurs écrêtées / limite                    | Valores recortados / límite                | クリップ値 / 制限           | Обрезанные значения / ограничение                 | Begrenzte Werte / Begrenzung                 | 클리핑 값 / 제한          | Valores cortados / limite                |
| `type`                         | Type                            | Type                                         | Tipo                                       | 種類                    | Тип                                               | Typ                                          | 유형                  | Tipo                                     |
| `line` / `psf`                 | Linear / point spread function  | Linéaire / fonction d'étalement du point     | Lineal / función de dispersión del punto   | 線形 / 点像分布関数     | Линейный / функция рассеяния точки                | Linear / Punktspreizfunktion                 | 선형 / 점 확산 함수        | Linear / função de espalhamento de ponto |
| `x` / `y`                      | X / Y extent                    | Étendue X / Y                                | Extensión X / Y                            | X / Y 範囲              | Диапазон X / Y                                    | X-/Y-Ausdehnung                              | X / Y 범위            | Extensão X / Y                           |
| `wn`                           | White noise                     | Bruit blanc                                  | Ruido blanco                               | 白色ノイズ                 | Белый шум                                         | Weißes Rauschen                              | 백색 노이즈              | Ruído branco                             |
| `scale`                        | Scale                           | Échelle                                      | Escala                                     | スケール                    | Масштаб                                           | Skalierung                                   | 배율                  | Escala                                   |
| `frad`                         | Filter radius                   | Rayon du filtre                              | Radio del filtro                           | フィルター半径               | Радиус фильтра                                    | Filterradius                                 | 필터 반경               | Raio do filtro                           |
| `ham`                          | Hamming window                  | Fenêtre de Hamming                           | Ventana de Hamming                         | ハミング窓                  | Окно Хэмминга                                     | Hamming-Fenster                              | 해밍 창                | Janela de Hamming                        |
| `fromf` / `upto` / `from`      | From / up to frequency          | Fréquence de début / de coupure              | Frecuencia inicial / de corte              | 開始周波数 / 上限周波数 | Начальная / предельная частота                    | Start- / Grenzfrequenz                       | 시작 / 차단 주파수         | Frequência inicial / de corte            |
| `window`                       | Local window                    | Fenêtre locale                               | Ventana local                              | ローカルウィンドウ               | Локальное окно                                    | Lokales Fenster                              | 로컬 창                | Janela local                             |
| `rgb`                          | Channel                         | Canal couleur                                | Canal de color                             | カラーチャンネル                | Цветовой канал                                    | Farbkanal                                    | 색상 채널               | Canal de cor                             |
| `opt` (Morph)                  | Operation                       | Opération                                    | Operación                                  | 操作                    | Операция                                          | Vorgang                                      | 연산                  | Operação                                 |
| `str` (Morph)                  | Structure                       | Élément structurant                          | Elemento estructurante                     | 構造要素                | Структурный элемент                               | Strukturelement                              | 구조 요소               | Elemento estruturante                    |
| `iter`                         | Iterations                      | Nombre d'itérations                          | Número de iteraciones                      | 反復回数                | Число итераций                                    | Anzahl der Iterationen                       | 반복 횟수               | Número de iterações                      |
| `rgb` / `yuv`                  | RGB / YUV channels              | Canaux RGB / YUV                             | Canales RGB / YUV                          | RGB / YUV チャンネル         | Каналы RGB / YUV                                  | RGB- / YUV-Kanäle                            | RGB / YUV 채널        | Canais RGB / YUV                         |
| `norm`                         | Normalized coordinates          | Coordonnées normalisées                      | Coordenadas normalizadas                   | 正規化座標              | Нормализованные координаты                        | Normierte Koordinaten                        | 정규화 좌표              | Coordenadas normalizadas                 |
| `rect` / `quad`                | Rectangle / quadrilateral       | Rectangle / quadrilatère                     | Rectángulo / cuadrilátero                  | 長方形 / 四辺形         | Прямоугольник / четырёхугольник                   | Rechteck / Viereck                           | 직사각형 / 사각형          | Retângulo / quadrilátero                 |
| `q2r` / `qr`                   | Quad to rect                    | Quadrilatère vers rectangle                  | Cuadrilátero a rectángulo                  | 四辺形から長方形へ         | Преобразование четырёхугольника в прямоугольник   | Viereck zu Rechteck                          | 사각형에서 직사각형으로        | Quadrilátero para retângulo              |
| `freqs`                        | Center frequency                | Fréquence centrale                           | Frecuencia central                         | 中心周波数              | Центральная частота                               | Mittenfrequenz                               | 중심 주파수              | Frequência central                       |
| `inner`                        | Inner limiting region           | Zone de limitation intérieure                | Región de limitación interior              | 内側の制限領域           | Внутренняя область ограничения                    | Innerer Begrenzungsbereich                   | 내부 제한 영역            | Região interna de limitação              |
| `warn`                         | Origin/axis handling            | Gestion de l'origine et des axes             | Gestión del origen y los ejes              | 原点 / 軸の処理          | Обработка начала координат и осей                 | Behandlung von Ursprung und Achsen           | 원점 / 축 처리           | Tratamento da origem e dos eixos         |
| `fspec` horizontal / vertical  | Horizontal / vertical frequency | Fréquence horizontale / verticale            | Frecuencia horizontal / vertical           | 水平 / 垂直周波数       | Горизонтальная / вертикальная частота             | Horizontale / vertikale Frequenz             | 수평 / 수직 주파수         | Frequência horizontal / vertical         |
| `method` (Fisheye)             | Projection method               | Type de projection                           | Tipo de proyección                         | 投影方式                | Тип проекции                                      | Projektionstyp                               | 투영 유형               | Tipo de projeção                         |
| `xo` / `yo`                    | Center X / Y                    | Centre X / Y                                 | Centro X / Y                               | 中心 X / Y              | Центр X / Y                                       | Mittelpunkt X / Y                            | 중심 X / Y            | Centro X / Y                             |
| `rix`                          | Refractive-index coefficient    | Coefficient d'indice de réfraction           | Coeficiente del índice de refracción       | 屈折率係数              | Коэффициент показателя преломления                | Brechungsindexkoeffizient                    | 굴절률 계수              | Coeficiente do índice de refração        |
| `fov`                          | Field of view                   | Champ de vision                              | Campo de visión                            | 視野角                  | Поле зрения                                       | Sichtfeld                                    | 시야각                 | Campo de visão                           |
| `method` (DeBarrel)            | Correction method               | Méthode de correction                        | Método de corrección                       | 補正方式                | Метод коррекции                                   | Korrekturmethode                             | 보정 방식               | Método de correção                       |
| `pin`                          | Distortion type                 | Sens de la distorsion                        | Sentido de la distorsión                   | 歪みの種類                | Тип дисторсии                                     | Verzerrungsrichtung                          | 왜곡 방향               | Tipo de distorção                        |
| `a` / `b` / `c` / `abc`        | Coefficient A / B / C           | Coefficients de distorsion A / B / C         | Coeficientes de distorsión A / B / C       | 歪み係数 A / B / C       | Коэффициенты дисторсии A / B / C                  | Verzeichnungskoeffizienten A / B / C         | 왜곡 계수 A / B / C     | Coeficientes de distorção A / B / C      |

#### 4. Value display names

| Key                           | en                            | fr                                       | es                                     | ja                   | ru                                   | de                               | ko               | pt-br                                 |
|-------------------------------|-------------------------------|------------------------------------------|----------------------------------------|----------------------|--------------------------------------|----------------------------------|------------------|---------------------------------------|
| Orthographic                  | Orthographic                  | Orthographique                           | Ortográfica                            | 正射影               | Ортографическая                      | Orthografisch                    | 정사영              | Ortográfica                           |
| Linear                        | Linear                        | Linéaire                                 | Lineal                                 | 線形                 | Линейная                             | Linear                           | 선형               | Linear                                |
| Equisolid                     | Equisolid                     | Équisolide                               | Equisólida                             | 等立体角             | Равновеликая                         | Äquiflächig                      | 등입체각             | Equissólida                           |
| Panoramic                     | Panoramic                     | Panoramique                              | Panorámica                             | パノラマ                 | Панорамная                           | Panoramisch                      | 파노라마             | Panorâmica                            |
| Radial                        | Radial                        | Radiale                                  | Radial                                 | 放射状               | Радиальная                           | Radial                           | 방사형              | Radial                                |
| Accept all                    | Accept all                    | Tout accepter                            | Aceptar todo                           | すべて許可              | Принять всё                          | Alle akzeptieren                 | 모두 허용            | Aceitar tudo                          |
| Reject frequency origin point | Reject frequency origin point | Exclure l'origine fréquentielle          | Excluir el origen de frecuencia        | 周波数領域の原点を除外 | Исключить начало частотных координат | Frequenzursprung ausschließen    | 주파수 영역 원점 제외     | Excluir a origem da frequência        |
| Also reject frequency axes    | Also reject frequency axes    | Exclure également les axes fréquentiels  | Excluir también los ejes de frecuencia | 周波数軸も除外        | Также исключить частотные оси        | Auch Frequenzachsen ausschließen | 주파수 축도 제외        | Excluir também os eixos de frequência |
| Brown–Conrady                 | Brown–Conrady                 | Modèle de Brown-Conrady                  | Modelo de Brown-Conrady                | Brown–Conrady モデル    | Модель Брауна — Конради              | Brown-Conrady-Modell             | Brown–Conrady 모델 | Modelo de Brown-Conrady               |
| Division                      | Division                      | Modèle divisionnel                       | Modelo de división                     | 除算モデル              | Делительная модель                   | Divisionsmodell                  | 나눗셈 모델           | Modelo de divisão                     |
| Barrel Correction             | Barrel Correction             | Correction de la distorsion en barillet  | Corrección de distorsión de barril     | 樽型歪み補正          | Коррекция бочкообразной дисторсии    | Kissenverzeichnungskorrektur     | 배럴 왜곡 보정         | Correção de distorção em barril       |
| Pincushion Correction         | Pincushion Correction         | Correction de la distorsion en coussinet | Corrección de distorsión de cojín      | 糸巻き型歪み補正       | Коррекция подушкообразной дисторсии  | Tonnenverzeichnungskorrektur     | 핀쿠션 왜곡 보정        | Correção de distorção em almofada     |

### Pending translations (not yet done)

- `IFishI` other-language (`fr`/`es`/`ja`/`ru`/`de`/`ko`/`pt-br`) entries
  for its title, `fk`/`fdia`/`method` 1–10 values: pending native-speaker
  review (en / zh-cn / zh-tw are decided above; `test`/`dots`/`dim` are
  ignored and need no entries). `SrcReviser.FisheyeResolutionLabel`:
  en "Fisheye" / zh-cn 鱼眼后 / zh-tw 魚眼後; other languages copy `en`
  until reviewed, following the existing `SrcReviserLangProvider` pattern.
- `DeBarrel`/`Barrel` calibration parameters `test`/`dots`/`dim`: pending
  the Unsure decision; `method`/`pin`/`a`/`b`/`c`/`abc` are already listed
  above.
- `LangProviderBase` other-language entries in code are provisional; the
  "Other languages" tables above are the planned first draft to merge into
  them, not the other way round.

## Finished

Filters whose implementation has landed in code (VM state, XAML section,
generated script string, and translations wired) move here from Ready as
they are completed, with the commit/batch noted. A filter is Finished
only after `dotnet build` passes; A/B preview against AviSynth+ /
VapourSynth is verified separately (neither ships in the repo).

- Free Rotate (`Turn` / `Rotate`) — pre-existing, not part of this plan.
- Blur batch (first batch implemented; `dotnet build` passes, A/B preview
  against AviSynth+ / VapourSynth still pending):
  - `GBlur` (both) — AVS `rad`/`sd`/`u`/`v`; VCM `ksize` (Step 2) / `sd`,
    with the ineffective-combination hint.
  - `F2QBlur` (both) — Linear/Focus single-select, `x`/`y` dynamic
    ≤ `W/8` / `H/8`, `y` magnitude + Negative checkbox; `x`/`y` both 0
    gates insertion.
  - `F2QSharp` (both) — `wn` hundredths, `scale` 1–100 + ×1000 toggle,
    `frad`, AVS `ham`/`uv`, VCM `ham` via `FilterOptionalSlider` plus one
    merged Planes `0`/`1`/`2` control (≥ 1 enabled; emitted as both
    `rgb` and `yuv`).
  - `Morph` (AVS only, last subsection of BlurSharpen) — `opt`/`str`
    sliders with name `ValueText`, `iter` via `FilterOptionalSlider`
    gated by `opt ∈ {dilate, erode}`.
  - Tick positioning fix: scaled/name tick labels (`GBlur`/`F2QSharp`
    `sd`/`wn`, `Morph` `opt`/`str`) bind paired `TickLabelValues` so
    labels sit at their values instead of parsing to 0 / squeezed left;
    `Morph` `iter` now carries `TickLabels`/`TickLabelValues` (1–6).
- Frequency denoise batch (implemented; `dotnet build` passes, A/B
  preview against AviSynth+ / VapourSynth still pending), in its own
  `Denoise (Frequency Domain)` `Expander` (script tabs only):
  - `F1QClean` (both) — AVS `option=0` fixed, `span` 5–49, `from`/`upto`
    via `IntegerMinMaxSlider` (half scale 0–256,
    `MinimumGap = span`), `AssumeFrameBased().SeparateFields()`
    before the call. AVS clamps on the half scale: `from` in
    `span/2 … 256-span/2-span`, `upto` in `from+span … 256-span/2`
    (do not use VCM's full-scale bounds). VCM `span` is odd 3–63
    (Step 2), `fromf` in `10+span/2 … 245-span/2`, `upto` in
    `fromf+span … 502-span` (track 0–512). `span` changes re-clamp
    `from`/`fromf` against its absolute bounds first, then push
    `upto` up.
  - `F1QLimit` (VCM only) — single `freqs` group; `span` odd 3–63,
    `limit` 0–99, `freqs` bounds `10+span/2 … 502-span/2` re-clamped
    when `span` changes.
  - `F2QLimit` (VCM only) — single `fspec` group; `grid` 1–50 drives
    `inner`'s maximum, `warn` single-select checkbox row
    (0 accept all / 1 origin / 2 axes), `fspec` as horizontal /
    vertical / limit sliders.

- Spatial denoise batch (implemented; `dotnet build` passes, A/B preview
  against AviSynth+ / VapourSynth still pending), split into
  `Denoise (ManyPlus)` and `Denoise (VCM)` `Expander`s (tab-visible
  only, direct backend bindings):
  - `Fan` (both) — AVS `span` odd, dynamic ≤ `W/4`; VCM `span` odd
    3–51; `plus`/`minus` tenths 0–5; `edge`/`uv`.
  - `Median` (both) — `maxgrid` odd 3–11; AVS `yy`/`uu`/`vv`, VCM
    `plane[3]`; ≥ 1 plane required.
  - `Mean` (both) — AVS `grid` odd 3–15, `tol` hundredths (default
    0.1), `uv`; VCM `grid` odd 3–11, `tol` hundredths (default 0.05).
  - `DeJitter` (both) — `jmax` dynamic ≤ `W/4` re-clamps `wsyn`
    (≤ `W - jmax`, VCM also ≤ 40); `th`/`thresh` in 0.05 steps.
  - `StepFilter` (both) — `boost` tenths 5–50; segments 16..`W/2` /
    `H/2` (`segment = 0` omitted); AVS `clip` / VCM `limit`.
  - `Veed` (both) — shared P-limit (AVS) / P- and M-limit (VCM) by
    default, individual checkbox snapshots the shared value and
    reveals the hidden sliders; ≥ 1 plane required.
  - `SaltPepper` (both) — AVS `opt` single-select, `feedback` via
    `FilterOptionalSlider` gated by `avg`; VCM planes checked → `3`,
    `tol` 0–5; ≥ 1 plane required.

## Implementation order

1. Denoise batch (Fan, GBlur, Median, Mean, DeJitter, StepFilter,
   Veed both, SaltPepper both, TweakHist type 1 (AVS), F1QClean both, F1QLimit
   VCM only, F2QLimit VCM only) — existing controls only.
2. BlurSharpen batch (F2QBlur both, F2QSharp both, Morph AVS) — existing
   controls only. GBlur (Denoise batch, Gaussian blur) is implemented
   alongside this batch.
3. Geometry batch (Reform both, Fisheye both, DeBarrel / Barrel both,
   IFishI AVS only — all Ready; first `ComboBox` use), plus the
   Fisheye→SrcReviser preset (see Fisheye output size section). No
   second-clip picker is ever built (see second-clip rule). FFTW3f is
   already bundled.
4. Verify each batch with `dotnet build` plus A/B preview against
   AviSynth+ / VapourSynth (neither ships in the repo).
