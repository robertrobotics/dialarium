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

## Appearance and pointer

`StartAngle` defaults to 225 degrees, clockwise from twelve o'clock.
`SweepAngle` defaults to 270 degrees; negative sweeps run counterclockwise.
Sweeps must be finite, nonzero, and at most 360 degrees in magnitude;
fractional sweeps and full circles work in either direction. A full circle
omits the duplicate terminal tick/label at the shared minimum/maximum position.
`ShowNeedle`, `ShowValue`, `ShowTickLabels`, unit,
typography, brushes, and dimensions are independently configurable.

The needle is a **constant-length peripheral pointer**, not a full line hidden
behind a rectangular value label. Both endpoints rotate about the same center.
Its visible length does not change with orientation or the center readout's
width. The value layer sits above the native readout so backgrounds cannot
accidentally shorten it. Resizing or changing configured dimensions can
intentionally change its length.

Modern, Industrial, and Classic have separate native templates with shared
behavior and light/dark variants. Smaller controls simplify ticks and omit
colliding labels. Below a 128-DIP dial face, minor ticks and tick labels are
suppressed. Long numbers fit down to the default minimum readable size, then
show an explicit overflow marker; the full formatted value remains available.

`IsAnimationEnabled` defaults to false. Optional Avalonia transitions affect
only the visual pointer/fill, not the current text or logical state.
`AnimationDuration` accepts zero to one second and defaults to 120 ms.
`AnimationEasing` is `Linear` by default; set it to `EaseOut` for a cubic
curve that slows as it approaches the target. It affects both the pointer and
the value arc. Changing it applies to the next reading transition and does
not interrupt the current one.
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

Override styled brushes (`ValueBrush`, `NeedleBrush`, `TickBrush`, range/state
brushes), native font/background/border/padding properties, or the
`Dialarium.Instrument.*` resources. Local property values survive theme changes.
Set `Strings` to a `GaugeStrings` record for localized state/configuration
messages, or replace `Dialarium.Gauge.Strings` at the desired resource scope.

`ValueColoring` (`None` by default, `Arc`, `Readout`, or `All`) makes the
value arc/marker and/or the readout text follow the active range's color: the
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

The playground exposes all Dialarium-specific writable gauge properties
(not Avalonia's entire inherited control API):

- **Reading:** scenarios, raw value, quality, and both scale bounds.
- **Appearance:** numeric sweep magnitude and direction, start angle, major
  ticks, unit, freely editable number format, display options, animation
  duration, easing, and reduced motion.
- **Labels & ticks:** label, minor ticks, tick-label visibility/format,
  culture selection, and status-message presets (`Strings`).
- **Threshold ranges:** add/remove intervals; edit endpoints, label,
  severity, and optional brush. The preview legend follows these edits.
- **Dimensions & typography:** all eight gauge-specific dimension/font sizes.
- **Colors:** all eight gauge-specific brushes, using named colors or
  `#AARRGGBB`. Invalid input shows validation feedback and preserves the last
  valid brush. Empty range colors use their severity color; empty gauge
  stroke colors hide the stroke.

Manual value editing pauses the local signal and switches to Custom.
The numeric editor preserves out-of-range readings; the finite slider's
clamped thumb position never writes back into those readings. Scenarios
use the edited bounds/ranges; selecting Custom preserves the current value.
**Actual reading** shows the raw value, including explicit missing/invalid states.

**Preview motion** enables interpolation and alternates between large value
steps. The gallery starts with animation enabled and a visible 400 ms
duration, unlike the library's opt-in default. Reduced motion takes precedence
and disables this preview action. **Play** drives a deterministic, scale-relative
signal at 20 Hz; redundant editor round trips do not pause it. Library controls
still own no timers.

The inspector scrolls independently so advanced edits keep the instrument
in view. **Reset** pauses playback, restores ranges and every editor override,
and clears local appearance overrides so theme defaults work again; it does
not change the application-wide reduced-motion preference.

The gallery has its own restrained violet/slate design tokens. Changing the
control family changes the instruments, not the studio's layout or identity.
At narrow widths, navigation collapses, the editor stacks below the preview,
and theme comparisons become a vertical list.
