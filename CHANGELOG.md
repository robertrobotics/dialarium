# Changelog

## Unreleased

- Added **StatusIndicator**, a status lamp for equipment and process states
  (`Unknown`, `Normal`, `Warning`, `Error`, `Disabled`) with three appearances:
  `Dot` (lamp and label), `Badge` (label and a tinted pill with the state word),
  and `Tile` (dashboard card with a detail line; warnings and errors ring the
  tile). Every state has its own lamp outline and mark (check, exclamation,
  cross, slash, question mark), lit lamps are filled and unlit ones are rings, so
  states read in grayscale and in the Night palette. `RequiresAttention` adds a
  host-owned halo for unacknowledged alarms; the lamp never blinks, and an
  optional travelling ring (`IsAnimationEnabled`) honours reduced motion.
  `StateText` supplies domain words such as `Running`; invalid or undefined bound
  states show Unknown, never the previous state. New `StatusStrings`,
  `BooleanToStatusConverter` (explicit true, false, and null states), and the
  public `StatusGlyph` primitive. The gallery's StatusIndicator page plays a
  water treatment plant overview with scenarios and acknowledgement, every state in every
  appearance, and a playground with matching XAML.
- `GaugeAlertBadge` now shares its contrast-ink logic with the status lamp; its
  rendering is unchanged.

- Added **DigitalDisplay**, a numeric readout with three compositions:
  `Panel` (label, alert badge, large number with unit, quality marker and trend,
  a sparkline of recent history with limits, setpoint, and a dashed 10 s
  projection, setpoint deviation, and status), frameless `Readout`, and one-row
  `Compact` for dense banks. Numbers use tabular figures on a shared baseline
  with their unit, stay neutral until a warning or critical range, and are
  marked beside the number when uncertain, stale (dimmed), or bad (struck
  through). A display has no scale unless `ShowScale` is set, which adds a scale
  strip and out-of-range states. `OverflowBehavior="Scientific"` falls back to
  scientific notation before the overflow marker; digits are never truncated.
  The gallery's DigitalDisplay page plays a live engine-room console and has a playground with an editor for every
  feature and the XAML that reproduces it.
- New public primitives `DigitalDisplayPresenter` and `GaugeBaselinePanel`.
  `GaugeValuePresenter` gains `FallbackText`, `MinimumFontSize`, and
  `IsOverflowing`, and measures with its `FontFeatures`. `GaugeStrings` gains
  `UncertainBadge`, `StaleBadge`, and `BadBadge`.
- The gallery's demo driver now timestamps samples for every instrument, so
  LinearGauge trails and history warm up like RadialGauge's.

- Redesigned LinearGauge the same way as RadialGauge. The new default `Rail`
  presentation draws a slim track with a neutral wedge pointer, a corridor for
  normal zones, and proximity-weighted warning and critical zones; it takes
  colour, an alert badge, and a soft glow only in alarm. **Visual change:** set
  `ValueStyle="Bar"` to keep the previous filled bar.
- LinearGauge gains the motion trail, ghost prediction (a trend vector on
  moving tapes, also across cyclic wraps), setpoint bug with tolerance corridor
  and deviation text, and history (min/max markers and a zoomed trend plot with
  setpoint and limit reference lines; a dwell ribbon on moving tapes). `Origin` grows the bar from a centre line for signed
  values, and `IsSetpointAligned` centres the scale on the setpoint.
- The insight API (`ShowTrail`, `ShowPrediction`, `Setpoint`, `ShowHistory`,
  `TimeProvider`, `ClearHistory()`, and the read-only trend, prediction,
  deviation, and alert outputs) moved from RadialGauge to `InstrumentGaugeBase`.
  Existing RadialGauge code and XAML keep working. New `AlertBrush` output: alert
  badges now take the active warning or critical colour, not the accent. New
  `GaugeHeaderPanel` primitive keeps the label centred beside the badge.
- The rate of change and prediction unwrap cyclic readings, so a heading that
  crosses north keeps a steady trend instead of flipping direction, and the
  trend vector of a fast turn is capped instead of wrapping backwards.
- Moving-tape labels slide with the scale and fade at the window's ends instead
  of popping in and out.
- Added Bow thruster, Drive power, Loop deviation, and Joint with memory linear
  looks; Battery charge keeps the Bar style. The LinearGauge Studio gains value
  presentation, origin, insight, and setpoint editors, and the Showroom uses the
  new looks.

