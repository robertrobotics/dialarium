# Dialarium

**Engineering controls for Avalonia.**

Dialarium is a library of Avalonia controls for displaying measurements and
instrumentation in .NET desktop applications on Windows, macOS, and Linux.

## Measurement instruments

The current preview includes configurable, read-only **RadialGauge**,
**LinearGauge**, **DigitalDisplay**, and **StatusIndicator** controls with
threshold ranges, measurement quality and status, optional pointer animation,
and Modern, Industrial, and Classic themes in light and dark variants, plus a red-shifted Night palette.

LinearGauge supports horizontal and vertical scales, with optional reversed
direction, moving-pointer or fixed-pointer/moving-scale modes, cyclic closed-loop
scales, and line or triangle pointer styles. Both controls share range coloring, readout formatting,
and styling.
Both gauges accept bound, styled [additional readout content](docs/components/radial-gauge.md#additional-readout-content).
Dialarium currently ships Avalonia controls, not native WPF controls.

The offline Dialarium Gallery lets you explore both gauges, try eight shared
instrument looks plus automotive radial dials and linear tape, charge, depth, and heading examples, edit properties,
preview simulated readings, and copy the resulting XAML.

With `DialariumTheme` configured, use the gauge in an Avalonia view:

```xml
<controls:RadialGauge Label="Line pressure" Unit="kPa"
                      Minimum="0" Maximum="100" Value="{Binding Pressure}" />
<controls:LinearGauge Label="Tank level" Unit="%" Orientation="Vertical"
                      Minimum="0" Maximum="100" Value="{Binding Level}" />
```

Declare `xmlns:controls="using:Dialarium.Avalonia.Controls"` on the view's root
element. See [getting started](docs/getting-started.md) for theme setup.

RadialGauge's default **Halo** presentation is calm while readings are normal
and only takes color in warning or critical ranges, always together with a shape
and a word. It shows a motion trail, a 10-second prediction, and rate of change,
with optional setpoint-aligned deviation and history modes. The gallery opens on it
([details](docs/components/radial-gauge.md#halo-the-default-presentation)).

![RadialGauge Halo states across palettes](docs/images/radial-halo-states.png)

**Modern theme, dark mode**

![RadialGauge playground in the Modern theme and dark mode](docs/images/radial-gauge-modern-dark.png)

**Industrial theme, light mode**

![RadialGauge playground in the Industrial theme and light mode](docs/images/radial-gauge-industrial-light.png)

## Build and explore

The library is a preview and has not yet been published to NuGet. To build it
and run the gallery, use the .NET 11 SDK and a .NET 10 runtime. The projects
target `net10.0` and use Avalonia 12.2.0.

```sh
dotnet restore Dialarium.slnx --locked-mode
dotnet build Dialarium.slnx --configuration Release --no-restore
dotnet test --project tests/Dialarium.Avalonia.Tests --configuration Release --no-build
dotnet run --project samples/Dialarium.Gallery --configuration Release --no-build
```

The gallery works without external services or hardware.

## Use with AI coding agents

Dialarium ships guidance for GitHub Copilot, Claude Code, Cursor, Codex, and
other coding agents:

- [docs/ai/using-dialarium.md](docs/ai/using-dialarium.md) is a single-page
  API reference with setup, copy-ready XAML recipes, and the rules that prevent
  common mistakes. Point your agent at it when adding gauges to your app. A
  test loads every recipe on it, so it stays in step with the code.
- [llms.txt](llms.txt) indexes the docs for tools that read the llms.txt format.
- [AGENTS.md](AGENTS.md) (also read through `CLAUDE.md` and
  `.github/copilot-instructions.md`) tells agents how to build, test, and change
  this repository.

## Projects

- [Dialarium.Avalonia](src/Dialarium.Avalonia): the single shipping assembly.
- [Gallery](samples/Dialarium.Gallery): offline design-system showcase.
- [Tests](tests/Dialarium.Avalonia.Tests): xUnit and real headless rendering.
- [Benchmarks](benchmarks/Dialarium.Benchmarks): theme infrastructure measurements.

## Documentation

- [Getting started and platform setup](docs/getting-started.md)
- [Themes and customization](docs/themes.md)
- [RadialGauge and playground](docs/components/radial-gauge.md)
- [LinearGauge and playground](docs/components/linear-gauge.md)
- [DigitalDisplay](docs/components/digital-display.md)
- [StatusIndicator](docs/components/status-indicator.md)
- [Architecture](docs/architecture.md)
- [Reference for AI coding agents](docs/ai/using-dialarium.md)
- [Performance methodology](docs/performance/README.md)
- [Contributing](CONTRIBUTING.md)
- [Changelog](CHANGELOG.md)

## License

[MIT](LICENSE).
