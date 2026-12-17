# RadialGauge (preview)

An Avalonia-native, read-only instrument for bound numeric telemetry. Include
`DialariumTheme` after your application's base theme (see
[getting started](../getting-started.md)).

```xml
<controls:RadialGauge
    xmlns:controls="using:Dialarium.Avalonia.Controls"
    Label="Line pressure" Minimum="0" Maximum="100"
    Value="{Binding Pressure}" Unit="kPa"
    Width="320" Height="340" />
```

Threshold ranges, with the value arc and readout taking the active range's
color (declare the `controls` and `collections` prefixes on the root element;
Avalonia XAML does not accept nested `xmlns` declarations):

```xml
<controls:RadialGauge Label="Discharge pressure" Unit="bar"
                      Minimum="0" Maximum="16" Value="{Binding Pressure}"
                      ValueColoring="All">
    <controls:RadialGauge.Ranges>
        <collections:AvaloniaList x:TypeArguments="controls:GaugeRange">
            <controls:GaugeRange From="0" To="10" Label="Normal" />
            <controls:GaugeRange From="10" To="13" Severity="Warning" Label="High" />
            <controls:GaugeRange From="13" To="16" Severity="Critical" Label="Trip" />
        </collections:AvaloniaList>
    </controls:RadialGauge.Ranges>
</controls:RadialGauge>
```

The gallery's RadialGauge page writes this XAML live for the current look and
every inspector edit, ready to copy.

## Readings and configuration

- `Value` is raw, one-way-bound telemetry, never written back or coerced.
  `EffectiveValue` clamps finite readings to the scale for drawing only.
- Defaults: minimum 0, maximum 100, missing (`NaN`) value, `F1` format,
  six major ticks and four minor ticks per interval.
- `NaN` means missing; infinity is invalid. The visible text and automation
  preserve over/under-range readings instead of presenting a clamped number.
- `Quality` is independent of thresholds. Uncertain and Stale retain the
  reading with explicit text; Bad suppresses the dynamic pointer/fill.
- Bounds must be finite and increasing. Invalid bound configuration is
  reported through `ConfigurationError`, status text, and suppressed scale
  graphics; bounds are never silently reordered. Direct assignment validators
  reject invalid individual values. Bound target values are also checked in
  control behavior because binding updates can bypass property validators.
- Numeric format strings are limited to 128 characters and standard numeric
  precision to 99. `Culture` defaults to the current culture. Invalid formats
  produce an explicit configuration error rather than throwing during render.
- `GaugeRange` intervals are `[From, To)`, except the scale's exact maximum
  is included when `To == Maximum`. Highest severity wins overlaps; later
  entries win ties. Threshold evaluation uses the raw value.
- Up to 256 ranges are supported. Observable collection and item changes are
  tracked while attached; reattachment refreshes detached changes.

## Halo: the default presentation

![Halo in every palette: normal, rising into warning, critical, setpoint deviation, and history](../images/radial-halo-states.png)

`ValueStyle` defaults to `Halo`, a presentation designed around how operators
actually read instruments. Each element maps to established human-factors
guidance:

| Element | What it does | Why |
| --- | --- | --- |
| Calm by default | Track, pointer and number stay neutral while the reading is normal. The normal range is a faint operating corridor, not a colored band. | High-performance HMI practice (ISA-101) and the "dark cockpit" philosophy: if color is everywhere, color means nothing. Reserving it for abnormal states makes it pre-attentive. |
| Proximity-weighted zones | Warning and critical zones are drawn at 30% strength and brighten as the reading approaches within 15% of the span. | Draws attention before a limit is crossed, without permanent clutter. |
| Alarm salience | In a warning or critical range the notch, the number, an outer halo ring and a badge take the severity color. | Peripheral detection: a colored ring is visible from the edge of vision across a console. |
| Redundant coding | Badges pair color with shape (triangle for warning, octagon for critical) and a word; critical zones are segmented as well as colored. | Readable with any color-vision deficiency and in monochrome; required by marine and process alarm guidance. |
| Motion trail | A fading arc shows where the reading was `TrailDuration` (5 s) ago. | Shows direction and speed at a glance, which a single number cannot. |
| Prediction ghost pointer | An outlined copy of the pointer, captioned "10s" on larger dials, marks `PredictedValue`, a least-squares extrapolation `PredictionHorizon` (10 s) ahead. The readout spells it out as `PredictionText`, such as "→ 44.7 in 10 s". It appears only when the predicted move is large enough to see. | Supports Endsley's level-3 situation awareness (projection), so operators act before a threshold, not after. The outline reads as "the pointer, soon" and the text removes any guesswork. |
| Trend text | `TrendText`, such as "▲ +1.8/s", sits next to the unit. | Rate of change as a number, independent of color. |

