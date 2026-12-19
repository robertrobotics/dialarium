# AGENTS.md

Guidance for AI coding agents working in this repository. If you are adding
Dialarium gauges to *another* application, read
[docs/ai/using-dialarium.md](docs/ai/using-dialarium.md) instead.

## Project in one paragraph

Dialarium is a library of engineering instrument controls for Avalonia 12 on
.NET 10. `src/Dialarium.Avalonia` is the single shipping assembly (RadialGauge,
LinearGauge, DigitalDisplay, StatusIndicator, themes). `samples/Dialarium.Gallery` is an offline showcase app.
`tests/Dialarium.Avalonia.Tests` holds xUnit v3 tests that render through
Avalonia's headless platform. `benchmarks/` measures theme infrastructure.

## Build, test, format

The SDK is pinned in `global.json` (.NET 11 SDK, building `net10.0`; a .NET 10
runtime is needed to run tests and the gallery).

```sh
dotnet restore Dialarium.slnx --locked-mode
dotnet build Dialarium.slnx --configuration Release --no-restore
dotnet test --project tests/Dialarium.Avalonia.Tests --configuration Release --no-build
dotnet format whitespace Dialarium.slnx --verify-no-changes --no-restore
```

- Tests use Microsoft.Testing.Platform, not VSTest. Focus a run with
  `dotnet test --project tests/Dialarium.Avalonia.Tests -- --filter-class <Namespace.ClassName>`.
  Pass one filter at a time; combining filter options can select zero tests.
- Warnings are errors (`TreatWarningsAsErrors`), nullable is enabled, and CI
  runs the whitespace format check on Windows, macOS, and Linux.
- Set `DIALARIUM_SCREENSHOTS=<dir>` to have rendering tests write review images.
- Package versions live in `Directory.Packages.props`; lock files are committed.
  Do not upgrade dependencies as a side effect of another change.
- Never commit a modified `global.json`.

## Code layout

| Path | Contents |
| --- | --- |
| `src/Dialarium.Avalonia/Controls/Shared` | `GaugeBase`, `InstrumentGaugeBase` (incl. insight: trail, prediction, setpoint, history), `ReadingHistory`, `GaugeRange`, `GaugeStrings`, shared value layer |
| `src/Dialarium.Avalonia/Controls/RadialGauge` | `RadialGauge`, presenter, render layers |
| `src/Dialarium.Avalonia/Controls/LinearGauge` | `LinearGauge`, presenter, render layers |
| `src/Dialarium.Avalonia/Controls/DigitalDisplay` | `DigitalDisplay` and its style and overflow enums; its presenter is in `Primitives` |
| `src/Dialarium.Avalonia/Controls/StatusIndicator` | `StatusIndicator`, `StatusState`, its appearance enum, `StatusStrings`, `BooleanToStatusConverter`; the lamp is `Primitives/StatusGlyph` |
| `src/Dialarium.Avalonia/Measurements` | `MeasurementQuality`, `ReadingState`, `ThresholdSeverity`, `GaugeMath` |
| `src/Dialarium.Avalonia/Themes` | `DialariumTheme`, palettes, tokens, control templates |
| `samples/Dialarium.Gallery` | Gallery views and view models |
| `tests/Dialarium.Avalonia.Tests` | Control, rendering, theme, and gallery tests |
| `docs/` | User docs; `docs/architecture.md` has the design rules |

## Rules for changes

- Discuss new public controls or public API changes with the maintainer first.
  Document every public member with XML comments.
- Controls are display-only: no timers, I/O, device protocols, or application
  policy inside the library. The host supplies `Value`, `Quality`, and time.
- Keep raw values raw. Never clamp or round `Value`; NaN means missing.
- Colour must never be the only cue. Pair it with text or shape.
- Every visual change must work in all palettes (Modern, Industrial, Classic,
  Night) and in light and dark. Check keyboard focus and narrow layouts.
- Add or update tests for changed behaviour, including edge cases. Rendering
  tests use `[AvaloniaFact]` / `[AvaloniaTheory]` and the headless session.
- Update `CHANGELOG.md` (Unreleased) and the relevant page in `docs/` in the
  same change.
- Keep commits focused and messages plain. Don't publish packages or releases.
