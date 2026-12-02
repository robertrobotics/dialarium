# Performance methodology

The foundation includes BenchmarkDotNet scenarios for:

- `ResolveDarkAccent`: resolving an existing semantic resource for the dark
  variant after framework setup.
- `SwitchPalette`: replacing the active palette dictionary, cycling through
  all three families.

These measure the theme infrastructure on a headless Avalonia application.
They do **not** measure control rendering, GPU work, native compositor latency,
or high-frequency instrumentation updates.

The RadialGauge preview adds:

- `GaugeMathBenchmarks`: normalization/interpolation at extreme finite bounds,
  batched across 256 variable inputs. Results are per input, including loop and
  accumulation overhead (interpolation also scales its checksum to avoid overflow).
- `RadialGaugeBenchmarks.UpdateValues`: one changing sample applied to all
  attached, templated controls, with counts 1/16/64/256.
- `RadialGaugeBenchmarks.ReconfigureScale`: changing start angles, separately
  measuring configuration work, cached-label/geometry rebuilding, and allocation,
  including a layout flush after the entire batch.

The control harness warms layout using the headless drawing/font implementation,
without a frame clock, animation, GPU, or actual font shaping. Value updates do
not flush layout; reconfiguration explicitly does, so deferred cache rebuilding
is included rather than accidentally benchmarking invalidation alone.
It measures synchronous update/invalidation work, not rendered frame
throughput or total cost of presenting telemetry. Native frame measurements
remain pending.

## Running

Use Release, without a debugger, on .NET 10 with the SDK selected by
`global.json`:

```sh
dotnet run --project benchmarks/Dialarium.Benchmarks --configuration Release -- \
  --filter '*ThemeBenchmarks*' --job short --exporters json \
  --artifacts artifacts/benchmarks
```

Use `--filter '*RadialGaugeBenchmarks*' '*GaugeMathBenchmarks*'` for instruments.
The manual GitHub Actions workflow runs all benchmark classes and retains the output.
It is a measurement convenience, not a performance regression gate on noisy
shared hardware. No workflow publishes performance claims or releases.

For a harness-only smoke check, `--job dry` is faster but provides insufficient
samples for performance conclusions.

## Reporting

Keep the BenchmarkDotNet reports and logs together. Record the commit and
working-tree state, SDK/runtime, package versions, machine/architecture, OS,
power mode, and command. Report allocations per operation separately from
elapsed time and include uncertainty, not just a single mean.

Palette switching is an occasional configuration action and currently loads
the newly selected resource dictionary. It must not be used as a proxy for
future per-sample control update cost.

