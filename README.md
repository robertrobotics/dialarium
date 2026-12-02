# Dialarium

**Engineering controls for .NET.**

Dialarium is an Avalonia component library in development for instrumentation, measurement,
equipment status, and engineering inputs on Windows, macOS, and Linux.

## Project status

**Phase 3: RadialGauge preview.** The first instrument, native theme
infrastructure, offline gallery, tests, and CI configuration are implemented.
The remaining five controls are planned. No NuGet package has been published.

## Build and explore

Use the .NET 11 SDK and a .NET 10 runtime. All projects target `net10.0` and use
Avalonia 12.2.0.

```sh
dotnet restore Dialarium.slnx --locked-mode
dotnet build Dialarium.slnx --configuration Release --no-restore
dotnet test --project tests/Dialarium.Avalonia.Tests --configuration Release --no-build
dotnet run --project samples/Dialarium.Gallery --configuration Release --no-build
```

The gallery includes searchable grouped navigation, a RadialGauge playground
with eight one-click industry looks, Reading/Scale/Style property editors,
value coloring, optional local playback, light/dark/system switching, and
live XAML that follows every look and edit. It uses no external services or hardware.

## Projects

- [Dialarium.Avalonia](src/Dialarium.Avalonia): the single shipping assembly.
- [Gallery](samples/Dialarium.Gallery): offline design-system showcase.
- [Tests](tests/Dialarium.Avalonia.Tests): xUnit and real headless rendering.
- [Benchmarks](benchmarks/Dialarium.Benchmarks): theme infrastructure measurements.

## Documentation

- [Getting started and platform setup](docs/getting-started.md)
- [Themes and customization](docs/themes.md)
- [RadialGauge and playground](docs/components/radial-gauge.md)
- [Architecture and control roadmap](docs/architecture.md)
- [Performance methodology](docs/performance/README.md)
- [Contributing](CONTRIBUTING.md)
- [Changelog](CHANGELOG.md)

## License

[MIT](LICENSE).
