# DigitalDisplay

`Dialarium.Avalonia.Controls.DigitalDisplay` is a read-only numeric readout: a
precise number with its unit, its quality, and the context an operator needs to
trust it. Configure [DialariumTheme](../getting-started.md) and declare
`xmlns:controls="using:Dialarium.Avalonia.Controls"` on your view.

```xml
<controls:DigitalDisplay Label="Coolant temperature" Unit="°C" FormatString="F1"
                         Value="{Binding Coolant}" Quality="{Binding CoolantQuality}" />
```

![Panels, compact rows, and readouts in the Modern dark palette: normal, warning, stale, bad, scale strip, and scientific fallback](../images/digital-display-modern-dark.png)

## What makes it a good readout

DigitalDisplay shares the gauges' telemetry semantics (raw values, host-supplied
quality, ranges, status text) and applies the same human-factors rules
(ISA-101 high-performance HMI, maritime and automotive display guidance) to a
number:

| Element | What it does | Why |
| --- | --- | --- |
| Stable digits | The number uses tabular figures (`tnum`), so every digit has the same width and a changing reading does not jitter. The unit sits on the number's baseline. | A number that dances is hard to read; units belong to the quantity, not under it. |
| Calm by default | The number is neutral while readings are normal and takes the severity colour only in a warning or critical range, together with an alert badge (shape and word) and a ring around the panel. | Colour is kept for abnormal states, so it stands out pre-attentively. Colour is never the only cue. |
| Quality beside the number | Uncertain, stale, and bad readings get a marker word next to the number. A stale number keeps its value but dims; a bad number is struck through and dimmed; a missing number shows `--`, never zero. | The quality is where the eye already is, not only in the status line. |
| Sparkline | Recent history (`HistoryDuration`, 60 s) zoomed to the recorded values, with warning and critical limits and the setpoint as reference lines. | A number alone hides direction and stability. |
| Prediction | Right of a dotted "now" line, a dashed projection shows where the reading will be in `PredictionHorizon` (10 s); `PredictionText` spells it out. A projection that leaves the view ends in a chevron at the edge instead of flattening the trace. Stale readings are never projected. | Act before a threshold, not after. |
| Trend | `TrendText` such as `▲ +0.5/s`. A rate that would take more than two seconds to change the last displayed digit reads as steady (`■`). | The trend is judged in the units the operator sees. |
| No truncation | The number shrinks to fit, down to `MinimumFontSize` of the value presenter (14 DIPs, 12 in compact rows), then shows `ScientificValue` if `OverflowBehavior="Scientific"`, then the localised overflow marker. The full number stays in the tooltip and the accessible value. | A cut-off number is a wrong number. |

The number itself never animates or rolls: a readout shows the sample the host
supplied.

## Compositions

`DisplayStyle` selects one of three compositions. They share part names, so a
palette theme or your own styles can restyle all three at once.

| `DisplayStyle` | Use it for | Contents |
| --- | --- | --- |
| `Panel` (default) | Dashboards, bridge and process panels | Label and alert badge; large number, unit, quality marker and trend; sparkline with prediction; optional scale strip; setpoint deviation and prediction text; status line. |
| `Readout` | Inside a cluster or another surface | Frameless and centred: label, number and unit, quality marker or badge with trend, optional scale strip, status line. |
| `Compact` | Dense banks and tables (engine rooms, cell monitors, alarm lists) | One row: label, a 64-DIP micro sparkline, the right-aligned number and unit, and the alert badge or quality marker. The status is in the tooltip and the accessible item status. The number is laid out first, so the label trims before any digit is lost. |

```xml
<controls:DigitalDisplay DisplayStyle="Compact" Label="Turbo speed" Unit="rpm"
                         FormatString="N0" OverflowBehavior="Scientific"
                         Value="{Binding Turbo}" />

<controls:DigitalDisplay DisplayStyle="Readout" Label="Engine speed" Unit="rpm"
                         FormatString="F0" ValueFontSize="48" Value="{Binding EngineSpeed}" />
```

## Scale or no scale

A display has **no scale by default**. `Minimum` and `Maximum` are ignored, the
reading is never below or above range, `EffectiveValue` is the unclamped
reading, and only `Ranges` classify it. Assistive technology reads the control
as text.

Set `ShowScale="True"` to give the number a position on the whole range. A
scale strip appears with the threshold bands, a setpoint caret, the motion
trail, and a position marker (hollow when the reading is outside the scale).
Readings outside `Minimum`–`Maximum` then report below or above range, and
assistive technology receives a range value.