The trail, rate, prediction and history are **sample-driven**: every change of
`Value` is timestamped with `TimeProvider` (the system clock by default; set
your own for replay or tests). The control still never runs timers, so if the
source stops sending, the trail stays where the last sample left it.
`ClearHistory()` restarts them, for example after switching the bound source.
The insight properties are defined on `InstrumentGaugeBase` and work the same
on [LinearGauge](linear-gauge.md#rail-the-default-presentation). The alert
badge's fill is the bindable `AlertBrush`, the active warning or critical zone brush.
Bad-quality and non-finite samples are not recorded.

```xml
<controls:RadialGauge Label="Line pressure" Unit="bar" Value="{Binding Pressure}"
    ShowTrail="True" TrailDuration="0:0:5"
    ShowPrediction="True" PredictionHorizon="0:0:10" />
```

Set `ValueStyle="Arc"` or `"Sector"` for the previous presentations; they keep
the classic `ValueColoring` behavior. Halo ignores `ValueColoring`: it is
always neutral when normal and severity-colored when not.

### Setpoint and deviation mode

`Setpoint` (NaN by default) and `SetpointTolerance` add a target index outside
the track and a tolerance window on it; `DeviationText` reports the signed
error, such as "+12.0 °C vs SP 150". In Halo, the arc grows from the setpoint to
the reading, so the arc *is* the error.

`IsSetpointAligned="True"` rotates the dial so the setpoint sits at twelve
o'clock. In a bank of aligned gauges, every on-target pointer points straight
up and the one that deviates is found without reading a single number. This is
the engine-cluster technique from aircraft and ship consoles, made automatic.

![A bank of eight setpoint-aligned gauges with one deviation](../images/radial-halo-setpoint-bank.png)

```xml
<controls:RadialGauge Label="Reactor temperature" Unit="°C" Minimum="0" Maximum="200"
    Value="{Binding Temperature}" Setpoint="150" SetpointTolerance="5" IsSetpointAligned="True" />
```

### History mode

`ShowHistory="True"` adds three kinds of memory over `HistoryDuration` (60 s):

- a sparkline in the empty gap under an open dial (dials whose gap is at the
  bottom; full circles skip it), with dashed threshold lines; the readout moves
  up so it never covers the sparkline,
- a dwell ribbon inside the track whose depth shows where the reading has spent
  its time, so stable and hunting processes look different,
- dashed markers at the minimum and maximum within the window.

At most 4,096 samples are kept; a clock that steps backwards restarts history.

### Night palette

`DialariumPalette.Night` is a red-shifted palette on near-black surfaces for
bridges, flight decks and control rooms at night. It looks the same in light
and dark variants so it never flashes bright, and severity stays readable by
luminance, shape and text.

## Appearance and pointer

`StartAngle` defaults to 225 degrees, clockwise from twelve o'clock.
`SweepAngle` defaults to 270 degrees; negative sweeps run counterclockwise.
Sweeps must be finite, nonzero, and at most 360 degrees in magnitude;
fractional sweeps and full circles work in either direction. A full circle
omits the duplicate terminal tick/label at the shared minimum/maximum position.
`ShowNeedle`, `ShowValue`, `ShowTickLabels`, unit,
typography, brushes, and dimensions are independently configurable.

`ValueStyle` defaults to `Halo` (above). `Arc` draws a filled arc along the
track. Set it to `Sector` for an annular fill beneath
the scale ticks and labels; the center stays clear and the endpoint marker is
omitted. The sector uses `EffectiveValueBrush`, follows the same signed sweep,
quality rules, and optional animation as the arc, and works independently of
`ShowNeedle`.

```xml
<controls:RadialGauge Label="Road speed" Unit="mph" Minimum="0" Maximum="160"
    Value="{Binding Speed}" FormatString="F0" ValueStyle="Sector" />
```

The needle is a **constant-length peripheral pointer**, not a full line hidden
behind a rectangular value label. Both endpoints rotate about the same center.
Its visible length does not change with orientation or the center readout's
width. The value layer sits above the native readout so backgrounds cannot
accidentally shorten it. Resizing or changing configured dimensions can
intentionally change its length.

Modern, Industrial, Classic, and Night have separate native templates with shared
behavior and light/dark variants. Smaller controls simplify ticks and omit
colliding labels. Below a 128-DIP dial face, minor ticks and tick labels are
suppressed. Long numbers fit down to the default minimum readable size, then
show an explicit overflow marker; the full formatted value remains available.

`IsAnimationEnabled` defaults to false. Optional Avalonia transitions affect
only the visual pointer/fill, not the current text or logical state.
`AnimationDuration` accepts zero to one second and defaults to 120 ms.
`AnimationEasing` defaults to `EaseOut`, a cubic curve that slows as it
approaches the target; set it to `Linear` for constant speed. It affects both
the pointer and the value arc. Changing it applies to the next reading
transition and does not interrupt the current one.
Enabling animation alone does not move a stationary reading: change `Value`
to see interpolation. New samples retarget the running transition from its
current visual position instead of being overwritten by an older target.
`ReducedMotion`, zero duration, and disabling animation snap to the current
reading. Invalid/missing/unusable data snaps immediately. Changing scale
geometry also snaps; changing pointer colors does not interrupt motion.

```xml
<controls:RadialGauge Value="{Binding Pressure}"
    StartAngle="30" SweepAngle="-155.5"
    IsAnimationEnabled="True" AnimationDuration="0:0:0.4" AnimationEasing="EaseOut" />
```

Update bound values on the owning UI thread; controls do not own simulation
timers, dispatch background work, or integrate communication protocols.

## Customization and accessibility

### Additional readout content

Both gauges accept optional `ReadoutContent` below the number and unit. Set a
string, bind a value and supply `ReadoutContentTemplate`, or place Avalonia
controls there for fully styled, bound text:

```xml
<controls:RadialGauge Label="Pressure" Unit="bar" Value="{Binding Pressure}"
                      AutomationProperties.HelpText="{Binding TargetSummary}">
    <controls:RadialGauge.ReadoutContent>
        <StackPanel Spacing="2">
            <TextBlock Text="{Binding TargetSummary}" FontSize="11" TextAlignment="Center" />
            <TextBlock Text="{Binding EquipmentName}" FontSize="10" TextAlignment="Center" />
        </StackPanel>
    </controls:RadialGauge.ReadoutContent>
</controls:RadialGauge>
```

Content inherits the gauge's data context. For a data object, define an Avalonia
`IDataTemplate` in `ReadoutContentTemplate`; its data context is that object.
The default readout and status remain intact. `ShowValue="False"` hides the
additional content together with the value and unit. Content is noninteractive;
keep it compact and give the gauge enough space, particularly on radial dials.
The built-in gallery lets you try and export a plain-text note on the Style tab.

String content is included in the gauge's automation help text. Custom controls
and data templates are not exposed as separate automation children: provide an
equivalent `AutomationProperties.HelpText` for their important information.
This API uses Avalonia XAML; native WPF controls are not currently shipped.

Override styled brushes (`ValueBrush`, `NeedleBrush`, `TickBrush`, range/state
brushes), native font/background/border/padding properties, or the
`Dialarium.Instrument.*` resources. Local property values survive theme changes.
Set `Strings` to a `GaugeStrings` record for localized state/configuration
messages, or replace `Dialarium.Gauge.Strings` at the desired resource scope.

`ValueColoring` (`None` by default, `Arc`, `Readout`, or `All`) makes the
value arc/marker or sector and/or the readout text follow the active range's color: the
range's own `Brush`, otherwise its severity brush. Outside every range, and for
missing or Bad readings, they fall back to `ValueBrush` and `Foreground`.
The resolved colors are exposed as read-only `EffectiveValueBrush` and
`EffectiveReadoutBrush` for replacement templates. Severity remains conveyed by
text and the legend, never by color alone.

A replacement `ControlTheme` can use `RadialGaugePresenter` with `Gauge` bound
to the templated parent and native center content in `Readout`.
`GaugeValuePresenter` provides fitted, non-truncated numeric text with explicit
overflow handling. No private renderer knowledge is required for brush,
typography, dimension, or range customization.

The read-only automation peer exposes the label, full formatted reading,
quality/status, and range legend. A numeric range provider is offered only
when the reading is usable. State text never relies on color alone.
Native screen-reader and Windows/Linux desktop sign-off are still pending;
headless render tests do not establish OS accessibility conformance.

## Gallery playground

The playground opens on the **Halo insight** look (setpoint window, trail, prediction and history) with a replayed minute of readings, so every cue is visible before you press **Play**.

The playground exposes all Dialarium-specific writable gauge properties
(not Avalonia's entire inherited control API):

- **Reading:** scenarios, raw value, quality, and both scale bounds.
- **Appearance:** numeric sweep magnitude and direction, start angle, major
  ticks, unit, freely editable number format, halo/arc/sector presentation, display options, animation
  duration, and easing.
- **Insight:** motion trail, prediction chevron, history, and setpoint
  alignment. The Robotics "Night shift", Industrial "Setpoint control",
  and Energy "Trend watch" looks show each mode; press **Play** to see the trail
  and prediction move.
- **Labels & ticks:** label, minor ticks, tick-label visibility/format,
  culture selection, and status-message presets (`Strings`).
- **Threshold ranges:** add/remove intervals; edit endpoints, label,
  severity, and optional brush. The compact preview legend follows these edits,
  showing the configured bounds and actual band colors; it hides when empty.
- **Dimensions & typography:** all eight gauge-specific dimension/font sizes.
- **Colors:** all eight gauge-specific brushes, using named colors or
  `#AARRGGBB`. Invalid input shows validation feedback and preserves the last
  valid brush. Empty range colors use their severity color; empty gauge
  stroke colors hide the stroke.

Manual value editing pauses the local signal and switches to Custom.
Use **Browse by industry** beside the look cards to filter presets without
changing the current instrument. The category switch supports keyboard use,
and adapts to compact windows.
The Automotive category includes radial-only Touring speed and Sport tachometer
examples. Both use the Halo with a transparent face, scale labels, and a large
reading: Touring speed carries a 70 mph limit setpoint with Over limit and
Excess speed zones, and Sport tachometer has a Shift zone before its redline.
Their scale labels adapt to the gallery's light and dark appearance.
These are illustrative displays, not certified vehicle instruments.
The title bar's switch toggles light and dark mode with the mouse or keyboard.
The numeric editor preserves out-of-range readings; the finite slider's
clamped thumb position never writes back into those readings. Scenarios
use the edited bounds/ranges; selecting Custom preserves the current value.
**Actual reading** shows the raw value, including explicit missing/invalid states.

**Smooth** turns interpolation on or off; pick a scenario in the transport to
see the pointer glide. The gallery starts with animation enabled and a visible
400 ms duration, unlike the library's opt-in default. **Play** drives a deterministic, scale-relative
signal at 20 Hz; redundant editor round trips do not pause it. Library controls
still own no timers.

The inspector opens on **Quick setup** (name, scale, zones, and what the dial
shows); **All properties** switches to the complete tabs. It scrolls independently so advanced edits keep the instrument
in view. **Reset** pauses playback, restores ranges and every editor override,
and clears local appearance overrides so theme defaults work again; it does
not change the application-wide reduced-motion preference.

The gallery has its own restrained violet/slate design tokens. Changing the
control family changes the instruments, not the studio's layout or identity.
At narrow widths, navigation collapses, the editor stacks below the preview,
and theme comparisons become a vertical list.
