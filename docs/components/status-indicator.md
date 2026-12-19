# StatusIndicator

`Dialarium.Avalonia.Controls.StatusIndicator` reports the state of a piece of
equipment or a process: a drive that is ready, a pump that tripped, a fire loop
in fault, a heater that is switched off, a door interlock nobody has heard from.
Configure [DialariumTheme](../getting-started.md) and declare
`xmlns:controls="using:Dialarium.Avalonia.Controls"` on your view.

```xml
<controls:StatusIndicator Label="Drive ready" State="{Binding DriveState}" />
```

![Tiles, lamps, sizes, and badges for a water treatment plant in the Modern dark palette: running, unacknowledged warning and fault, acknowledged trip, off, and unknown](../images/status-indicator-modern-dark.png)

## What makes it a good status lamp

| Element | What it does | Why |
| --- | --- | --- |
| A shape per state | Normal is a lit circle with a check, Warning a lit triangle with an exclamation mark, Error a lit octagon with a cross, Disabled an unlit ring with a slash, Unknown an unlit dashed ring with a question mark. Below 10 DIPs the marks are dropped and the outline alone carries the state. | The state reads in grayscale, with colour-vision deficiency, and in the single-hue Night palette. Colour is never the only cue. |
| Lit and unlit | Running, warning, and error lamps are filled (and, in Modern, softly glowing). Off and unknown lamps are rings, and an off indicator's label is quieter. | Equipment that is off should not compete with equipment that is running or failing. |
| Words | Every state has a localised word (`Strings`), and `StateText` replaces it with a domain word such as `Running`, `Tripped`, or `Standby` without changing the state. | Operators read the plant's vocabulary, not the library's. |
| Attention halo | `RequiresAttention` draws a ring around the lamp (or around a badge's pill) and adds "Needs attention" to the description. The host decides when it is set and cleared, for example while an alarm is unacknowledged. | The difference between "something is wrong" and "something is wrong and nobody has seen it yet" is the one an operator acts on. |
| Never blinks | The lamp itself never flashes. With `IsAnimationEnabled="True"`, a soft ring travels outward from the halo; reduced motion turns it off. Room for the halo is always reserved, so attention never moves the layout. | Flashing critical states are hard to read and can be hazardous; a steady lamp with a moving ring draws the eye without hiding the state. |
| Honest under bad input | A state that is undefined, or a binding that delivers an invalid value, shows the Unknown lamp and the word "Invalid configuration", never the previous state. A missing flag through `BooleanToStatusConverter` is Unknown, never Normal. | A stale "healthy" lamp is worse than no lamp. |

`IsEnabled="False"` is interaction state, not equipment state: a disabled
control keeps reporting its `State`. Use `State="Disabled"` for equipment that
is switched off.

## Appearances

`Appearance` selects one of three compositions. They share part names, so a
palette theme or your own styles can restyle all three at once.

| `Appearance` | Use it for | Contents |
| --- | --- | --- |
| `Dot` (default) | Lamp columns, legends, status bars | The lamp and the label. Without a label, the state word. With `ShowLabel="False"`, the lamp alone; the label, state, and detail stay in the tooltip and the accessible description. |
| `Badge` | Tables, headers, link strips | The label, then a tinted pill with a small lamp and the state word. Attention rings the pill. |
| `Tile` | Dashboards and overview pages | A card with a large lamp, the label, an optional `Detail` line, and the state word on the right. Warnings and errors ring the whole tile in their colour; normal, off, and unknown tiles stay calm. |

```xml
<controls:StatusIndicator Appearance="Tile" Label="Chlorine dosing"
                          State="{Binding DosingState}" Detail="{Binding DosingDetail}"
                          RequiresAttention="{Binding DosingUnacknowledged}" />

<controls:StatusIndicator Appearance="Badge" Label="Remote access" State="Disabled" StateText="Locked" />

<controls:StatusIndicator State="{Binding PumpState}" ShowLabel="False" IndicatorSize="10" />
```

Themes pick a lamp size per appearance: 14 DIPs for dots, 12 inside badges, and
26 on tiles. `IndicatorSize` set on the control (4 to 256) wins.

## Driving it from a flag

A boolean becomes a state through `BooleanToStatusConverter`, whose mappings are
explicit. The defaults are `TrueState="Normal"`, `FalseState="Disabled"`, and
`NullState="Unknown"`; a `null` flag, or any value that is not a `bool`, maps to
`NullState`. Do not add a second `IsActive`-style input next to `State`.

```xml
<UserControl.Resources>
  <controls:BooleanToStatusConverter x:Key="TripToStatus" TrueState="Error" FalseState="Normal" />
</UserControl.Resources>

<controls:StatusIndicator Label="Breaker 4"
                          State="{Binding IsTripped, Converter={StaticResource TripToStatus}}" />
```

## Attention and acknowledgement

The control has no alarm logic: it never sets or clears `RequiresAttention`
itself, and it has no acknowledge button. A typical host follows ISA-18.2:

1. When a state becomes abnormal, set the new state and `RequiresAttention="True"`.
2. When the operator acknowledges, clear `RequiresAttention`. The lamp keeps its
   state until the condition clears.
3. If the condition clears before it was acknowledged, set the normal state and
   keep `RequiresAttention` set until it is acknowledged (return to normal,
   unacknowledged).

The gallery's StatusIndicator page plays this host with a water treatment plant overview:
switch scenarios, watch halos appear, and acknowledge them.

## Calm normal (high-performance HMI)

ISA-101 high-performance HMIs show normal equipment in grey, so that colour
means something is wrong. Point `NormalBrush` at a neutral resource; the check
mark and the word still say "normal":

```xml
<controls:StatusIndicator Label="Feed pump" State="Normal"
                          NormalBrush="{DynamicResource Dialarium.Text.Secondary}" />
```

`WarningBrush`, `ErrorBrush`, `DisabledBrush`, and `UnknownBrush` work the same
way. By default they follow the palette's `Dialarium.State.*` resources.

## Accessibility

The indicator is one read-only text element, not a group of shapes. Its name is
the automation name, else `Label`, else the state word. Its value and item status
are the state word, followed by the attention phrase while `RequiresAttention` is
set. `Detail` is its help text. Name, value, item status, and help-text changes
raise automation property-changed events. The control is not a tab stop. Set
`AutomationProperties.LiveSetting="Polite"` on indicators whose changes should be
announced; leave it off for the rest, so that a plant-wide change does not flood
a screen reader.

![The same sheet in the Industrial light palette: state-coloured tile edges and square chips](../images/status-indicator-industrial-light.png)

![The Night palette: one hue, five shapes](../images/status-indicator-night.png)

## Properties

| Property | Type | Default | Notes |
| --- | --- | --- | --- |
| `State` | `StatusState` | `Unknown` | `Unknown`, `Normal`, `Warning`, `Error`, `Disabled`. |
| `Appearance` | `StatusIndicatorAppearance` | `Dot` | `Dot`, `Badge`, `Tile`. |
| `Label` | `string?` | null | What the indicator describes; also the accessible name. |
| `ShowLabel` | `bool` | true | False leaves the lamp alone (dot) or hides the label (badge, tile). |
| `StateText` | `string?` | null | Domain word for the state; null uses `Strings`. |
| `Detail` | `string?` | null | Secondary line on tiles; tooltip and help text everywhere. |
| `RequiresAttention` | `bool` | false | Halo around the lamp or pill; host-owned. |
| `IndicatorSize` | `double` | theme (14, 12, 26) | Lamp diameter, 4–256 DIPs. Marks from 10 DIPs. |
| `NormalBrush`, `WarningBrush`, `ErrorBrush`, `DisabledBrush`, `UnknownBrush` | `IBrush?` | theme | Per-state lamp and word colour. |
| `Strings` | `StatusStrings?` | `Dialarium.Status.Strings` | Localised state words and phrases (immutable record; use `with`). |
| `IsAnimationEnabled` | `bool` | false | Travelling ring outside the halo while attention is needed. |
| `ReducedMotion` | `bool` | `Dialarium.Motion.Reduced` | Turns the ring off. |

Read-only outputs: `EffectiveState` (the drawn state; Unknown for invalid
input), `EffectiveBrush`, `EffectiveStateText`, `Caption` (the main text of dot
and tile), `HasLabel`, `HasDetail`, and `Description` (label, state, attention,
and detail joined with `·`, used for the tooltip).

Pseudo-classes for styling: `:dot`, `:badge`, `:tile`, `:status-unknown`,
`:status-normal`, `:status-warning`, `:status-error`, `:status-disabled`,
`:attention`, `:animated`, `:has-detail`. Template parts: `PART_StatusSurface`,
`PART_StatusGlyph` (a public `StatusGlyph` primitive), `PART_StatusCaption`,
`PART_StatusText`, and on tiles `PART_StatusDetail`, `PART_StatusAccent`, and
`PART_StatusRing`; on badges `PART_StatusTint`, `PART_StatusChip`, and
`PART_StatusHalo`.

## Theme resources

| Key | Type | Notes |
| --- | --- | --- |
| `Dialarium.ControlTheme.StatusIndicator` | `ControlTheme` | Per palette. Industrial adds a state-coloured tile edge and square chips; Classic uses lighter tile labels. |
| `Dialarium.Status.Strings` | `StatusStrings` | Override to localise. |
| `Dialarium.Status.GlowOpacity` | `double` | Glow behind lit lamps: 0.4 in Modern dark, 0.22 in Modern light, 0 elsewhere (Night must not emit light). |