The [architecture specification](../architecture.md#10-benchmarking-strategy-and-acceptance-budgets)
defines later normalization, geometry, multiple-control, allocation, and
real-window frame scenarios. Their budgets are not achieved-results claims.

## Exploratory foundation results

Measured on 2026-11-30 from the uncommitted Phase 2 working tree based on
`7dc86e4`, not from a released version:

- Apple M5, ARM64, 10 physical/logical cores; macOS 27.2 (26B123).
- .NET SDK 11.0.100; .NET 10.0.15; concurrent workstation GC.
- Avalonia 12.2.0; BenchmarkDotNet 0.15.8.
- The command above, with `--no-restore` after a successful restore.
- ShortRun: one launch, three warm-up iterations, three measured iterations.

| Method | Mean | Error (99.9% CI half-width) | StdDev | Managed allocation/op |
| --- | ---: | ---: | ---: | ---: |
| `ResolveDarkAccent` | 39.07 ns | 1.538 ns | 0.084 ns | None reported |
| `SwitchPalette` | 5,574.86 ns | 5,993.973 ns | 328.550 ns | 13,873 B |

These are exploratory observations, not performance guarantees. Power mode and
background load were not controlled. BenchmarkDotNet could not raise process
priority (`Permission denied`); the run continued at normal priority. In
particular, the palette-switch timing has a confidence interval wider than its
mean and is too noisy for timing conclusions or comparisons. Use longer runs
on controlled hardware before making those decisions.

The generated reports and full logs remain under the ignored
`artifacts/benchmarks` directory. They are intentionally not committed as a
control-rendering performance baseline.

## Exploratory RadialGauge results

Measured on 2026-12-01 from the uncommitted preview working tree based on
`7dc86e4`, on the same hardware/SDK/runtime/packages listed above.
One launch, three warmups and three measured iterations; requested iteration
time 100 ms. Run command:

```sh
dotnet run --project benchmarks/Dialarium.Benchmarks --configuration Release -- \
  --filter '*RadialGaugeBenchmarks*' '*GaugeMathBenchmarks*' --job short \
  --iterationTime 100 --warmupCount 3 --iterationCount 3 --exporters json \
  --artifacts artifacts/benchmarks-radial
```

**Each control result is per batch of N controls, not per control or frame.**
Inputs cycle across the scale and threshold boundaries. Animation is disabled.

| Method | N | Mean (us/batch) | Error (99.9% CI half-width, us) | StdDev (us) | Managed B/batch |
| --- | ---: | ---: | ---: | ---: | ---: |
| UpdateValues | 1 | 2.489 | 2.2579 | 0.1238 | 918 |
| UpdateValues | 16 | 16.155 | 22.2244 | 1.2182 | 14,686 |
| UpdateValues | 64 | 134.700 | 52.5661 | 2.8813 | 58,368 |
| UpdateValues | 256 | 807.174 | 604.7960 | 33.1509 | 233,472 |
| ReconfigureScale | 1 | 18.555 | 0.8937 | 0.0490 | 40,178 |
| ReconfigureScale | 16 | 1,572.406 | 11,168.4887 | 612.1826 | 646,695 |
| ReconfigureScale | 64 | 6,579.852 | 46,377.7890 | 2,542.1231 | 2,586,736 |
| ReconfigureScale | 256 | 21,696.726 | 24,960.4804 | 1,368.1682 | 10,347,116 |

This short run is noisy: several confidence intervals exceed their means,
iteration durations undershot the requested minimum, and process priority
could not be raised. Power/background activity were not controlled; the Debug
gallery build also ran alongside part of this exploratory run. These figures
validate the harness and expose nonzero update allocations; they do not
establish a performance budget, scalability guarantee, or frame-rate claim.
Longer controlled runs and native rendering traces are required for decisions.

An initial single-call math harness produced below-resolution/zero estimates
and was discarded. After batching variable inputs, a separate run with the
same settings measured normalization at 0.5712 ns/input (error 0.3406 ns,
StdDev 0.0187 ns), and interpolation at 0.5784 ns/input (error 0.0099 ns,
StdDev 0.0005 ns), with no managed allocation reported. These are aggregate
amortized throughput observations, not the latency of isolated calls.

## Animation and editor follow-up

The animation fix writes the internal transition's **base target**, rather than
overriding its current animation-priority value. Real-Skia headless tests drive
render ticks and verify intermediate movement, mid-flight retargeting, and final
arrival. Logical values and status remain immediate. These integration tests
use elapsed time because Avalonia's public headless tick API does not expose
a deterministic animation clock; they are not frame-rate benchmarks.

Configuration changes now coalesce expensive static geometry/text-layout
rebuilds until arrangement. A regression test changes four scale properties
before rendering and observes one cache rebuild. Value/needle color and needle
visibility updates leave the static cache intact; cosmetic changes also preserve
an active transition. Normal per-value updates still reuse the cached scale.

Repeated the eight control benchmarks on the same machine/runtime on 2026-12-01,
using the settings above and `--filter '*RadialGaugeBenchmarks*'`.
Reports are in ignored `artifacts/benchmarks-gauge-before` and
`artifacts/benchmarks-gauge-after`. The post-change command adds `--no-build`;
BenchmarkDotNet still builds its isolated benchmark executable.

| Method | N | Mean (us/batch) | Error (99.9% CI half-width, us) | StdDev (us) | Managed B/batch |
| --- | ---: | ---: | ---: | ---: | ---: |
| UpdateValues | 1 | 0.8966 | 2.0267 | 0.1111 | 918 |
| UpdateValues | 16 | 15.1433 | 0.3954 | 0.0217 | 14,688 |
| UpdateValues | 64 | 92.9975 | 53.1867 | 2.9153 | 58,368 |
| UpdateValues | 256 | 815.0753 | 524.4307 | 28.7458 | 233,472 |
| ReconfigureScale | 1 | 18.8981 | 0.7885 | 0.0432 | 40,376 |
| ReconfigureScale | 16 | 1,497.2795 | 13,260.0633 | 726.8288 | 646,823 |
| ReconfigureScale | 64 | 6,305.3547 | 36,391.0758 | 1,994.7177 | 2,586,698 |
| ReconfigureScale | 256 | 22,227.1945 | 95,519.2484 | 5,235.7323 | 10,347,126 |

The comparable value-update scenarios retain the same allocations at N=1 and
N=256 (918 and 233,472 B/batch). They are **not allocation-free**. The baseline
reconfiguration harness did not flush layout; the corrected harness does, so
those timings are not strict before/after comparisons. Several confidence
intervals remain wider than the means, iteration times undershot 100 ms, and
background load/power were uncontrolled. No timing speedup, native frame rate,
or animated-update performance guarantee is inferred from this short run.
