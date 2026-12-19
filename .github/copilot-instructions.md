# Copilot instructions for Dialarium

Dialarium is a library of engineering instrument controls (RadialGauge,
LinearGauge, DigitalDisplay, StatusIndicator) for Avalonia 12 on .NET 10.

- Repository conventions, build, test, and formatting commands: [AGENTS.md](../AGENTS.md).
- Public API, setup, and copy-ready XAML recipes: [docs/ai/using-dialarium.md](../docs/ai/using-dialarium.md).

When suggesting code:

- Controls are in `using:Dialarium.Avalonia.Controls`; the theme is
  `<themes:DialariumTheme Palette="Modern" />` from `using:Dialarium.Avalonia.Themes`,
  placed after the application's base theme.
- `Value` is a raw `double`; use `double.NaN` for a missing reading and never
  clamp it. The host sets `Quality`; controls run no timers.
- Zones go in `Ranges` as `GaugeRange` items (`From`, `To`, `Severity`, `Label`).
- Only RadialGauge, LinearGauge, DigitalDisplay, and StatusIndicator exist. Do
  not invent ConnectionStatus or NumericInput.
- StatusIndicator takes a `StatusState` (`Unknown`, `Normal`, `Warning`,
  `Error`, `Disabled`); bind a flag through `BooleanToStatusConverter`. The host
  sets and clears `RequiresAttention`.
- In this repository, warnings are errors, nullable is on, and
  `dotnet format whitespace --verify-no-changes` must pass.
