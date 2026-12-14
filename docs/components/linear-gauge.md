# LinearGauge

`Dialarium.Avalonia.Controls.LinearGauge` is a read-only measurement instrument.
Configure [DialariumTheme](../getting-started.md) and declare
`xmlns:controls="using:Dialarium.Avalonia.Controls"` on your view.

```xml
<controls:LinearGauge Label="Tank level" Unit="%"
                      Minimum="0" Maximum="100" Value="{Binding Level}"
                      Orientation="Vertical" />
```

## Scale and direction

`Orientation` defaults to `Horizontal`: minimum is at the left, maximum at the
right. `Vertical` places minimum at the bottom and maximum at the top.
`IsDirectionReversed="True"` exchanges the endpoints, including ticks, bands,
fill origin, and pointer. The filled bar starts at minimum, not at zero.
Vertical tracks are centered horizontally over the numeric readout; tick labels
sit to the right of that shared centerline.

### Movement and pointer styles

`MovementMode` defaults to `MovingPointer`, preserving the stationary scale and
moving filled bar. Set `MovementMode="MovingScale"` to hold the pointer at the
viewport center while the track, ticks, labels, and threshold bands slide beneath
it. This tape-style presentation has no value fill.

The viewport spans `Maximum - Minimum`, centered on the effective reading, so
half that interval is visible on each side of the pointer. By default the scale
is finite: it does not wrap or invent ticks beyond the configured bounds. Near
either endpoint, the area beyond that endpoint is blank. Raw out-of-range
readouts remain unchanged while the tape clamps to the nearest bound. Missing,
invalid, and bad-quality readings hide the moving tape and pointer.

`PointerStyle` supports `Auto`, `Triangle`, and `Line`. `Auto` uses the triangular
head in moving-pointer mode and a plain line in moving-scale mode. Explicit
choices apply to either mode and both orientations. `NeedleBrush` and
`NeedleThickness` style the pointer independently of range coloring.

```xml
<controls:LinearGauge Label="Air speed" Unit="kt"
                      Minimum="0" Maximum="300" Value="{Binding AirSpeed}"
                      Orientation="Vertical" MovementMode="MovingScale"
                      PointerStyle="Line" IsAnimationEnabled="True" />
```

The scale uses `MajorTickCount`, `MinorTickCount`, `ShowTickLabels`, and
`TickLabelFormat`. Crowded labels are omitted, never clipped or overlapped;
moving-tape labels appear only when fully inside the viewport.
Scales shorter than 128 DIPs omit labels and minor ticks. Give a vertical
instrument sufficient height for the scale plus its label, readout, and status.

### Closed-loop scales

Set `IsCyclic="True"` for periodic measurements such as navigation heading.
Readings wrap into `[Minimum, Maximum)`: on a 0–360 scale, 360 becomes 0,
361 becomes 1, and -1 becomes 359. `Value` remains untouched; `EffectiveValue`,
the readout, active range, status, and numeric accessibility value use the
wrapped reading. The interval must have a finite positive length.

In moving-scale mode, adjacent copies of the cached tape fill the viewport
without blank ends or duplicate seam ticks. Animation crosses the seam by the
shortest path and can retarget while crossing. Both orientations and reversed
direction are supported.

```xml
<controls:LinearGauge Label="Heading" Unit="°"
                      Minimum="0" Maximum="360" Value="{Binding Heading}"
                      Orientation="Vertical" MovementMode="MovingScale"
                      IsCyclic="True" PointerStyle="Line"
                      MajorTickCount="13" FormatString="F0"
                      IsAnimationEnabled="True" />
```

Omit `Orientation="Vertical"` for a horizontal heading tape.

## Measurements and ranges

LinearGauge inherits the same [measurement contract as RadialGauge](radial-gauge.md):

- `Value` remains the raw reading, even outside `Minimum`/`Maximum`.
  For finite scales, `EffectiveValue` clamps only the visual position and the
  readout shows the raw value. Cyclic scales instead use the wrapped reading
  for presentation, as described above.
- NaN is missing; infinity and invalid configuration have visible status.
  Bad quality hides the bar and marker. Stale/uncertain usable samples remain visible.
- `Ranges` contains `GaugeRange` intervals with severity, label, and optional brush.
  Observable collection and interval edits are tracked while attached.
