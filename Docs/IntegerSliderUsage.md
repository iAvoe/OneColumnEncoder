# IntegerSlider Usage

This document covers the reusable `IntegerSlider` control used across the app for integer-valued ranges.

## What it is

`IntegerSlider` is a WPF `UserControl` that pairs a label, a custom thumb, a floating value popup, and optional tick labels. It is used when the UI needs an integer range with visual position feedback, not a plain `Slider`.

## Main usages

`IntegerSlider` is used in these places:

- `Components/EncoderPreviewPanel.xaml` for preview position selection
- `Components/VpyPreviewPanel.xaml` for VapourSynth preview position selection
- `Components/EncoderRateControlPanel.xaml` for CRF and ABR controls
- `Components/EncoderCustomParamsPanel.xaml` for keyframe interval controls
- `Components/EncoderAutoParamsPanel.xaml` for ffprobe automatic-parameter tuning
- `Components/EncodingMonitor.xaml` for sample interval control
- `Views/SampleClipModal.xaml` for clip duration
- `Views/ParallelismConfModal.xaml` for thread count
- `Views/FilterScribeModal.xaml` for scale and ASharp sharpening values

`IntegerMinMaxSlider` is used alongside it for paired endpoints that must not cross:

- `Views/FilterScribeModal.xaml` for the AviSynth Crop kept rectangle (X and Y axes)

## Basic binding pattern

```xml
<comps:IntegerSlider Grid.Column="1"
                     Minimum="0"
                     Maximum="{Binding MaxValue}"
                     Value="{Binding CurrentValue, Mode=TwoWay}"
                     TickLabels="{Binding Labels}"
                     TickCount="5"
                     LabelWidth="0"
                     HorizontalAlignment="Stretch" />
```

When the tick labels are formatted rather than plain numbers, pair them with explicit values so the
positions stay correct and the popup can show a different text:

```xml
<comps:IntegerSlider Minimum="100"
                     Maximum="300"
                     Step="10"
                     Value="{Binding X264AutoLookaheadPercent, Mode=TwoWay}"
                     ValueText="{Binding X264LookaheadDisplay, Mode=OneWay}"
                     TickLabels="{Binding AutoLookaheadLabels}"
                     TickLabelValues="{Binding AutoLookaheadValues}" />
```

## Min/max slider

`IntegerMinMaxSlider` mirrors `IntegerSlider` (label, ticks, step snapping, logarithmic scale,
popups) but exposes two thumbs bound to `MinValue` and `MaxValue`. `Minimum`/`Maximum` remain the
track bounds, and `MinimumGap` is the smallest allowed distance between the two selected values.
Dragging one thumb past that gap pushes the other thumb instead of crossing it:

```xml
<comps:IntegerMinMaxSlider Minimum="{Binding CropHorizontalMinimum}"
                           Maximum="{Binding CropHorizontalMaximum}"
                           MinimumGap="{Binding CropHorizontalMinimumGap}"
                           Step="{Binding CropHorizontalStep}"
                           MinValue="{Binding CropHorizontalMinValue, Mode=TwoWay}"
                           MaxValue="{Binding CropHorizontalMaxValue, Mode=TwoWay}"
                           TickLabels="{Binding CropHorizontalTickLabels}" />
```

The min/max slider uses a separate XAML/code-behind file so existing single-value `IntegerSlider`
usages stay untouched. Shared track math lives in `Components/IntegerSliderMath.cs`; both controls
implement `IIntegerSliderControl` so `IntegerSliderGroup` can align their labels together, and
`SliderBindingProxy` exposes `MinMaxSlider` for tick-label containers.

## Float-valued filters without decimals

Filters that only accept floats (for example ASharp `T`/`D`/`B`) keep the slider integer-based and
format the value with a fixed `.0` fraction when the script text and tick labels are generated. The
`ValueText` then shows the same `2.0`-style text as the inserted parameter, so the control itself
needs no decimal support.

## Important properties

- `Minimum` and `Maximum` define the integer range.
- `Value` is the bound selection.
- `TickLabels` supplies the displayed labels under the track.
- `TickLabelValues` optionally pairs each label with a numeric value, so labels can be formatted freely (for example `×1.8`) instead of starting with the number used for positioning.
- `TickCount` keeps the track layout stable when labels are present.
- `Step` snaps movement to a fixed integer increment.
- `SnapToTicks` keeps the selected value aligned to ticks.
- `IsLogarithmic` switches the position math to a logarithmic scale.

## Preview panel behavior

In `ImgPreviewerVM`, the preview slider is initialized from source ffprobe data. When source stats are available, `PreviewPositionSeconds` starts near the middle of the available range; otherwise it starts at `0`.

## Implementation notes

- The thumb position is calculated from `Minimum`, `Maximum`, and `Value`.
- The popup and tick labels use the same range math, so they stay aligned with the thumb.
- Do not place a value `TextBlock` beside the slider (for example in a trailing `Auto` column). The popup already shows the current or mapped value, and a variable-width text column resizes the track, which makes the thumb travel change while dragging.
- `Maximum` and `TickCount` changes re-clamp the current value.
- On `IntegerMinMaxSlider`, changing either bound normalizes the pair and preserves `MinimumGap` by pushing the opposite bound.
- Tick label containers read the slider through `SliderBindingProxy` (`Components/SliderBindingProxy.cs`) instead of `RelativeSource FindAncestor`. Container styles are applied while the container is still being generated, so ancestor lookups there fail and log "Cannot find source" binding warnings whenever `TickLabels` is replaced.
