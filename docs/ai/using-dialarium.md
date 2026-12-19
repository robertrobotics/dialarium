# Using Dialarium: a reference for AI coding agents

This page is written for AI coding assistants (GitHub Copilot, Claude Code,
Cursor, Codex, and similar) that add Dialarium instruments to an Avalonia
application. It is a complete, copy-ready summary of the public API. For the
narrative documentation, see the [README](../../README.md) and
component docs for [RadialGauge](../components/radial-gauge.md),
[LinearGauge](../components/linear-gauge.md),
[DigitalDisplay](../components/digital-display.md), and
[StatusIndicator](../components/status-indicator.md).

## What Dialarium is

Dialarium is an MIT-licensed library of engineering instrument controls for
[Avalonia](https://avaloniaui.net/) 12 on .NET 10: dashboards, HMI and SCADA
screens, test benches, lab equipment, vehicle clusters, and robotics consoles.

| Control | Use it for |
| --- | --- |
| `RadialGauge` | A dial: pressure, speed, temperature, rpm, load. Default `Halo` presentation stays neutral until a warning or critical zone, and can show a motion trail, a 10 s prediction, a setpoint window, and a minute of history. |
| `LinearGauge` | A rail, bar or tape: tank level, battery charge, thrust, position, heading. Horizontal or vertical, moving pointer or moving scale, optionally cyclic (0–360°). Same trail, prediction, setpoint and history as the radial gauge. |
| `DigitalDisplay` | A precise number with unit and quality: coolant temperature, speed over ground, flow, rpm. `Panel` card with sparkline and prediction, frameless `Readout`, or one-row `Compact` for banks. No scale unless `ShowScale="True"`. |

| `StatusIndicator` | An equipment or process state: drive ready, pump tripped, fire loop fault, heater off, no data. `State` is `Unknown`, `Normal`, `Warning`, `Error`, or `Disabled`; each has its own lamp shape. `Dot` (lamp and label), `Badge` (pill), or `Tile` (dashboard card). |

Planned but **not yet available**: ConnectionStatus, NumericInput. Do not
generate code that uses them.

## Install and set up

The package is a preview and is not yet on NuGet. Reference the project
(`src/Dialarium.Avalonia/Dialarium.Avalonia.csproj`) or a locally packed
`Dialarium.Avalonia` package (`dotnet pack src/Dialarium.Avalonia -c Release -o artifacts/packages`).

Add the theme once, after the application's base theme:

```xml
<Application xmlns="https://github.com/avaloniaui"
             xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
             xmlns:themes="using:Dialarium.Avalonia.Themes">
  <Application.Styles>
    <FluentTheme />
    <themes:DialariumTheme Palette="Modern" />
  </Application.Styles>
</Application>
```

`Palette` is `Modern` (default), `Industrial`, `Classic`, or `Night`
(red-shifted, for dark-adapted eyes). Light and dark follow Avalonia's
`RequestedThemeVariant`. Without `DialariumTheme` the controls have no template
and render nothing.

In a view, declare the namespaces you use:

```xml
xmlns:controls="using:Dialarium.Avalonia.Controls"
xmlns:collections="using:Avalonia.Collections"
```

Measurement enums (`MeasurementQuality`, `ThresholdSeverity`, `ReadingState`)
live in `Dialarium.Measurements`.

## Recipes

Minimal gauge bound to a view model:

```xml
<controls:RadialGauge Label="Line pressure" Unit="kPa"
                      Minimum="0" Maximum="100"
                      Value="{Binding Pressure}" Quality="{Binding PressureQuality}" />
```

Warning and critical zones (ranges are absolute, in scale units):

```xml
<controls:RadialGauge Label="Discharge pressure" Unit="bar" Minimum="0" Maximum="16"
                      Value="{Binding Pressure}">
  <controls:RadialGauge.Ranges>
    <collections:AvaloniaList x:TypeArguments="controls:GaugeRange">
      <controls:GaugeRange From="0" To="10" Label="Normal" />
      <controls:GaugeRange From="10" To="13" Severity="Warning" Label="High" />
      <controls:GaugeRange From="13" To="16" Severity="Critical" Label="Trip" />
    </collections:AvaloniaList>
  </controls:RadialGauge.Ranges>
</controls:RadialGauge>
```

Setpoint control with history (process loops, temperature control):

```xml
<controls:RadialGauge Label="Reactor temperature" Unit="°C" Minimum="0" Maximum="200"
                      Value="{Binding Temperature}"
                      Setpoint="150" SetpointTolerance="5" IsSetpointAligned="True"
                      ShowHistory="True" />
```

Vertical tank level:

```xml
<controls:LinearGauge Label="Tank level" Unit="%" Orientation="Vertical"
                      Minimum="0" Maximum="100" Value="{Binding Level}" Height="300" />
```

Signed command with a centre line (thrusters, regen/drive power):

```xml
<controls:LinearGauge Label="Bow thruster" Unit="%" Minimum="-100" Maximum="100"
                      Origin="0" Setpoint="50" SetpointTolerance="5"
                      Value="{Binding Thrust}" />
```

Classic filled bar (battery, fuel) instead of the calm rail:

```xml
<controls:LinearGauge Label="Battery" Unit="%" ValueStyle="Bar"
                      Value="{Binding Charge}" />
```

Compass heading tape that wraps at 360°:

```xml
<controls:LinearGauge Label="Heading" Unit="°" Minimum="0" Maximum="360"
                      IsCyclic="True" MovementMode="MovingScale" FormatString="000"
                      Value="{Binding Heading}" />
```

Smooth pointer motion (off by default; numbers and state never animate):

```xml
<controls:RadialGauge Value="{Binding Speed}" IsAnimationEnabled="True"
                      AnimationDuration="0:0:0.4" AnimationEasing="EaseOut" />
```

Numeric readout with history and prediction (no scale: `Minimum`/`Maximum` are ignored):

```xml
<controls:DigitalDisplay Label="Coolant temperature" Unit="°C" FormatString="F1"
                         Value="{Binding Coolant}" Quality="{Binding CoolantQuality}" />
```

Readout with a scale strip, and a compact row for a dense bank:

```xml
<controls:DigitalDisplay Label="Line pressure" Unit="bar" FormatString="F2"
                         ShowScale="True" Minimum="0" Maximum="16" Setpoint="9"
                         Value="{Binding Pressure}" />
```

```xml
<controls:DigitalDisplay DisplayStyle="Compact" Label="Turbo speed" Unit="rpm"
                         FormatString="N0" OverflowBehavior="Scientific"
                         Value="{Binding Turbo}" />
```

From code:

```csharp
using Dialarium.Avalonia.Controls;
using Dialarium.Measurements;

var gauge = new RadialGauge
{
    Label = "Motor speed", Unit = "rpm", Minimum = 0, Maximum = 3000,
    Ranges = new Avalonia.Collections.AvaloniaList<GaugeRange>
    {
        new() { From = 2500, To = 2800, Severity = ThresholdSeverity.Warning },
        new() { From = 2800, To = 3000, Severity = ThresholdSeverity.Critical, Label = "Overspeed" },
    },
};
gauge.Value = 1450;                          // raw sample
gauge.Quality = MeasurementQuality.Stale;    // host decides freshness
gauge.Value = double.NaN;                    // missing reading
```

Status lamps, badges, and tiles. The host owns the state and the
acknowledgement (`RequiresAttention`); bind flags through the converter:

```xml
<controls:StatusIndicator Label="Drive ready" State="{Binding DriveState}" />
```

```xml
<controls:StatusIndicator Appearance="Tile" Label="Steering gear" State="Warning"
                          Detail="Hydraulic oil temperature high" RequiresAttention="True" />
```

```xml
<controls:StatusIndicator Appearance="Badge" Label="Autopilot" State="Disabled" StateText="Standby" />
```

```xml
<controls:StatusIndicator Label="Bilge pump 1"
                          State="{Binding IsRunning, Converter={x:Static controls:BooleanToStatusConverter.Default}}" />
```

## Rules that prevent most mistakes

- `Value` is the **raw** sample. It is never clamped; out-of-range readings
  show as below or above range. Use `double.NaN` for a missing reading. Infinity
  is invalid.
- The host owns time. Controls run **no timers**: push new `Value`s from your
  data source and set `Quality` (`Good`, `Uncertain`, `Bad`, `Stale`) yourself.
- The trail, rate, prediction, and history are built from the samples you push.
  They need a few seconds of changing readings before they appear. Call
  `RadialGauge.ClearHistory()` when switching to a different signal.
- `Ranges` takes an `IEnumerable<GaugeRange>`. Use an observable collection
  (`AvaloniaList<GaugeRange>` or `ObservableCollection<GaugeRange>`) if ranges
  change at runtime. Up to 256 ranges; overlaps resolve by severity, then by the
  last range.
- `Minimum` must differ from `Maximum`; both must be finite. A bad configuration
  is reported through `ConfigurationError` and shown on the control, not thrown.
- Colour is never the only signal: status text and shapes always accompany it.
  Prefer zones over custom brushes.
- Don't set `Background`, `BorderBrush`, or brushes unless the user asks. The
  theme supplies light and dark variants.
- StatusIndicator has no `Value`. Set `State`; use `StateText` for a domain word
  (`Running`, `Tripped`) rather than a different state. `Disabled` means the
  equipment is off; `IsEnabled="False"` does not change the state. Never map a
  missing flag to `Normal`: `BooleanToStatusConverter` maps null to `Unknown`.

## Property reference

Shared by both gauges (`GaugeBase`, `InstrumentGaugeBase`):

| Property | Type | Default | Notes |
| --- | --- | --- | --- |
| `Minimum`, `Maximum` | `double` | 0, 100 | Finite scale bounds. |
| `Value` | `double` | NaN | Raw reading; NaN = missing. |
| `Quality` | `MeasurementQuality` | Good | Host-supplied. |
| `Label`, `Unit` | `string?` | null | Label is also the accessible name. |
| `FormatString` | `string` | `F1` | .NET numeric format for the readout. |
| `Culture` | `CultureInfo?` | current | Display culture. |
| `MajorTickCount` | `int` | 6 | 2–101, including both ends. |
| `MinorTickCount` | `int` | 4 | 0–10 per major interval. |
| `ShowTickLabels` | `bool` | true | |
| `TickLabelFormat` | `string` | `G4` | Separate format for scale labels. |
| `Ranges` | `IEnumerable<GaugeRange>?` | null | `From`, `To`, `Severity`, `Label`, `Brush`. |
| `Strings` | `GaugeStrings` | `GaugeStrings.Default` | Localised status words (immutable record; use `with`). |
| `ShowNeedle`, `ShowValue` | `bool` | true | Pointer and number visibility. |
| `ValueColoring` | `GaugeValueColoring` | None | `None`, `Arc`, `Readout`, `All`: colour parts by the active zone. |
| `IsAnimationEnabled` | `bool` | false | |
| `AnimationDuration` | `TimeSpan` | 120 ms | 0–1 s. |
| `AnimationEasing` | `GaugeAnimationEasing` | EaseOut | `Linear`, `EaseOut`. |
| `ReadoutContent`, `ReadoutContentTemplate` | `object?`, `IDataTemplate?` | null | Extra noninteractive content under the number. |
| `TrackThickness`, `RangeThickness`, `MajorTickLength`, `MinorTickLength`, `TickThickness`, `NeedleThickness` | `double` | 5, 3, 8, 4, 1, 2 | DIPs. |
| `ValueFontSize`, `TickFontSize` | `double` | 36, 12 | |
| `TrackBrush`, `ValueBrush`, `NeedleBrush`, `TickBrush`, `NormalRangeBrush`, `WarningRangeBrush`, `CriticalRangeBrush`, `StateBrush` | `IBrush?` | theme | Leave unset to follow the theme. |
| `ShowTrail` / `TrailDuration` | `bool` / `TimeSpan` | true / 5 s | Fading trace of recent motion. |
| `ShowPrediction` / `PredictionHorizon` | `bool` / `TimeSpan` | true / 10 s | Ghost pointer (or trend vector on a moving tape) where the value is heading. |
| `Setpoint` / `SetpointTolerance` | `double` | NaN / 0 | Target and accepted window. |
| `ShowHistory` / `HistoryDuration` | `bool` / `TimeSpan` | false / 60 s | Sparkline, dwell ribbon, min and max. |
| `TimeProvider` | `TimeProvider` | System | Inject a clock for tests or replay. |

Read-only outputs you can bind to: `EffectiveValue`, `ReadingState`,
`ActiveRange`, `ConfigurationError`, `FormattedValue`, `StatusText`,
`RangeDescription`, `AlertBrush` (the active warning/critical zone brush, else
null), `RatePerSecond`, `PredictedValue`, `TrendText`, `HasTrend`,
`PredictionText`, `HasPrediction`, `DeviationText`, `HasSetpoint`, `AlertText`,
`AlertSeverity`, `HasAlert`. Call `ClearHistory()` after switching the source.

`RadialGauge` only:

| Property | Type | Default | Notes |
| --- | --- | --- | --- |
| `StartAngle` | `double` | 225 | Degrees; 0 = twelve o'clock, clockwise. |
| `SweepAngle` | `double` | 270 | Signed, nonzero, at most 360. |
| `ValueStyle` | `RadialGaugeValueStyle` | Halo | `Halo`, `Arc`, `Sector`. |
| `IsSetpointAligned` | `bool` | false | Rotates the dial so the setpoint is at twelve o'clock. |

`LinearGauge` only:

| Property | Type | Default | Notes |
| --- | --- | --- | --- |
| `Orientation` | `Orientation` | Horizontal | Vertical increases upward. |
| `IsDirectionReversed` | `bool` | false | Swap the ends. |
| `MovementMode` | `LinearGaugeMovementMode` | MovingPointer | Or `MovingScale` (fixed centre pointer). |
| `PointerStyle` | `LinearGaugePointerStyle` | Auto | `Auto`, `Triangle`, `Line`. |
| `IsCyclic` | `bool` | false | Wraps into [Minimum, Maximum), e.g. headings. |
| `ValueStyle` | `LinearGaugeValueStyle` | Rail | `Rail` (calm wedge pointer, colour only in alarm) or `Bar` (classic filled bar). |
| `Origin` | `double` | NaN | Bar grows from this value (e.g. 0 for signed thrust or regen/drive). |
| `IsSetpointAligned` | `bool` | false | Moving-pointer mode: centres the scale on the setpoint; bar grows from it. |

On LinearGauge, `ShowHistory` draws a zoomed trend plot (time across, value up) beside the track.

`DigitalDisplay` only:

| Property | Type | Default | Notes |
| --- | --- | --- | --- |
| `DisplayStyle` | `DigitalDisplayStyle` | Panel | `Panel`, `Readout` (frameless, centred), `Compact` (one row). |
| `ShowScale` | `bool` | false | Without it, `Minimum`/`Maximum` are ignored and readings are never out of range. |
| `ShowQuality` | `bool` | true | Marker word (UNCERTAIN, STALE, BAD) beside the number. |
| `OverflowBehavior` | `DigitalDisplayOverflow` | Indicator | `Scientific` shows `ScientificFormat` before the overflow marker. |
| `ScientificFormat` | `string` | `0.###E+0` | |
| `ShowHistory` | `bool` | **true** | The sparkline; gauges default to false. |

`ValueColoring="None"` (the default) keeps a display's number neutral until a
warning or critical range. Outputs: `QualityText`, `HasQualityMarker`,
`ScientificValue`. See [DigitalDisplay](../components/digital-display.md).

`StatusIndicator` (a `TemplatedControl`, not a gauge):

| Property | Type | Default | Notes |
| --- | --- | --- | --- |
| `State` | `StatusState` | Unknown | `Unknown`, `Normal`, `Warning`, `Error`, `Disabled`. |
| `Appearance` | `StatusIndicatorAppearance` | Dot | `Dot`, `Badge`, `Tile`. |
| `Label` | `string?` | null | Also the accessible name. |
| `ShowLabel` | `bool` | true | False: lamp only; text stays in tooltip and automation. |
| `StateText` | `string?` | null | Domain word replacing the localised state word. |
| `Detail` | `string?` | null | Second line on tiles; help text. |
| `RequiresAttention` | `bool` | false | Halo for unacknowledged alarms; the host sets and clears it. |
| `IndicatorSize` | `double` | theme: 14 / 12 / 26 | Lamp diameter, 4–256. |
| `NormalBrush`, `WarningBrush`, `ErrorBrush`, `DisabledBrush`, `UnknownBrush` | `IBrush?` | theme | Point `NormalBrush` at `Dialarium.Text.Secondary` for ISA-101 calm normal. |
| `Strings` | `StatusStrings?` | default | Localised words (record; use `with`). |
| `IsAnimationEnabled` | `bool` | false | Travelling ring outside the halo; off under reduced motion. |

Outputs: `EffectiveState` (Unknown for invalid input), `EffectiveBrush`,
`EffectiveStateText`, `Caption`, `HasLabel`, `HasDetail`, `Description`.
`BooleanToStatusConverter` has `TrueState` (Normal), `FalseState` (Disabled),
`NullState` (Unknown) and a shared `Default` instance. See
[StatusIndicator](../components/status-indicator.md).

## Theme resources

Override these in `Application.Resources` or any parent's resources:
`Dialarium.Motion.Reduced` (`bool`), `Dialarium.Motion.Duration` (`TimeSpan`),
spacing `Dialarium.Space.1`–`Dialarium.Space.8`, and type sizes
`Dialarium.FontSize.Caption`, `.Body`, `.Section`, `.Heading`, `.Measurement`.
See [themes](../themes.md) for the full list.