- Prepared the repository for AI coding agents: `AGENTS.md` (also read through
  `CLAUDE.md` and `.github/copilot-instructions.md`), an `llms.txt` index, and
  `docs/ai/using-dialarium.md`, a one-page API reference with copy-ready recipes.
  A test loads every recipe and checks the entry points' links.
- Broadened the NuGet description and tags so the package is easier to find.
- Redesigned the gallery around its three jobs: presenting, configuring, and
  copying. The home page is a live **Showroom** of industry scenes (Automotive,
  Robotics, Process, Energy, Laboratory) whose instruments play Steady,
  Drifting, and Alarm scenarios, with Customize on every instrument and Copy
  scene XAML. RadialGauge gains a **Capabilities** tab that compares each
  capability with and without it on the same live signal, explains it in plain
  words, and gives its XAML. The **Studio** adds an Explain reading guide that
  states what each mark on the dial means right now, one-click scenarios, and a
  syntax-coloured XAML dock that highlights the lines an edit changed.
- New gallery visual system (deeper neutral dark mode, solid accent actions) and
  a new Monogram application icon.
- The gallery title bar now has one light/dark switch in place of the theme
  family and system/light/dark pickers, and the gallery no longer offers a
  reduced-motion option (the library's `ReducedMotion` property is unchanged).
- The Studio is simpler: **Quick setup** walks through four steps (name, scale,
  zones, and what the gauge shows) with one-click zone severities, and **All
  properties** keeps every editor one click away. Play, Step, and the scenarios
  share one transport bar under the instrument, **Smooth** sits beside
  **Explain**, and Preview motion is gone. Cards, legends, chips, and hints get
  more breathing room.
- The Showroom scales its scene to fit the window instead of clipping the
  outer instruments, and the gallery window starts no larger than the screen.
- Redesigned RadialGauge around operator cognition. The new default `Halo`
  presentation stays neutral while readings are normal and makes warning and
  critical states salient through color, shape, and text together, with an outer
  halo ring, proximity-weighted alarm zones, a motion trail, a 10 s prediction
  chevron, and rate-of-change text. **Visual change:** gauges that relied on the
  previous default now render as Halo; set `ValueStyle="Arc"` to keep the old look.
- Added setpoint support to RadialGauge: a setpoint index, tolerance window,
  deviation text, and `IsSetpointAligned` to put the setpoint at twelve o'clock.
- Added RadialGauge history: a sparkline in the dial's gap, a dwell ribbon, and
  minimum/maximum markers, all built from timestamped samples via `TimeProvider`.
- The prediction is a captioned ghost pointer, explained in the readout by
  `PredictionText` (for example "→ 44.7 in 10 s").
- The gallery opens on the Halo insight look with a replayed minute of history.
- Status text now uses readable symbols and separators ("× Critical · ✓ Good ·
  Thermal limit") instead of bracketed markers such as "[X]" and "[OK]".
- Alert badges choose legible text automatically on any fill, including
  transparent gauge faces.
- Added the red-shifted `Night` palette and the `GaugeAlertBadge` primitive.
- Added Night shift, Setpoint control, and Trend watch radial looks and an
  Insight section in the gallery inspector.
- The Touring speed and Sport tachometer gallery looks now use the Halo instead
  of the translucent sector: Touring speed adds a 70 mph limit setpoint with Over
  limit and Excess speed zones, and Sport tachometer adds a Shift zone before
  the redline.
- Refined the default Touring speed dial with a transparent, theme-adaptive face.
- Added bindable, templatable extra readout content to both gauges and a
  plain-text editor with XAML export in the gallery.
- Added airspeed tape, battery charge, reversed tank depth, and servo position
  linear examples; Touring speed is now the initial radial look.
- Replaced gallery appearance dropdowns with keyboard-accessible animated icon
  switches, including a reduced-motion option.
- Prevented moving linear tapes from showing partially clipped scale labels.
- Added an opt-in animated radial sector presentation and two original
  automotive radial presets, with inspector controls and copyable XAML.
- Added responsive industry category navigation to the radial and linear look
  galleries, with counts, keyboard selection, and reduced-motion-aware transitions.
- Redesigned the radial and linear gallery threshold legends as compact,
  responsive range cards with live severity, labels, bounds, and band colors.
- Fixed look-picker null writeback when choosing linear-only presets or switching
  gauge pages; inactive pickers no longer overwrite the active instrument look.
- Refined heading presets with framed navigation panels, compass-direction badges,
  three-digit bearings, quieter tapes, and larger-scale vertical thumbnails.
- Centered vertical LinearGauge tracks over their readouts and added clickable
  Navigation heading, Vertical level, and Vertical heading gallery examples.
- Added opt-in cyclic LinearGauge scales with wrapped readouts and range state,
  seamless repeated moving tapes, shortest-path seam animation, and XAML export.
- Added LinearGauge moving-scale mode: cached ticks, labels, and bands slide
  beneath a fixed centered pointer. Added Auto, Triangle, and Line pointer styles,
  gallery editors, and copyable XAML for both options.
- Aligned the gallery's native application icon and header mark with its violet
  branding, including theme-aware colors for the in-app mark.
- Refined LinearGauge with an accurately clipped rounded fill and a single
  foreground pointer that leaves the threshold strip unobstructed.
- Replaced the linear gallery's look dropdown with clickable, palette-scoped
  instrument preview cards, active badges, and responsive visual selection.
- Added LinearGauge with horizontal/vertical and reversed scales, threshold
  bands, range-colored bar/readout, quality and accessible status, animation,
  Modern/Industrial/Classic light/dark themes, and a live gallery playground.
- Shared instrument presentation and visual interpolation between radial and
  linear gauges without changing their public namespaces.
- Added an application icon for the gallery and screenshots to the README.
- Added linear and ease-out pointer animation options to RadialGauge and its playground.
- Added the first RadialGauge preview with configurable scales, ranges,
  quality states, optional pointer motion, and three native control themes.
- Fixed the needle's angle-dependent visible length: it now has explicit
  constant-length geometry and is not masked by the center readout.
- Redesigned the gallery with a violet/slate studio shell, a real instrument
  landing page, coordinated light/dark surfaces, and responsive comparisons.
- Reworked the playground into Reading and Appearance tabs. Every slider has
  a visible current value; gauge sliders have synchronized editable numeric
  fields. Manual edits pause playback; Reset restores the instrument.
- Replaced the gallery's tab-per-page layout with grouped, searchable
  instrument navigation (Cmd/Ctrl+K) and an instrument catalogue; removed the
  Design and Roadmap pages.
- Added eight industry looks to the RadialGauge playground that apply theme,
  scale, thresholds, and a typical reading in one click.
- Reorganized the property inspector into Reading, Scale, and Style segments
  with labelled groups.
- Refined gallery input fields with centered text, consistent light/dark
  surfaces, and clearer selection, hover, focus, validation, and disabled states.
- Fixed animated pointer retargeting when new readings arrive mid-transition;
  added a visible motion preview and editable duration to the gallery.
  Reduced motion snaps any in-flight pointer transition and disables the
  gallery's animation controls while it is on.
- Added arbitrary fractional sweep editing with explicit direction and editors
  for all gauge-specific configuration, ranges, dimensions, brushes, and messages.
- Preserved raw out-of-range readings through slider round trips, made legends
  follow edited ranges, and restored theme defaults on playground reset.
- Added `RadialGauge.ValueColoring` so the value arc and/or readout follow the
  active range's color, with `EffectiveValueBrush`/`EffectiveReadoutBrush`.
- The gallery's XAML card now shows live, ready-to-paste XAML for the current
  look and every inspector edit, replacing the static example.
- Made the gallery window chromeless: content extends into the title bar area,
  the header and sidebar act as drag areas, and Windows/Linux get built-in
  minimize, maximize, and close buttons (macOS keeps its traffic lights).
- Coalesced static rendering-cache rebuilds across configuration edits and kept
  pointer-only styling off the static scale path; documented follow-up benchmarks.
- Added the .NET 11 SDK / `net10.0` four-project foundation with Central Package
  Management and locked restores.
- Added Modern, Industrial, and Classic theme resources, each with light and
  dark variants, scoped palette switching, and opt-in native surface/action
  styles.
- Added an offline gallery shell with design comparisons, a live specimen
  editor, deterministic manual samples, navigation, and copyable XAML.
- Added xUnit headless tests using real Skia rendering and a theme benchmark
  harness.
- Added cross-platform CI, local package output, and contributor documentation.

The remaining flagship controls are not implemented. No package has been published.