```xml
<controls:DigitalDisplay Label="Line pressure" Unit="bar" FormatString="F2"
                         ShowScale="True" Minimum="0" Maximum="16" Setpoint="9"
                         Value="{Binding Pressure}" />
```

## Measurements and ranges

The measurement contract is the gauges' contract: `Value` is raw and never
rounded or clamped, `NaN` is missing, infinity is invalid, and the host sets
`Quality`. `Ranges` take `GaugeRange` items with `From`, `To`, `Severity`, and
`Label`; overlaps resolve by severity, then by the later range. Without a scale
a range is lower-inclusive and upper-exclusive everywhere.

`ValueColoring` defaults to `None`, which on a display means calm colouring:
neutral until a warning or critical range. Set `ValueColoring="Readout"` to
colour the number by every range, including normal ones.

`ShowQuality="False"` hides the marker beside the number; the status line still
reports the quality. Marker words come from `GaugeStrings.UncertainBadge`,
`StaleBadge`, and `BadBadge`, shown in upper case.

## Formatting and overflow

`FormatString` (default `F1`) and `Culture` format the number. The smallest
step the format can show, such as 0.1 for `F1` or 0.001 for `P1`, is the
display resolution: the trend is steady below half a step per second, and a
prediction is shown only when it would change the displayed number.

| Property | Default | Notes |
| --- | --- | --- |
| `OverflowBehavior` | `Indicator` | `Indicator` shows `GaugeStrings.Overflow`; `Scientific` first tries `ScientificValue`. |
| `ScientificFormat` | `0.###E+0` | Any valid .NET numeric format; an invalid one is a visible configuration error. |

## Properties

DigitalDisplay derives from `InstrumentGaugeBase`, so it has the gauges' label,
unit, quality, ranges, brushes, setpoint, trail, prediction, and history
properties. Differences and additions:

| Property | Type | Default | Notes |
| --- | --- | --- | --- |
| `DisplayStyle` | `DigitalDisplayStyle` | `Panel` | `Panel`, `Readout`, `Compact`. |
| `ShowScale` | `bool` | false | Uses `Minimum` and `Maximum` as a scale. |
| `ShowQuality` | `bool` | true | Quality marker beside the number. |
| `OverflowBehavior` | `DigitalDisplayOverflow` | `Indicator` | |
| `ScientificFormat` | `string` | `0.###E+0` | |
| `ShowHistory` | `bool` | **true** | The sparkline. Gauges default to false. |
| `ValueFontSize` | `double` | theme (40, Industrial 34) | Panel and Readout number size; compact rows use 22. |

Read-only outputs: `QualityText`, `HasQualityMarker`, `ScientificValue`, plus
every gauge output (`FormattedValue`, `StatusText`, `TrendText`,
`PredictionText`, `DeviationText`, `AlertText`, `AlertBrush`, and so on).

On a display, `ShowNeedle` shows the scale strip's marker, `TrackThickness`
and `RangeThickness` size the strip, and `ShowTickLabels` labels its ends. The
tick counts and lengths, `NeedleThickness`, and the animation properties have no
visible effect.

## Templates and primitives

The control is lookless. Theme key: `Dialarium.ControlTheme.DigitalDisplay`,
based on `Dialarium.ControlTheme.DigitalDisplay.Base`. Pseudo-classes:
`:panel`, `:readout`, `:compact`, `:scale`, `:quality-marker`, and the gauges'
`:missing`, `:invalid`, `:out-of-range`, `:uncertain`, `:stale`, `:bad`,
`:warning`, `:critical`.

Replacement templates can use these public primitives:

- `DigitalDisplayPresenter` draws the sparkline and scale strip. Set
  `Display` to the templated parent. `ShowSparkline`, `ShowScaleStrip`,
  `ShowDetails` (extreme labels, prediction, strip end labels), and
  `SparklineHeight` (default 44) tune it.
- `GaugeBaselinePanel` lays out children on a shared text baseline; its first
  child takes the width the others leave, so a value presenter placed first
  shrinks instead of pushing its unit away.
- `GaugeValuePresenter` gains `FallbackText`, `MinimumFontSize`, and
  `IsOverflowing`, and honours `FontFeatures` when it measures.

![The same compositions in the Industrial light palette](../images/digital-display-industrial-light.png)

## Gallery

The gallery's **DigitalDisplay** page plays a live engine-room console in
Steady, Drifting, and Alarm scenarios, shows every quality and capacity state,
and has copy-ready XAML for all compositions. Its **Playground** puts one live
display next to an editor for every feature (composition, quality, limits,
setpoint, scale, format, size, colouring, overflow, history, and prediction)
and writes the XAML that reproduces the current configuration.
