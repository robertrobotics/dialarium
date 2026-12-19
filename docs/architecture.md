# Dialarium: Phase 1 architecture and design specification

**Engineering controls for .NET.**

Status: reviewed for Phase 2 implementation on 2026-11-30.

This remains the Phase 1 specification, not a claim that the proposed control
APIs or performance budgets are implemented. The foundation and first RadialGauge preview now exist; see
[getting started](getting-started.md) and [themes](themes.md) for its actual API.
See the [RadialGauge reference](components/radial-gauge.md) for the actual
implemented contract, including bound-value validation and the explicitly
sized peripheral pointer. Other flagship controls remain Phase 3 work.

## 1. Repository baseline and platform decisions

The repository is on `main`, tracking `origin/main` at
`https://github.com/robertrobotics/dialarium.git`. Inspection found one tracked
file, the existing [MIT license](../LICENSE), and no untracked application files.
The baseline commit is `7dc86e4` (`Initial commit`). There are no projects, build
settings, tests, CI workflows, or existing APIs to preserve. Keep the license
unchanged.

The initial system-PATH macOS ARM64 inspection reported SDK `11.0.100` and runtime
`Microsoft.NETCore.App 11.0.0`. It does not report a .NET 10 runtime. No SDK or
runtime was installed as part of this review. Phase 2 subsequently found an
existing user-local SDK/runtime installation containing .NET 10.0.15 and used
that installation for execution without changing the system installation.

### Resolve SDK versus target framework explicitly

- **Build toolchain:** stable .NET 11 SDK, initially `11.0.100`.
- **Library, gallery, tests, and benchmarks:** `net10.0`.
- **Consumer requirement:** .NET 10 or later; no .NET 11 runtime dependency.
- Pin the SDK in a future `global.json`, disallow prereleases, and permit servicing
  patches within the chosen feature band. Use the language version appropriate
  to the target, not `preview` or a floating `latest`.
- Build with SDK 11, but actually execute tests and benchmarks on runtime 10.
  Use or install runtime 10 during foundation setup; do not mask its absence with major
  runtime roll-forward. A separate .NET 11 consumer smoke test can test forward
  compatibility without adding another library target.

