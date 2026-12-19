# Themes and customization

## What exists today

`DialariumTheme` is an Avalonia `Styles` collection. It provides semantic
resources, palette-specific `ControlTheme` resources, and explicitly opt-in
native styles. It does not globally restyle all buttons or content controls.

| Class on a native control | Purpose |
| --- | --- |
| `ContentControl.dialarium-surface` | Palette-specific surface composition |
| `Button.dialarium-action` | Native button behavior with shared interaction/focus styling |
| `TextBlock.dialarium-caption` | Secondary label typography |
| `TextBlock.dialarium-heading` | Primary heading typography |

These are foundation specimens/shared styles. The implemented
[RadialGauge](components/radial-gauge.md) and
[LinearGauge](components/linear-gauge.md) each have an implicit native control
theme and do not require a CSS-style class. Both use the shared instrument
dimensions, brushes, status styling, and readout presenter.

## Family and brightness

`DialariumPalette` selects **Modern**, **Industrial**, **Classic**, or **Night** (red-shifted for dark-adapted night work; identical in light and dark variants).
`DialariumTheme.Palette` is a CLR configuration property, not a styled property:
change it on the owning UI thread when an application's theme selection changes.
An attached theme rejects worker-thread changes before replacing its resources.

```csharp
var theme = new DialariumTheme { Palette = DialariumPalette.Modern };
window.Styles.Add(theme);
theme.Palette = DialariumPalette.Industrial;
```

Use Avalonia's `RequestedThemeVariant` on an Application, Window, or
`ThemeVariantScope` for Light/Dark/Default. Each palette has Light and Dark
dictionaries and an explicit light Default fallback for resource lookup.
`ThemeVariant.Default` on a window still means inherit the application/system
preference; it does not force light mode.

For comparison views, place a separate `DialariumTheme` instance in each
subtree's `Styles`. A `ThemeVariantScope` can independently control brightness.
Do not share a mutable theme instance across multiple owners.

## Resource contract

| Group | Keys and types |
| --- | --- |
| Surfaces | `Dialarium.Surface.Canvas`, `.Control`, `.Raised` (`IBrush`) |
| Text | `Dialarium.Text.Primary`, `.Secondary` (`IBrush`) |
| Accent | `Dialarium.Accent.Brush`, `Dialarium.Focus.Brush` (`IBrush`) |
| States | `Dialarium.State.Normal`, `.Warning`, `.Critical`, `.Unknown`, `.Disabled`, `.Stale`, `.Uncertain` (`IBrush`) |
| Borders/focus | `Dialarium.Border.Brush` (`IBrush`), `Dialarium.Border.Thickness`, `Dialarium.Focus.Thickness`, `Dialarium.Focus.Margin` (`Thickness`) |
| Shape | `Dialarium.Radius.Panel`, `.Input` (`CornerRadius`), `Dialarium.Surface.Shadow` (`BoxShadows`) |
| Spacing | `Dialarium.Space.1/2/3/4/5/6/8` (`double`: 4/8/12/16/20/24/32 DIPs), `Dialarium.Space.PanelPadding` (`Thickness`), `.PanelGap` (`double`) |
| Typography | `Dialarium.FontFamily` (`FontFamily`), `Dialarium.FontSize.Caption/Body/Section/Heading/Measurement` (`double`) |
| Input | `Dialarium.Input.MinHeight` (`double`), `Dialarium.Input.Padding` (`Thickness`) |
| Motion | `Dialarium.Motion.Reduced` (`bool`), `Dialarium.Motion.Duration` (`TimeSpan`) |
| Templates | `Dialarium.ControlTheme.Surface`, `Dialarium.ControlTheme.Action` (`ControlTheme`) |
| Gauge templates | `Dialarium.ControlTheme.RadialGauge`, `Dialarium.ControlTheme.LinearGauge`, `Dialarium.ControlTheme.DigitalDisplay`, `Dialarium.ControlTheme.StatusIndicator` (`ControlTheme`) |
| Gauge dimensions | `Dialarium.Instrument.TrackThickness/RangeThickness/MajorTickLength/MinorTickLength/TickThickness/NeedleThickness/ValueFontSize` (`double`) |
| Gauge messages | `Dialarium.Gauge.Strings` (`GaugeStrings`) |
| Status | `Dialarium.Status.Strings` (`StatusStrings`), `Dialarium.Status.GlowOpacity` (`double`, glow behind lit lamps; 0 except in Modern) |

Use `DynamicResource` for theme-dependent values. In particular,
`StaticResource` cannot resolve entries that exist only in ThemeDictionaries.

Palette replacement swaps one resource dictionary instead of appending styles.
The surface style resolves its `Theme` with `DynamicResource`, so both structure
and color update. Modern has a subtly elevated rounded surface; Industrial has
a strong leading edge and compact padding; Classic has a fine inner frame.
The templates share native behavior, not separate control implementations.

## Local changes

Direct property values remain authoritative when a palette changes:

```xml
<ContentControl Classes="dialarium-surface" Padding="28" CornerRadius="8">
  <TextBlock Text="A locally configured surface." />
</ContentControl>
```

Override resources at the nearest meaningful scope:

```xml
<Border>
  <Border.Resources>
    <SolidColorBrush x:Key="Dialarium.Accent.Brush">#006B78</SolidColorBrush>
  </Border.Resources>
  <ContentControl Classes="dialarium-surface">
    <TextBlock Text="Local accent" Foreground="{DynamicResource Dialarium.Accent.Brush}" />
  </ContentControl>
</Border>
```

The example accent is illustrative; validate its contrast in every brightness
variant you support. State colors do not replace state labels or glyphs.

For a complete structural replacement, assign a native `ControlTheme` to the
control's `Theme` property. A local `Theme` is not overwritten by palette changes.
The [compiled gallery example](../samples/Dialarium.Gallery/Examples/SurfaceExample.axaml)
demonstrates the shipped classes.

## Validation and limitations

Tests cover repeated palette/brightness changes, scoped isolation, local
overrides, invalid palette values, UI-thread ownership, keyboard activation,
focus without layout shift, and actual rendered surface pixels. All gallery
pages render in the six family/brightness combinations, with a separate compact
layout check. Text/state contrast is checked on the opaque Control surface at
a minimum 4.5:1.

The gallery deliberately permits local spacing/radius overrides. These can
make its primary specimen differ from the palette's default proportions.

RadialGauge supports opt-in pointer transitions. The motion resources allow
applications to disable these explicitly; OS reduced-motion preferences are
not automatically integrated. Native screen-reader and high-contrast platform
sign-off remain pending.

The gallery's `Gallery.*` tokens are demo-only and deliberately independent
of the selected control family. They are not part of the shipping library's
resource contract.
