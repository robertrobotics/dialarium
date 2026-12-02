# Changelog

## Unreleased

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