Microsoft documents down-level targeting by newer SDKs. Avalonia 12 supports
.NET 8 and later and recommends .NET 10. Its current stable NuGet package is
12.2.0, including `net10.0` assets. This reconciles the brief's .NET 11 toolchain
with its explicit primary target rather than silently changing the latter.
[Sources 1-3](#14-primary-sources)

### Avalonia 12-specific constraints

1. Use `TemplatedControl` for lookless public controls, not WPF control patterns.
2. Use compiled XAML bindings with `x:DataType`. New programmatic bindings use
   the Avalonia 12 binding types, not removed `IBinding`/`InstancedBinding` APIs.
3. Properties requiring binding validation use `enableDataValidation: true`.
   Avalonia 12 reports these errors automatically; do not copy old redundant
   `UpdateDataValidation` forwarding overrides.
4. Library code uses the owning object's `Dispatcher` when needed. Do not build
   around a static global dispatcher or claim multi-UI-thread support.
5. Normal desktop initialization uses `UsePlatformDetect`. Explicit off-screen
   Skia setup must configure text shaping with `UseHarfBuzz`.
6. Stay on public drawing APIs. Avalonia 12 changed backend interfaces and made
   some Skia APIs internal; none is a library integration point.
7. Do not add the removed `Avalonia.Diagnostics` package or require paid developer
   tooling. The gallery uses Avalonia 12 clipboard APIs and `TopLevel.GetTopLevel`.

These are source-verified constraints, not evidence that an unbuilt Dialarium
application already works. [Sources 3-7](#14-primary-sources)

## 2. Proposed solution structure

Only the license, README, and this specification exist after Phase 1. The
following is the intended structure to create incrementally:

```text
Dialarium.slnx
global.json
Directory.Build.props
Directory.Packages.props
.editorconfig
.gitignore
.github/workflows/ci.yml
.github/workflows/benchmarks.yml
src/
  Dialarium.Avalonia/
    Dialarium.Avalonia.csproj
    Controls/
    Primitives/
    Measurements/
    Rendering/
    Automation/
    Themes/
      DialariumTheme.cs
      Shared/
      Modern/
      Industrial/
      Classic/
samples/
  Dialarium.Gallery/
    Dialarium.Gallery.csproj
    Views/
    ViewModels/
    Simulation/
    Examples/
tests/
  Dialarium.Avalonia.Tests/
    Dialarium.Avalonia.Tests.csproj
    Measurements/
    Controls/
    Rendering/
    Themes/
    Automation/
    Snapshots/
benchmarks/
  Dialarium.Benchmarks/
    Dialarium.Benchmarks.csproj
docs/
  architecture.md
  getting-started.md
  themes.md
  customization.md
  components/
  performance/
  accessibility.md
README.md
LICENSE
CONTRIBUTING.md
CODE_OF_CONDUCT.md
SECURITY.md
CHANGELOG.md
```

### Current source organization

The library groups each control's implementation by feature rather than by
technical role. For example, [Controls/RadialGauge](../src/Dialarium.Avalonia/Controls/RadialGauge)
contains the control, its presenter, and its rendering implementation. Place
future control-specific code in its own control folder, with role-specific
subfolders when useful. [Controls/LinearGauge](../src/Dialarium.Avalonia/Controls/LinearGauge)
follows the same organization for oriented scale and value rendering.

[Controls/Shared](../src/Dialarium.Avalonia/Controls/Shared) contains the
common gauge contract. Shared measurement logic, reusable primitives, and
automation remain in their respective top-level folders. Promote implementation
to shared infrastructure when it is actually reused, not in anticipation of a
future control. Themes remain grouped by design family under
[Themes](../src/Dialarium.Avalonia/Themes).

`InstrumentGaugeBase` shares styled instrument dimensions, brushes, and range
color resolution between radial and linear gauges. `GaugeValueLayer` shares
visual interpolation and retargeting; each control retains its own geometry
and static scale cache. The shared instrument theme provides default resources
and status styles, with control-specific templates and family refinements.

Folders organize source code; they do not define the public API namespaces.
Keep existing public namespaces stable when moving files.

### Dependency boundaries

```text
Gallery ------> Dialarium.Avalonia ------> Avalonia
Tests --------> Dialarium.Avalonia
Benchmarks ---> Dialarium.Avalonia
```

Ship **one package and one assembly: `Dialarium.Avalonia`**. Do not create a
separate Core NuGet package, theme packages, rendering plug-ins, or framework
adapters. The assembly's namespaces follow `Dialarium.Avalonia.*`, except
framework-independent concepts under `Dialarium.Measurements`.

Framework-independent algorithms and quality semantics must not reference
Avalonia types, even though initially compiled into the same assembly. This is
source-level separation, not a claim that the assembly is dependency-free.
Extract another assembly only when a real non-Avalonia consumer justifies it.

Public controls own behavior and accessibility. Templates own layout and
presentation. Rendering primitives consume resolved properties; they do not
reach into view models, retrieve application services, or change measurements.
The gallery owns simulation and application state.

## 3. Dependency decisions

Phase 2 compatibility result: Avalonia.Headless.XUnit 12.2.0 fails test discovery
with xUnit 4.0.3 (`MissingMethodException`). The implemented foundation pins the
latest compatible 3.x release through `xunit.v3.mtp-v2` 3.2.2 and selects native
Microsoft.Testing.Platform in `global.json`. The VSTest adapter and
Microsoft.NET.Test.Sdk candidates below were not retained. The headless platform
is also used by the initial theme-only benchmarks; SimpleTheme is test-only.
The central package manifest and lock files are authoritative for current pins.

The table below records stable versions observed during Phase 1 or proposed matching
release-family versions. **It is not a restored dependency graph.** Recheck
versions and compatibility at the start of Phase 2, then pin exact versions in
Central Package Management. No floating versions or preview packages.

| Dependency | Scope and candidate | Why it is needed; alternative considered |
| --- | --- | --- |
| `Avalonia` | Shipping library, 12.2.0 observed | Native properties, templates, drawing, accessibility. No alternative UI framework or direct Skia dependency. |
| `Avalonia.Desktop` | Gallery only, 12.2.0 observed | Supported desktop backends and platform detection; avoid manually selecting each OS backend. |
| `Avalonia.Themes.Fluent` | Gallery and appropriate integration tests, 12.2.0 observed | Host buttons, menus, text inputs, and navigation need a baseline theme. Dialarium controls use their own templates. Do not force Fluent on consumers. |
| `Avalonia.Headless.XUnit` | Tests only, 12.2.0 observed | UI-thread-aware tests without a display; no home-grown dispatcher/test platform. This release depends on xUnit v3 extensibility, not xUnit v2. |
| `xunit.v3` | Tests only, 4.0.3 observed | Requested test framework. Its package ID retains `v3`; verify the bridge works with this newer package release before accepting the pin. |
| `xunit.runner.visualstudio`, `Microsoft.NET.Test.Sdk` | Tests only, 4.0.1 and 18.12.0 observed | Proposed VSTest-based `dotnet test` integration. Do not mix VSTest and Microsoft.Testing.Platform configuration. |
| `Avalonia.Skia`, `Avalonia.HarfBuzz` | Rendering tests, matching 12.2.0 candidates | Actual pixel rendering and text shaping. Headless fake drawing alone cannot validate appearance. Not direct shipping-library dependencies. |
| `BenchmarkDotNet` | Benchmarks only, 0.15.8 observed | Warm-up, statistical reporting, and allocation diagnostics; a hand-written stopwatch is insufficient. |

Development/test dependencies must not flow into the published package. Prefer
existing .NET analyzers, Avalonia build diagnostics, and XML documentation checks
before adding analyzer packages.

**Not proposed:** ReactiveUI, an MVVM toolkit, a DI container, a charting package,
an icon pack, a color/theme framework, a snapshot SaaS, or a font package. Small
gallery view models can use `INotifyPropertyChanged` and `ICommand`; vector
status marks use Avalonia geometry. .NET formatting/parsing and collection
interfaces cover the initial domain. Reconsider a dependency only with a
specific maintenance or capability benefit.

The gallery uses system fonts initially. A redistributable bundled font is a
separate visual-review decision with licensing and package-size implications,
not an unexamined dependency. [Sources 2, 8-10](#14-primary-sources)

## 4. Component APIs and engineering semantics

### 4.1 Common conventions

- Public configuration uses `StyledProperty<T>` wherever styling, bindings, or
  animation are useful. Derived read-only state uses `DirectProperty`.
- CLR wrappers contain only property-system access. Validation, coercion,
  invalidation, and notifications must work for bindings and styles too.
- Read-only telemetry defaults to one-way binding. Editable `NumericInput.Value`
  defaults to two-way binding. Internal input changes preserve bindings.
- Inherit native appearance properties such as foreground, background, font,
  padding, border, and corner radius rather than creating duplicate identities.
- Units are display strings, never conversions. The library has no unit database,
  acquisition protocol, logging backend, alarm acknowledgement, or hardware API.
- `FormatString` uses .NET numeric formatting; `Culture` selects display culture
  for measurement controls, defaulting to current culture. Culture is explicit
  and fixed in tests. No formatting work belongs in a per-frame drawing loop.
- Configuration errors are observable: rejected individual property values use
  Avalonia validation; inconsistent multi-property configurations produce a
  visible configuration state and an accessible description. Do not retain an
  old reading while pretending a failed configuration succeeded.
- Keep state descriptions localizable through replaceable string resources.
  Expose caller-provided labels and automation names; no hardcoded English in
  renderers.

Proposed shared enums:

```csharp
namespace Dialarium.Measurements;

public enum MeasurementQuality { Good, Uncertain, Bad, Stale }
public enum ThresholdSeverity { Normal, Warning, Critical }
public enum ReadingState
{
    Normal, Missing, BelowRange, AboveRange, InvalidValue, InvalidRange
}
```

`MeasurementQuality` is useful across gauges and digital readouts immediately.
A `Measurement` record is useful when applications transport timestamped samples,
but adding both `Measurement` and primitive-value inputs to every control creates
competing sources of truth. **Do not add a control `Measurement` property.**

Defer the optional shared record until a real sample-adapter use case exists.
Applications can bind `sample.Value`, `sample.Unit`, and `sample.Quality` without
library-specific integration. Freshness is application-owned: the host evaluates
timestamps against its own clock and supplies `Quality=Stale`. Controls must not
run freshness timers or silently reinterpret timestamps. This also keeps replay,
simulation, and tests deterministic.

### 4.2 Gauges: raw values are not setpoints

Propose `GaugeBase : TemplatedControl` as the one justified public base class for
`RadialGauge` and `LinearGauge`. It shares range, quality, formatting, thresholds,
and read-only state, not shape-specific geometry.

**Do not derive gauges from Avalonia `RangeBase`.** The inspected 12.2.0 source
coerces `Value` into bounds, defaults it to two-way binding, and retains previous
values for non-finite input. Those semantics suit editable ranges, not telemetry
that must visibly report an over-range or missing sample. [Source 11](#14-primary-sources)

| Property | Proposed type/default | Contract |
| --- | --- | --- |
| `Minimum`, `Maximum` | `double`, 0 and 100 | Individually finite; a usable interval requires `Minimum < Maximum`. |
| `Value` | `double`, `double.NaN` | Raw supplied reading, never written back or silently clamped. NaN means missing; infinity means invalid. |
| `EffectiveValue` | Read-only `double?` | Clamped finite drawing value; null for missing/invalid readings or invalid bounds. |
| `ReadingState` | Read-only enum | Reports the six states above independently of quality. |
| `Quality` | `MeasurementQuality.Good` | No automatic clock or protocol interpretation. |
| `Label`, `Unit` | `string?`, null | Separate text and accessibility metadata. |
| `FormatString` | `string`, `"F1"` | Numeric readout format; `F2` configures two fractional display digits. |
| `Culture` | `CultureInfo?`, null | Null resolves to current culture. |
| `MajorTickCount` | `int`, 6 | Includes both endpoints, allowed 2-101. |
| `MinorTickCount` | `int`, 4 | Per interval, allowed 0-10; zero disables minor ticks. |
| `ShowTickLabels` | `bool`, true | Small layouts can additionally elide colliding intermediate labels. |
| `TickLabelFormat` | `string`, `"G4"` | Independent from readout precision. |
| `Ranges` | `IEnumerable<GaugeRange>?`, null | Finite materializable configuration; null means no ranges. |
| `ActiveRange` | Read-only `GaugeRange?` | Deterministically selected range, not an alarm service. |
| `ConfigurationError` | Read-only `string?` | Describes cross-property/range/format errors; null when valid. |
| `IsAnimationEnabled` | `bool`, false | Applies only to visual interpolation, never to the raw value or states. |
| `AnimationDuration` | `TimeSpan`, 120 ms | Nonnegative, bounded to 1 second; zero means immediate. |

Bounds are not reordered, and one bound does not secretly alter another. During
binding initialization or an invalid interval, show an invalid-scale state and
do not divide by zero. Recover when both values form a valid interval.

For `Minimum=0`, `Maximum=100`, `Value=125`, keep `Value=125`, set
`EffectiveValue=100` and `ReadingState=AboveRange`, show `125.0` with an over-range
mark, and never write `100` to the view model.

For finite values, normalize the effective value onto `[0,1]`. Use numerically
stable arithmetic for opposite-sign extreme bounds where `Maximum-Minimum`
overflows; do not assume ordinary subtraction is always finite.

#### Ranges and thresholds

`GaugeRange : AvaloniaObject` proposes `From`, `To` (`double`), `Severity`,
`Label` (`string?`), and optional `Brush` (`IBrush?`). A missing brush resolves
through semantic theme resources. Require finite endpoints and `From < To`.

- `Ranges` accepts an observable collection or a replaceable snapshot. Subscribe
  to `INotifyCollectionChanged` and each item's property changes; unsubscribe
  on replacement/detachment. Changes to ordinary non-notifying lists require
  replacing the property. No enumeration or subscription work in `Render`.
- Intervals are lower-inclusive and upper-exclusive. A range ending at the
  gauge's `Maximum` includes that endpoint. Gaps have no active range.
- Overlaps resolve by severity (`Critical > Warning > Normal`), then later
  collection order. Rendering uses the same winning segments as evaluation.
- Evaluate raw finite readings; clip only the drawn bands to the visible scale.
  Invalid range configurations clear `ActiveRange` and visibly report a
  configuration error rather than showing an apparently normal threshold state.
- Do not add hysteresis, latching, acknowledgement, or event retention. Hosts
  needing alarm semantics must compute them before binding.

The collection and its Avalonia objects belong to the owning UI thread. Hosts
must marshal configuration changes just as they marshal measurement updates.

#### RadialGauge

Additional API: `StartAngle=225`, `SweepAngle=270`, `ShowNeedle=true`,
`ShowValue=true`; appearance properties include `TrackBrush`, `ValueBrush`,
`NeedleBrush`, `TickBrush`, `TrackThickness`, `MajorTickLength`,
`MinorTickLength`, and `ValueFontSize`.

Angles are degrees: zero at twelve o'clock, positive clockwise. Position is
`x = cx + r * sin(angle)`, `y = cy - r * cos(angle)`. A signed sweep supports
either direction, with `0 < abs(SweepAngle) <= 360`; finite start angles are
normalized for geometry, not written back. Full circles use two arc segments
and avoid overlapping endpoint labels. The needle never wraps across a scale
gap when a sample changes from maximum to minimum.

Fit the face into the smaller available dimension and center it. Do not stretch
circles into ellipses. Below the documented compact size, reduce secondary
decoration and intermediate labels before sacrificing the current value,
quality, unit, or overflow state.

#### LinearGauge

Additional API: Avalonia `Orientation` (horizontal by default), `IsReversed=false`,
`TargetValue` (`double?`, null), `ShowValue=true`, and `TargetBrush`,
`TargetThickness`, `TrackThickness`, `TrackBrush`, `ValueBrush`, `TickBrush`.

Normal direction is left-to-right or bottom-to-top. `IsReversed` reverses it
explicitly; UI text flow must not silently reverse an engineering scale.
Targets outside the scale get a boundary marker plus an out-of-range description;
non-finite targets are configuration errors. Targets never change the reading
or threshold evaluation.

### 4.3 DigitalDisplay

**Implemented** (see the [DigitalDisplay reference](components/digital-display.md)).
It keeps this proposal's `DisplayStyle` compositions (`Panel`, `Readout`,
`Compact`), `OverflowBehavior` (`Indicator`, `Scientific`), `ShowQuality`, and
native shaped text. It derives from `InstrumentGaugeBase` rather than
`TemplatedControl` so that it shares ranges, quality, setpoint, and history with
the gauges; `Minimum` and `Maximum` are ignored unless `ShowScale` is set, so
there are still no artificial measurement limits. `FormatString` keeps the
shared `F1` default. The original proposal follows.

Propose `DigitalDisplay : TemplatedControl` with `Value=NaN`, `Unit`, `Label`,
`Quality`, `FormatString="F2"`, `Culture`, `ShowQuality=true`,
`DisplayStyle` (`Readout`, `Panel`, `Compact`), and `OverflowBehavior`
(`Indicator`, `Scientific`; default `Indicator`). There are no artificial
minimum/maximum measurement limits.

- Use native shaped text, stable numeric alignment, and typographic hierarchy.
  A segmented LED renderer is not needed to provide multiple visual styles.
- Negative signs, decimal separators, grouping, exponents, and unit text follow
  the requested culture/format. Formatting never rounds the underlying value.
- Reject malformed or excessively large formatting specifications through
  configuration validation, not a silent fallback to a different format.
- NaN displays a missing marker; infinity displays an invalid-value marker.
  These states cannot masquerade as zero.
- If the formatted number cannot fit at the supported minimum font size, show
  a localized overflow indicator rather than truncate significant digits.
  Scientific notation is opt-in; if it still cannot fit, use the indicator.
- Keep the full formatted value available to accessibility and a tooltip when
  visual capacity is insufficient. Units remain a separate text element.

The same quality rules apply to gauges and displays: uncertain readings include
a distinct marker; stale readings retain the supplied finite number with a
stale mark; bad readings are marked unusable and suppress authoritative-looking
needle/fill presentation. A disabled control must not erase a critical or bad
state. Quality and threshold severity remain separate dimensions.

### 4.4 StatusIndicator and ConnectionStatus

**Implemented** (see the [StatusIndicator reference](components/status-indicator.md)).
It keeps this proposal's `State`, `Label`, `ShowLabel`, `IndicatorSize`,
`Appearance`, per-state brushes, `StateText`, and `BooleanToStatusConverter`
with the proposed defaults. `Appearance` gains a third composition, `Tile`, for
dashboards, and the control adds a host-owned `RequiresAttention` halo (static by
default, an optional travelling ring that reduced motion disables; the lamp never
blinks) and a `Detail` line. The state glyphs follow the shape conventions in
section 7. Pseudo-classes are prefixed (`:status-disabled`) so they cannot be
confused with Avalonia's `:disabled`. The original proposal follows.

Proposed `StatusIndicator : TemplatedControl`:

- `State : StatusState` with `Unknown`, `Normal`, `Warning`, `Error`, `Disabled`;
  default `Unknown`.
- `Label`, `ShowLabel=true`, `IndicatorSize`, and `Appearance` (`Dot`, `Badge`).
- Overridable `NormalBrush`, `WarningBrush`, `ErrorBrush`, `DisabledBrush`,
  `UnknownBrush`; optional `StateText` overrides localized default text.
- Support boolean bindings with a supplied `BooleanToStatusConverter` whose
  `TrueState`, `FalseState`, and `NullState` are explicit (defaults: Normal,
  Disabled, Unknown). Avoid competing `State` and `IsActive` inputs.
- State always has shape/glyph/text semantics, even when the optional label is
  hidden. `IsEnabled=false` is UI interaction state, not equipment state.

Proposed `ConnectionStatus : TemplatedControl`:

- `State : ConnectionState` with `Connected`, `Disconnected`, `Connecting`,
  `Error`; default `Disconnected`.
- `StatusText`, `ShowStatusText=true`, `IndicatorSize`, and per-state brushes.
- Connected is a linked/check mark; disconnected a broken link; connecting an
  incomplete link/progress mark; error a distinct error mark. Text is available
  without animation.
- Any animation is optional and disabled by reduced-motion settings. The
  control has no socket, retry, heartbeat, timeout, or reconnection behavior.

Use a shared internal status presenter only when the two implementations actually
need it. Do not introduce a public status-control inheritance hierarchy now.

### 4.5 NumericInput

Propose `NumericInput : NumericUpDown`, adding `Unit` and `Label` and supplying
Dialarium control themes. Preserve native `decimal? Value`, `decimal Minimum`,
`Maximum`, `Increment`, `IsReadOnly`, `FormatString`, `NumberFormat`,
`ParsingNumberStyle`, and validation/binding behavior. Defaults: null value,
native decimal bounds, increment 1, editable, and display format `F2`.

This deliberately differs from telemetry's `double`: decimal is appropriate
for edited setpoints and avoids binary step drift. Decimal/double conversion
belongs explicitly in the application's view model, not an implicit cast in
the control. Do not introduce a second double-based editor.

- Precision is configured using `FormatString` (`F0`, `F2`, etc.); do not add a
  redundant `Precision` property with conflicting precedence. Display precision
  is not quantization. Document applications' responsibility to validate or
  round setpoints when exact decimal-place restrictions are required.
- Preserve native bound-relationship coercion and spinner limits. Do not assume
  the native `Value` setter always clamps: its default coercion hook returns the
  supplied value. With `ClipValueToMinMax=false`, typed out-of-range input is
  rejected, but programmatic out-of-range values require visible validation
  rather than silently altering a binding. Explicit clipping remains opt-in.
- Require a positive `Increment`; report zero/negative configuration as invalid
  rather than allowing reversed or ineffective spin behavior. This is a
  deliberate validation addition to the native editor contract.
- Preserve text editing, selection, clipboard, IME, focus, spin interaction, and
  the native range-value automation provider. Add unit text outside editable
  numeric text; do not make a parser strip arbitrary unit suffixes.
- Support Tab/Shift+Tab, arrow increment/decrement, text commit, and native
  platform editing shortcuts. Do not install global key handlers. Verify Enter,
  focus loss, partial edits, and mouse-wheel behavior before documenting them.
- Show binding and text-entry errors with `DataValidationErrors`, an error mark,
  and accessible help, never with color alone.

**Implementation risk to resolve before this control is accepted:** the inspected
native parser catches failed conversions internally and disables spinning.
Derivation alone is not evidence that Dialarium's explicit invalid-edit
presentation is satisfied. Verify the public/protected extension points with
headless tests, and add narrowly scoped error presentation if necessary. Do not
copy Avalonia's text editor or use reflection into private members. If the
contract cannot be achieved cleanly, return the editor design for review.
[Sources 12-13](#14-primary-sources)

### 4.6 Proposed usage examples

These fragments describe the proposed API, not currently compilable installation
instructions. Examples with bindings will specify a typed view model in their
eventual complete sample views. `d` denotes `Dialarium.Avalonia.Controls`.

```xml
<d:RadialGauge Label="Line pressure" Minimum="0" Maximum="16"
               Value="{Binding Pressure}" Unit="bar" FormatString="F2"
               Quality="{Binding PressureQuality}"
               Ranges="{Binding PressureRanges}" />

<d:LinearGauge Label="Reservoir level" Minimum="0" Maximum="100"
               Value="{Binding Level}" Unit="%" TargetValue="80"
               Orientation="Vertical" />

<d:DigitalDisplay Label="Spindle speed" Value="{Binding Speed}"
                  Unit="rpm" FormatString="F0" DisplayStyle="Panel" />

<d:StatusIndicator Label="Drive ready" State="Normal" />

<d:ConnectionStatus State="{Binding Connection}" ShowStatusText="True" />

<d:NumericInput Label="Pressure setpoint" Minimum="0" Maximum="16"
                Value="{Binding PressureSetpoint, Mode=TwoWay}"
                Increment="0.05" FormatString="F2" Unit="bar" />
```

## 5. Rendering, updates, and animation

### Hybrid rendering, not an entirely custom canvas

| Control | Rendering strategy |
| --- | --- |
| RadialGauge | Lookless outer control; cached scale/bands drawing primitive; separate dynamic fill/needle primitive; native text for central value, label, and quality. |
| LinearGauge | Same behavior base, separate linear geometry; cached scale/bands plus dynamic fill/target presentation and native text. |
| DigitalDisplay | Native text and templated surfaces, not custom glyph rasterization. |
| StatusIndicator / ConnectionStatus | Small templated trees with vector geometry and text; no per-frame draw loop for static states. |
| NumericInput | Native editor/spinner behavior with a custom template; no custom keyboard or text-rendering engine. |

Expose only the minimal rendering primitives necessary for consumers to build
replacement gauge templates. Put these in `Dialarium.Avalonia.Primitives`;
document their property contract as public API. Geometry builders and cache
objects remain internal. Built-in renderers receive brush, thickness, font,
angle, range, and layout inputs through properties. They never select a theme
by name or embed palette colors.

Use `DrawingContext` and vector geometry; do not use `ICustomDrawOperation`,
direct Skia calls, unsafe buffers, cached bitmap scaling, or custom composition
visuals unless a measured problem justifies their lifecycle and platform cost.

### Cache and invalidation boundaries

| Change | Necessary work |
| --- | --- |
| Value | Update raw/derived reading state and threshold selection; invalidate dynamic drawing; format text only when needed. Do not rebuild scale geometry. |
| Bounds, angles, tick configuration, range edits | Rebuild affected scale/band geometry and cached tick layouts. |
| Size, font, DPI/render scaling, culture, label format | Rebuild dependent layouts/geometry. Include all these inputs in cache keys. |
| Brush/resource/theme change | Refresh drawing resources; rebuild geometry only if shape/dimensions changed. |
| Quality/status | Update glyph/text/pseudoclasses immediately; invalidate only affected layers. |

Keep caches bounded and per instance; do not retain all historical sizes or
values. Dispose disposable text layouts when replaced. No LINQ, string
formatting, resource lookup, collection enumeration, or needless geometry
allocation inside `Render`. Use Avalonia immutable resource types where
appropriate; there is no assumption of WPF `Freezable.Freeze()`.

`AffectsRender` and property-change handling must distinguish render from layout.
Changing the displayed string can legitimately remeasure its text element;
reserve numeric space to reduce jitter rather than promise zero layout work.
Separate static/dynamic drawing primitives avoid rebuilding scale commands for
every value update, but do not claim they eliminate GPU redraw or guarantee a
particular compositor cache policy.

### High-frequency contract

Controls accept UI-thread-bound values. They do not accept worker-thread
mutation, create a worker per instrument, post a dispatcher callback per sample,
or queue a history of readings.

Property changes update logical state immediately. Rendering can coalesce to
the newest visual state at the next framework frame. This does **not** make
thousands of property notifications free. Host-side acquisition should publish
latest-value snapshots at a suitable display rate, with aggregation/history
handled outside the controls. If transient peaks or alarms must not be lost,
the host must evaluate/retain them before visual sampling.

### Motion without falsifying the measurement

Use an Avalonia `DoubleTransition` on an internal visual-progress styled
property, not on the public `Value`. No per-control timers. Raw text,
thresholds, quality, and automation state update immediately.

Animation is off by default. When enabled, use a short monotonic transition,
retarget from the current visual position, and never queue transitions. Snap on
invalid data, bounds changes, detachment, or motion disablement. Continuous
high-rate feeds should keep interpolation disabled; repeated retargeting can
otherwise introduce visual lag and must be measured.

Provide a theme-level reduced-motion resource and per-control opt-out; consult
platform preferences where Avalonia exposes them, without claiming equivalent
OS support everywhere. Dispose/cancel transition-related subscriptions on
detachment. No bounce, spring, flashing critical values, or decorative polling.
[Source 14](#14-primary-sources)

## 6. Theme architecture and customization

There are **two independent choices**:

1. Design family: Modern, Industrial, or Classic.
2. Native Avalonia theme variant: Light, Dark, or system default.

Support all six family/variant combinations. Do not encode family choice by
misusing Light/Dark, and do not replace the consumer application's base theme.

### Resource layout and switching

Propose a small `DialariumTheme : Styles` loader with a `Palette` enum property.
It installs stable selectors for Dialarium controls and one active palette
resource dictionary. Each palette contains:

- Semantic tokens and Light/Dark `ThemeDictionaries`, with an explicit default.
- A `ControlTheme` for every Dialarium control.
- Shared resource references for reusable template portions.

Stable selectors set each control's `Theme` through a `DynamicResource`, for
example the key `Dialarium.ControlTheme.RadialGauge`. Changing `Palette`
replaces the loader's single active dictionary; the dynamic resource supplies a
different `ControlTheme`. Do not accumulate ordinary styles on every switch.
This explicit resource reference avoids relying on untested implicit theme
lookup refresh behavior.

Local `Theme` assignment wins and supports completely replacement templates.
Theme-dependent brushes/dimensions use `DynamicResource`; theme dictionaries
must not be read with `StaticResource`. Structural, invariant resources can use
`StaticResource`.

Use `RequestedThemeVariant` on an Application, TopLevel, or `ThemeVariantScope`
for brightness. Put a separate `DialariumTheme` instance in a gallery subtree's
styles/resources for side-by-side palette comparison. Do not share a mutable
loader across different style owners.

**Foundation acceptance test:** switch every palette and brightness combination
repeatedly, including two differently scoped galleries, and verify that
templates, tokens, local overrides, and subscriptions all update correctly.
This mechanism is proposed, not already proven by implementation.

### Customization ladder

1. Set a control property for a single instance: brush, thickness, padding,
   corner radius, font, value size, tick density, or threshold configuration.
2. Override a semantic resource in the nearest scope for application/subtree
   consistency.
3. Apply a native `Style` to a control type or class.
4. Assign or derive a `ControlTheme` to replace visual structure.

Suggested stable keys include `Dialarium.Surface.Control`,
`Dialarium.Text.Primary`, `Dialarium.Text.Secondary`,
`Dialarium.Accent.Brush`, `Dialarium.State.Warning`,
`Dialarium.State.Critical`, `Dialarium.Focus.Brush`,
`Dialarium.Instrument.TrackThickness`, and `Dialarium.Motion.Reduced`.
Document key names as a compatibility surface.

Proposed application setup (not yet implemented):

```xml
<Application.Styles>
  <FluentTheme />
  <themes:DialariumTheme Palette="Modern" />
</Application.Styles>
```

The host may use a different native base theme. Dialarium templates must not
reference undocumented Fluent resource keys. Input templates may use native
editor/spinner controls whose styles are supplied by the host; test with both
Fluent and Simple base themes. [Sources 4-6](#14-primary-sources)

## 7. Design system and visual direction

### Three distinct compositions

| Dimension | Modern | Industrial | Classic |
| --- | --- | --- | --- |
| Character | Quiet, precise, premium instrumentation | Dense, operational, immediately legible | Restrained professional desktop instrument |
| Gauge face | Open arc, fine ticks, spacious center readout, thin needle | Strong ticks, explicit range bands, compact numeric block, clear perimeter | Bordered dial, fine inner bezel, traditional pointer, restrained scale labels |
| Surfaces | Layered flat surfaces with subtle elevation | Flat panels, strong boundaries, no shadows | Framed fields, modest inset treatment, visible separators |
| Corners | 12 DIP panels, 6 DIP inputs | 2 DIP panels and inputs | 4 DIP panels, 2 DIP inputs |
| Density | 20 DIP card padding, 16 DIP gaps | 12 DIP padding, 8 DIP gaps | 16 DIP padding, 12 DIP gaps |
| Status | Small shaped badge with quiet backing | Explicit icon and uppercase short state text | Icon plus bordered status field |
| Motion | Restrained 120 ms visual interpolation when opted in | Immediate by default; no decorative motion | Immediate by default; optional short transition |

Industrial is not Modern recolored yellow; Classic is not a faux-metal skin.
Different templates may change composition, stroke hierarchy, spacing, and
emphasis, but share the same control behavior and drawing primitives.

### Candidate semantic colors

These are initial design values, not evidence of finished screenshots. Colors
are sRGB hex; text/status colors below are intended on `Control` surfaces.
Translucent overlays and additional surfaces need their own contrast checks.

| Token | Modern light | Modern dark | Industrial light | Industrial dark | Classic light | Classic dark |
| --- | --- | --- | --- | --- | --- | --- |
| Canvas | `#F3F6FB` | `#0B1220` | `#E9EDF0` | `#0A0D0F` | `#EDECE8` | `#202327` |
| Control | `#FFFFFF` | `#141E30` | `#FFFFFF` | `#10171B` | `#FAF9F5` | `#292E34` |
| Raised | `#EAF0F8` | `#1D2A40` | `#DDE5EA` | `#19232A` | `#E2E4E7` | `#343B43` |
| Border | `#738299` | `#43536B` | `#56636B` | `#84939A` | `#767C85` | `#8E99A7` |
| Text primary | `#152238` | `#F2F6FC` | `#0B1419` | `#F7FAFC` | `#252B33` | `#F4F2ED` |
| Text secondary | `#52627A` | `#A6B4C8` | `#354651` | `#C1CDD2` | `#505B68` | `#C5CBD2` |
| Accent / focus | `#005F87` | `#63D2F2` | `#004E70` | `#6BDFFF` | `#275B8C` | `#A7C6EB` |
| Normal | `#116B4B` | `#6DDFB0` | `#175E32` | `#83EDA3` | `#2C6440` | `#A1D5A8` |
| Warning | `#875600` | `#FFD07A` | `#704600` | `#FFE45C` | `#805A15` | `#EED094` |
| Critical / error | `#B0253B` | `#FF8892` | `#9F1725` | `#FF9898` | `#9E3939` | `#F2AAAA` |
| Unknown | `#685093` | `#B5A9DF` | `#53417D` | `#C4B6FF` | `#625075` | `#CABADA` |

Do not use the subtle Modern border as the sole input boundary or focus mark.
Functional marks use a contrasting semantic brush. Target at least 4.5:1 for
normal text and 3:1 for large text, focus indicators, and essential graphics;
validate the actual foreground/background pairs, not just palette swatches.

Phase 1 calculation checked primary/secondary text, accent, normal, warning,
critical, and unknown against each opaque Control surface. Using linearized
sRGB relative luminance and `(lighter + 0.05) / (darker + 0.05)`, the minimum
ratios were:

| Variant | Lowest checked contrast |
| --- | --- |
| Modern light / dark | 6.20:1 / 7.30:1 |
| Industrial light / dark | 7.83:1 / 8.79:1 |
| Classic light / dark | 5.88:1 / 7.24:1 |

These are palette calculations only, not rendered-UI or accessibility sign-off.
They exclude borders, other surfaces, transparency, and disabled treatments.

### Typography, spacing, depth, and sizing

- Use the platform UI font through a replaceable `Dialarium.FontFamily` resource.
  Prefer tabular number features when supported; provide a configurable
  measurement font fallback and reserve sign/decimal space.
- Candidate type scale in DIPs: 12 secondary labels, 14 body, 16 section text,
  24 headings, 40 primary readouts. Tick labels never fall below 11 at supported
  sizes; elide intermediate labels instead of making them illegible.
- Spacing scale: 4, 8, 12, 16, 20, 24, 32. Use a consistent label-to-unit
  relationship and baseline alignment; do not add ornamental separators.
- Borders are normally 1 DIP, 2 DIP for operational emphasis and focus.
  Align straight strokes to device pixels where appropriate without rounding
  the entire circular geometry.
- Modern card elevation may use a quiet 0/2/8 DIP shadow with low opacity;
  Industrial uses none; Classic uses a restrained inset boundary. No animated
  blur, per-tick shadows, glowing needles, or heavy full-window transparency.
- Initial gauge review sizes: radial 160, 240, 360 DIPs; linear 240x72 and
  72x240. These are review targets, not forced Width/Height values.
- Below 160 DIPs, radial gauges enter a documented compact presentation. Test
  zero and constrained sizes without exceptions; gracefully clip/omit
  decoration, never display a different numeric reading to make it fit.
- Input hit targets are at least 32x32 DIPs for desktop, with an opt-in spacious
  density of 40 DIPs. Dense themes cannot remove keyboard focus affordances.

### Interaction and engineering-state vocabulary

Non-interactive gauges do not brighten on hover as if clickable. Interactive
inputs have explicit normal, pointer-over, pressed, focus-visible, read-only,
disabled, and invalid states. Focus is a 2 DIP ring with separation from the
component edge. Disabled presentation retains readable state text; it must not
hide alarms through blanket low opacity.

Normal = check; warning = triangle/exclamation; critical = octagonal/error mark;
unknown = question; disabled = slash; stale = clock; uncertain = distinct
uncertainty mark. Shape plus text must survive grayscale. Bands retain labels
or an accessible legend, not color-only interpretation.

Status changes are immediate. Optional aesthetic transitions use 120 ms,
monotonic easing; reduced motion uses zero. Do not tween alarm text, blink
critical states, or make connecting status understandable only through motion.

## 8. Gallery architecture and experience

The gallery is an offline product showcase, not a debug property grid.

```text
Header: Dialarium / Engineering controls for .NET. / theme / light-dark
Navigation: Overview | Instruments | Status | Inputs | Design system
Main: contextual title and description
      live specimen or dashboard
      meaningful presets and state comparisons
Inspector: curated live settings | reset
Examples: XAML | copy | accessibility and performance notes
```

Default desktop composition: 216 DIP navigation, flexible main content, 288 DIP
inspector, 24 DIP gutters. At narrow widths, collapse navigation and move the
inspector below the specimen. Keyboard focus order follows this reading order.
Use native window chrome initially rather than spend foundation effort on a
custom title bar.

The landing page shows a coherent local simulation: pressure, reservoir level,
spindle speed, drive state, connection state, and an editable setpoint.
Dedicated pages cover **all six** controls, including ConnectionStatus.

Each component page must include a polished primary specimen, edge/state
comparisons, all three palettes, Light/Dark switching, threshold/quality
examples where relevant, and a curated live editor. The editor uses strongly
typed view models, not reflection over the entire property system.

Examples are checked-in XAML resources used by the demo and compile-tested.
Show the actual example text and copy through Avalonia's clipboard service;
show a visible failure if clipboard access is unavailable. Do not generate
unverified snippets from a reflection-based serializer.

Simulation is a pure function of an explicit elapsed-time input and fixed seed.
It must support pause, reset, deterministic step, and named scenarios (normal,
warning, critical, missing, stale, over-range). A single gallery-owned display
clock updates all visible specimens at a configurable cadence; it is not shipped
inside controls. Separate logical time from scheduling so tests do not sleep.
Stop the clock when the gallery closes; detached pages must not retain
subscriptions. No network, hardware, database, or external credentials.

## 9. Testing, accessibility, and cross-platform strategy

### Automated layers

| Layer | Meaningful coverage |
| --- | --- |
| Pure engineering logic | Stable normalization at finite extremes, tick endpoints/directions, threshold membership/overlap precedence, quality/readout policy, culture formatting. Do not test enum constants or record equality as a substitute. |
| Avalonia headless | Property validation through direct assignment and bindings, invalid bounds recovery, one-way telemetry preservation, collection/item mutation, template application, local overrides, all palette/variant switches, attach/detach cleanup. |
| Editor input | Null, negative, min/max, programmatic out-of-range values, positive-step validation, decimal step, overflow, malformed/partial text, invalid culture input, commit/focus behavior, keyboard/spinner, binding validation, IME/manual follow-up. |
| Automation peers | Names, units, range/read-only roles, quality/state text, invalid and missing readings, hidden decorative children, correct notifications. |
| Actual rendering | Headless platform plus Skia and HarfBuzz; capture real pixels for each control, palette, brightness, and representative sizes/states. |
| Package consumer | Pack locally; restore a minimal independent Avalonia application from that package; build and launch it without project references or repository-relative resources. |

Use `Avalonia.Headless.XUnit`'s UI-aware tests, not ordinary tests that happen to
touch controls. Keep the default per-test isolation initially; do not opt into
shared application state or unsafe parallel UI tests to improve headline speed.
Do not confuse headless fake drawing tests with rendering tests.

Visual baselines use a pinned OS/font/rendering configuration. Record the
configuration alongside images and produce expected/actual/diff artifacts.
Start with strict geometry checks and narrowly documented antialiasing
tolerance; no blanket tolerance that hides truncated numbers or missing
markers. Baseline changes require human visual review. Separate font-sensitive
OS baselines rather than compare macOS pixels with Linux pixels.

### Required edge cases

- NaN, both infinities, finite extreme values, tiny positive spans, equal/reversed
  bounds, rapid bounds replacement, and out-of-range readings.
- Zero-size layout, very wide/tall allocations, DPI factors 1/1.25/1.5/2, long
  units/labels, negative values, grouping, and at least en-US/de-DE formatting.
- Zero minor ticks, maximum allowed tick density, negative sweep, full circle,
  reversed linear direction, target outside range, overlapping or invalid bands.
- Good/uncertain/bad/stale transitions while values continue updating; disabled
  presentation while an error is present.
- Animation interruption, disabling motion mid-transition, detach/reattach,
  palette switching during updates, and binding preservation.
- Range item removal/replacement must release handlers; repeated theme/size
  changes must not grow caches without bounds.

### Accessibility is part of each control, not a final pass

Gauges need a custom peer exposing a read-only range for usable finite values
and a textual value/unit/quality description. Do not expose fabricated finite
values for missing samples; select an appropriate text-only representation
when a numeric range provider cannot represent the state. Report the raw
reading text even when the geometric value is clamped. If a range provider
requires an in-range value, expose `EffectiveValue` there and explicitly report
the raw value and over/under-range state in its textual description; never
describe the clamped endpoint alone as the actual measurement.

Digital/status/connection controls expose text and state, not six decorative
child shapes. NumericInput retains the native editable range provider and adds
label/unit/error descriptions; verify decimal-to-automation double conversion
and null semantics rather than assuming exact decimal fidelity.

Do not make every telemetry update an assertive live-region announcement.
Current state must be available on query; announce significant state changes
politely when requested. Preserve critical-state information while avoiding
an announcement flood. Interactive inputs are keyboard reachable; passive
gauges do not add gratuitous tab stops.

### Platform evidence matrix

| Environment | Automated checks | Native/manual checks before claiming support |
| --- | --- | --- |
| Windows | Build/test/pack and headless geometry | Launch, high DPI, keyboard, Narrator/UI Automation, high-contrast settings |
| macOS | Build/test and headless geometry | ARM64 launch, Retina scaling, VoiceOver/NSAccessibility, native text editing |
| Linux | Build/test, pinned-font pixel baselines | Supported desktop backend launch, scaling, Orca/AT-SPI, system font fallback |

Use supported OS versions from Avalonia's platform support policy when defining
the CI matrix. Record exact distributions/backends and architectures actually
tested. Do not extrapolate Linux headless results to Wayland/X11 equivalence,
or macOS ARM64 results to every desktop architecture. Check x64 and ARM64
packaging/launch paths on available native runners before release claims.

The present macOS environment can establish only its own results. Windows,
Linux, and real assistive-technology sign-off remain explicit later gates.
[Sources 7, 13, 15-16](#14-primary-sources)

## 10. Benchmarking strategy and acceptance budgets

**No Dialarium benchmarks have run; there is no performance baseline yet.**
Do not publish throughput or allocation claims based on this design.

### Separate three kinds of measurement

1. **BenchmarkDotNet microbenchmarks:** normalization, tick/band generation,
   threshold evaluation, formatting, and warm-cache resource calculations.
   Include normal, dense, and extreme inputs; use `MemoryDiagnoser`.
2. **UI update benchmarks:** instantiate 1/16/64/256 controls on a correctly
   initialized UI thread, warm up templates/caches, assign changing samples, and
   report update cost and allocations separately from rendering. Avoid same-value
   assignments that bypass meaningful work.
3. **Real-window frame scenarios:** measure display-frame latency, CPU, GC,
   allocations, cache rebuilds, and input responsiveness under sustained updates.
   Headless timings cannot establish GPU or native-compositor performance.

Test 10/60/120/1000 samples per second per control, direct property delivery
versus host latest-value sampling, animation off/on, and unchanged/changing
readout text. Count applied samples and produced frames separately. At 1000 Hz,
the goal is bounded work/backlog and an accurate latest reading, not 1000
visible frames per second.

Run Release without debugger; record commit, SDK, target/runtime, OS, CPU,
architecture, memory, power mode, display refresh/scaling, backend, package
versions, warm-up, sample duration, iteration counts, and command. Report
mean/error/stddev for microbenchmarks and p50/p95/p99 for frame/update latency.
Keep allocation units explicit (bytes per operation or per second). Record
raw output and methodology with each published result.

### Initial engineering budgets, not claims

- Pure normalization/threshold helpers: 0 B per warm operation.
- A value-only update must not rebuild scale/tick geometry; test cache rebuild
  counters separately from timing.
- No framework-independent per-value timer, worker, or queued animation.
- No unbounded growth after a 10-minute repeated-update/resize/theme-switch
  soak; account for warm-up and GC before comparing retained memory.
- On the agreed reference machine, target 64 visible gauges at 60 display
  updates/second with p95 frame time within 16.7 ms and p95 input response below
  50 ms, animation off. Record misses honestly and revise the implementation
  or supported density before marketing a performance guarantee.
- Text formatting can allocate; report it separately from warm geometry rather
  than claim the entire control is allocation-free.

Choose and record the reference machine in Phase 2. Normal PR CI checks
deterministic correctness and allocation/cache invariants. Longer benchmarks
run manually or on a schedule; noisy shared-runner wall-clock comparisons
must not automatically fail unrelated PRs.

## 11. Repository, documentation, and release plan

### Foundation conventions

SDK-style projects, nullable references, implicit usings, deterministic builds,
Central Package Management, explicit package metadata, and consistent
`Dialarium.*` namespaces. Enable XML documentation and missing-public-doc
diagnostics for the shipping assembly; use existing .NET/Avalonia analyzers
before adopting a third-party style suite.

Use `.editorconfig` for formatting and meaningful analyzer severity. Avoid broad
warning suppression. Keep repository build flags out of downstream consumers'
builds. Only library projects are packable; no demo/test dependency leaks.

CI stages: locked restore after the initial dependency graph is approved,
Release build, deterministic tests, render checks on the reference environment,
and pack/package-consumer smoke test. Use least-privilege GitHub Actions
permissions and reviewed pinned action revisions. No publishing token or
automatic public-release job in foundation CI.

### Developer experience deliverables

- README with honest maturity, supported targets, install command only once a
  package exists, a minimal complete example, and a gallery entry point.
- Quick start covering namespace, theme inclusion, typed bindings, units, and
  the difference between SDK and runtime requirements.
- Component pages for all six controls: API/defaults, example, error/quality
  states, styling, keyboard/automation behavior, and performance notes.
- Theme/token reference, local overrides, custom ControlTheme example, and
  side-by-side family/variant examples.
- Cross-platform setup, runtime/native dependencies, tested OS/backend matrix,
  and offline demo instructions.
- XML API documentation shipped with the NuGet assembly. Do not add a website
  generator until it serves an actual documentation distribution need.
- CONTRIBUTING with build/test/benchmark and visual-review instructions;
  CODE_OF_CONDUCT; SECURITY with a real reporting route; CHANGELOG.
  Do not invent a security email or promise response times without agreement.

### Package review in Phase 5

Check `lib/net10.0`, XML docs, compiled Avalonia resources, package README,
MIT metadata, repository URL, symbols/source information where configured,
dependency groups, and absence of demo assets. Test installation from a local
feed in a clean consumer application on the supported platforms.

Review the public API and theme resource keys for compatibility, make the
initial semantic-version/maturity decision explicitly, and publish measured
limitations. **No NuGet publication or GitHub release without authorization.**

## 12. Incremental roadmap and review gates

| Phase | Deliverable | Exit gate |
| --- | --- | --- |
| 1: this specification | Baseline, architecture, API contracts, visual system, tests/performance plan, risks | Maintainer reviews the choices below; no foundation implementation yet. |
| 2A: build foundation | Four-project solution, SDK/CPM conventions, repository essentials, CI skeleton | Restore/build/test on net10 runtime; latest stable test bridge proven; no unwanted package dependency. |
| 2B: design foundation | Theme loader, token dictionaries, shared resources, gallery navigation/inspector shell | Six palette/variant combinations, scoped switching, local overrides, and real pixel capture validated with a minimal test specimen, not six unfinished controls. |
| 3A: RadialGauge | Reviewed API, behavior, three themes, examples, automation, tests, benchmarks, gallery | Numeric/visual/accessibility/performance acceptance and human appearance review at multiple sizes. |
| 3B: LinearGauge | Reuse proven range/quality logic; linear geometry and target marker | Same gate; reconsider only genuinely shared base members. |
| 3C: DigitalDisplay | Culture/overflow/quality behavior and three display compositions | No truncated or misleading readings; formatted/capacity cases verified. |
| 3D: StatusIndicator | Multi-state and boolean integration | Non-color semantics and automation verified in every theme. |
| 3E: ConnectionStatus | Explicit connection states and customization | Offline state transitions and reduced-motion behavior verified. |
| 3F: NumericInput | Native editor integration and engineering presentation | Editing, validation, decimal steps, keyboard, IME, and automation verified. |
| 4: refinement | Cohesion, native-platform checks, performance tuning, documentation | Full acceptance matrix; no unsupported platform or performance claims. |
| 5: release preparation | API/package/consumer audit and release notes | Clean local-package installation, documented evidence, explicit publication permission. |

ConnectionStatus is retained even though the brief's suggested implementation
order did not list it. Each control is a separate vertical slice. Do not move
to the next merely because the previous one compiles.

## 13. Technical risks and decisions for review

| Risk | Decision / mitigation |
| --- | --- |
| SDK/runtime confusion | SDK 11, target/runtime 10; local runtime installation is a foundation prerequisite, not silently bypassed. |
| Avalonia 12 drift | Use pinned public APIs and migration guidance; test v3 xUnit bridge compatibility with current stable packages before locking. |
| Misleading engineering readings | Preserve raw values; explicit missing/invalid/out-of-range states; threshold and quality independent; no hidden unit conversion. |
| Theme switching retains old styles | Stable dynamic ControlTheme references and one active palette dictionary; repeated scoped switching test is a Phase 2 gate. |
| Renderer too closed to customize | Minimal documented primitives plus templated text/chrome; public appearance properties and semantic tokens. |
| Renderer too complex to maintain | Public DrawingContext first; no renderer plug-in framework, backend hooks, or speculative GPU optimization. |
| Slow high-frequency feeds | Separate caches, coalesced rendering, host-level sampling, measurable allocation/frame scenarios; no per-sample dispatch queue. |
| Animated reading appears authoritative | Motion off by default; raw text and state immediate; snap on invalid state and document interpolation lag. |
| Numeric editor validation gaps | Native source reviewed; explicitly test invalid-edit presentation before accepting reuse; no private reflection or copied editor engine. |
| Accessibility missed by custom graphics | Peers and text semantics designed with controls; native screen-reader gates, not just headless assertions. |
| Visual inconsistency across OS/fonts | System-font review, pinned visual-test environment, per-platform checks, no claim of identical rasterization. |
| Overdesigned core | One shipping project; framework-independent helpers only where consumed; optional Measurement model deferred. |
| Scope grows before visual quality is proven | Complete one vertical slice with human visual review before adding another. |

Decisions reviewed before Phase 2:

1. Accept SDK 11 / `net10.0` / Avalonia 12.2.x as the foundation baseline.
2. Accept one shipping package and four solution projects, without a separate
   Core package or a required MVVM framework.
3. Accept raw-value preservation, application-owned freshness, and an optional
   Measurement record being deferred.
4. Accept native decimal NumericInput, native `Increment` naming, and format-based
   display precision instead of a competing precision/step API.
5. Accept the hybrid rendering strategy and six family/brightness combinations.
6. Review the visual direction and initial tokens before treating them as stable.

Unproven items remain explicit implementation gates: package restore/build,
runtime behavior, dynamic theme replacement, screen readers, actual appearance,
and performance. Phase 1 must not claim any of these are already complete.

## 14. Primary sources

Sources were consulted on 2026-11-30. Tagged source references are preferred
over assumptions based on WPF or older Avalonia examples.

1. [.NET support policy](https://dotnet.microsoft.com/en-us/platform/support/policy/dotnet-core)
   and [SDK down-level targeting](https://learn.microsoft.com/en-us/dotnet/core/porting/versioning-sdk-msbuild-vs).
2. [Avalonia stable NuGet package](https://www.nuget.org/packages/Avalonia/12.2.0).
3. [Breaking changes in Avalonia 12](https://docs.avaloniaui.net/docs/avalonia12-breaking-changes):
   framework support, binding APIs, validation, dispatchers, text shaping,
   diagnostics, clipboard, and rendering backend changes.
4. [Creating custom controls](https://docs.avaloniaui.net/docs/custom-controls).
5. [Control themes](https://docs.avaloniaui.net/docs/styling/control-themes).
6. [Theme variants and dynamic resources](https://docs.avaloniaui.net/docs/styling/theme-variants).
7. [Defining properties](https://docs.avaloniaui.net/docs/custom-controls/defining-properties).
8. [Avalonia.Desktop](https://www.nuget.org/packages/Avalonia.Desktop/12.2.0),
   [Fluent theme](https://www.nuget.org/packages/Avalonia.Themes.Fluent/12.2.0),
   and [headless xUnit dependencies](https://www.nuget.org/packages/Avalonia.Headless.XUnit/12.2.0).
9. [xunit.v3](https://www.nuget.org/packages/xunit.v3),
   [VSTest adapter](https://www.nuget.org/packages/xunit.runner.visualstudio),
   and [Microsoft.NET.Test.Sdk](https://www.nuget.org/packages/Microsoft.NET.Test.Sdk).
10. [BenchmarkDotNet](https://www.nuget.org/packages/BenchmarkDotNet).
11. [Avalonia 12.2.0 RangeBase source](https://github.com/AvaloniaUI/Avalonia/blob/12.2.0/src/Avalonia.Controls/Primitives/RangeBase.cs).
12. [Avalonia 12.2.0 NumericUpDown source](https://github.com/AvaloniaUI/Avalonia/blob/12.2.0/src/Avalonia.Controls/NumericUpDown/NumericUpDown.cs).
13. [Avalonia 12.2.0 NumericUpDown automation peer](https://github.com/AvaloniaUI/Avalonia/blob/12.2.0/src/Avalonia.Controls/Automation/Peers/NumericUpDownAutomationPeer.cs).
14. [Avalonia 12.2.0 DoubleTransition](https://github.com/AvaloniaUI/Avalonia/blob/12.2.0/src/Avalonia.Base/Animation/Transitions/DoubleTransition.cs)
    and [TransitionBase](https://github.com/AvaloniaUI/Avalonia/blob/12.2.0/src/Avalonia.Base/Animation/TransitionBase.cs).
15. [Headless xUnit setup and isolation](https://docs.avaloniaui.net/docs/testing/headless-xunit)
    and [headless drawing versus actual rendering](https://docs.avaloniaui.net/docs/testing/setting-up-the-headless-platform).
16. [Avalonia accessibility](https://docs.avaloniaui.net/docs/app-development/accessibility).
