# Getting started

Dialarium currently provides RadialGauge, LinearGauge, DigitalDisplay, theme
infrastructure, and an offline component gallery. StatusIndicator,
ConnectionStatus, and NumericInput remain planned. There is no published NuGet package.

## Toolchain

- Stable .NET 11 SDK, selected by `global.json` (`11.0.100`, servicing patches
  allowed within the feature band).
- A .NET 10 runtime to execute the `net10.0` applications and tests. Installing
  the .NET 10 SDK also supplies that runtime.
- Windows, macOS, or Linux. A desktop session is needed for the gallery, but
  tests use the headless platform and do not require a display.

Get the SDK/runtime from [Microsoft's .NET downloads](https://dotnet.microsoft.com/download/dotnet).
Check the installation used by your shell:

```sh
dotnet --list-sdks
dotnet --list-runtimes
```

SDK 11 can build `net10.0`, but its runtime does not replace runtime 10. Do not
enable major runtime roll-forward to hide a missing runtime.

If the required SDK and runtime are installed under `~/.dotnet` but your shell
selects a different system installation, use that existing installation:

```sh
export PATH="$HOME/.dotnet:$PATH"
export DOTNET_ROOT="$HOME/.dotnet"
```

Linux desktop launch also needs the native windowing/font libraries required by
Avalonia's selected backend and a working display session. Headless tests do
not establish native desktop or screen-reader support on any platform.

## Build, test, and run

From the repository root:

```sh
dotnet restore Dialarium.slnx --locked-mode
dotnet build Dialarium.slnx --configuration Release --no-restore
dotnet test --project tests/Dialarium.Avalonia.Tests --configuration Release --no-build
dotnet run --project samples/Dialarium.Gallery --configuration Release --no-build
```

The gallery works without services, hardware, a database, or network access.
Instruments are grouped in the sidebar (Instrumentation, Status, Input);
press Cmd+K (macOS) or Ctrl+K to search them, Enter to open the first match,
and Escape to clear. **Home** shows the instrument catalogue. In the
RadialGauge or LinearGauge playground, start from one of the industry **looks** (process
plant, power grid, motorsport, laboratory, and more): each applies a theme,
scale, thresholds, and a typical reading in one click. Then customize it in
**Quick setup**, four numbered steps: name it (label and unit), set the scale,
mark the zones (click a zone's severity to cycle Normal, Warning, Critical),
and choose what it shows (trail, prediction, history, pointer). **All
properties** opens the complete Reading, Scale, and Style tabs. Reset returns
to the active look.

The transport under the instrument holds **Play**, which starts a deterministic
local 20 Hz signal, **Step**, which pauses and advances one sample, and the
Normal, Warning, Critical, Stale, and No signal scenarios. **Smooth** beside
**Explain** turns pointer animation on or off. Editing the manual value or selecting a scenario pauses playback.
**Reset** restores the instrument configuration. The two playgrounds share
configuration and playback. Playback pauses on Home and stops when closing
the window; controls themselves own no timers.

The shell collapses navigation and stacks the inspector below the specimen at
narrow widths. A single switch in the title bar toggles light and dark mode;
each look and showroom scene brings its own palette. The Showroom scales its
scene down to fit the window, and the window starts no larger than the screen.

## Native theme integration

Add a reference to the library project while developing in this repository, or
use a locally packed package in a separate application's configured local feed:

```sh
dotnet pack src/Dialarium.Avalonia --configuration Release --output artifacts/packages
```

This only creates a local prerelease package. It does not publish it.
Do not treat the foundation API as a stable release.

An existing Avalonia application's theme setup is:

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

Keep the application's normal base theme; Dialarium does not supply or replace
all native widget templates. The foundation tests also cover the opt-in action
style with Avalonia's Simple theme.

See [themes and customization](themes.md) for the available resources and
native control classes.

## Test framework compatibility

The test project uses `xunit.v3.mtp-v2` 3.2.2 with Avalonia.Headless.XUnit 12.2.0.
The newer xUnit package 4.0.3 restored and built, but failed Avalonia headless
discovery with `MissingMethodException`. Do not upgrade it independently of the
Avalonia test bridge.

Microsoft.Testing.Platform is selected in `global.json`; no VSTest adapter or
`Microsoft.NET.Test.Sdk` is needed. The test runner executes on .NET 10.
Use `TESTINGPLATFORM_TELEMETRY_OPTOUT=1` to disable test-platform telemetry
(already set in CI).