- `FormatString`, `Culture`, `Unit`, and `Strings` configure formatting/localization.
  `RangeDescription` supplies a complete text legend independent of color.
- Automation exposes read-only value/range providers; unusable samples have no
  numeric range provider. `Label` supplies the default accessible name.

`ValueColoring` uses the shared `GaugeValueColoring` flags. For API consistency,
`Arc` colors the **linear bar and marker**, `Readout` colors the number, and `All`
colors both. The active range's own brush wins over its severity brush.

## Appearance and motion

Modern, Industrial, and Classic support light/dark modes and runtime switching.
LinearGauge shares `TrackBrush`, `ValueBrush`, `NeedleBrush`, `TickBrush`,
`NormalRangeBrush`, `WarningRangeBrush`, `CriticalRangeBrush`, `StateBrush`,
and the instrument thickness, tick-length, and font-size properties with
RadialGauge through `InstrumentGaugeBase`. Local overrides survive theme changes.

The rounded fill ends exactly at the reading. A triangular pointer head and
short foreground hairline mark that endpoint without obscuring threshold bands.
`ShowNeedle` hides this pointer and uses a small colored end marker instead.
`ShowValue` hides the number and unit, not the status.
Both gauges also support bound, styled `ReadoutContent` beneath the value and
unit. See [additional readout content](radial-gauge.md#additional-readout-content)
for an example, template support, and accessibility guidance.

`IsAnimationEnabled`, `AnimationDuration`, and `AnimationEasing` interpolate
only the bar/pointer. Easing defaults to `EaseOut`; choose `Linear` for
constant speed. New samples retarget from the displayed position.
In moving-scale mode, the same interpolation translates the cached scale;
the pointer stays fixed. Changing movement, orientation, or pointer style snaps
the presentation to the current reading. Changing `IsCyclic` also snaps.
Raw text, quality, and range state update immediately. `ReducedMotion` snaps
in-flight motion. Static ticks, bands, and labels are cached independently of
reading updates.

Replace `Theme` with a native `ControlTheme` for a custom layout.
`Dialarium.Avalonia.Primitives.LinearGaugePresenter` draws the scale and value
layers from its `Gauge` property; place native text/readout content separately.
`GaugeValuePresenter` provides the same compact/overflow-aware number rendering
as RadialGauge. The default theme key is `Dialarium.ControlTheme.LinearGauge`;
the shared base key is `Dialarium.ControlTheme.LinearGauge.Base`.

## Gallery

Open **LinearGauge** in the offline gallery navigation or catalogue. The
playground shares eight industry look presets with the radial playground and
adds **Navigation heading**, **Vertical level**, **Vertical heading**,
**Airspeed tape**, **Battery charge**, **Tank depth**, and **Servo position**.
These demonstrate fixed-pointer tapes, reserve bands, and a reversed vertical
depth scale; they are illustrative, not certified instruments.
Click a rendered linear-instrument thumbnail to
apply its look; the active card and preview badge reflect the selection.
The badge scrolls to the responsive look grid, which also supports keyboard
selection. **Browse by industry** filters the cards without changing the current
instrument; choose **All looks** to see everything again. Categories common to
both gauges are retained when switching pages; unavailable categories reset to
All looks. The category sidebar becomes a horizontally scrollable strip on
compact windows.
Heading examples use three-digit bearings, a fine unbanded tape,
an accent-colored fixed pointer, and a live compass-direction badge in a framed
navigation panel. Their vertical thumbnails keep the tape and labels legible.
They start at 355 degrees; press **Step** three times to cross north to 001
degree, or **Play** for continuous looping. The copied gauge XAML includes their
tick formatting, spacing, and pointer styling.
**Scale / Cyclic / closed-loop scale** enables wrapping manually.
**Scale / Movement** switches movement modes and **Style / Pointer
style** selects the pointer shape. **Quick setup** edits the label, unit, scale,
and zones; **All properties** opens the Reading, Scale, and Style tabs that edit measurements,
orientation, direction, thresholds, and appearance. Reset restores the selected
look and clears local style overrides. The XAML card updates for the active
instrument and can be pasted into an Avalonia view.
The compact range legend beneath the preview shows each configured interval,
its severity, label, and actual band color; it updates with inspector edits and
disappears when there are no ranges.
Linear-only examples return to the Touring speed look when switching to RadialGauge.
