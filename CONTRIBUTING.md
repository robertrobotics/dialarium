# Contributing

Dialarium is in its foundation phase. Please discuss new public controls or API
changes before implementing them. The [architecture](docs/architecture.md)
describes the intended boundaries and the per-control acceptance criteria.

## Development

Use the stable .NET SDK selected by [global.json](global.json), plus a .NET 10
runtime. See [getting started](docs/getting-started.md) for platform setup.

```sh
dotnet restore Dialarium.slnx --locked-mode
dotnet build Dialarium.slnx --configuration Release --no-restore
dotnet test --project tests/Dialarium.Avalonia.Tests --configuration Release --no-build
dotnet format whitespace Dialarium.slnx --verify-no-changes --no-restore
```

Tests use xUnit with Microsoft.Testing.Platform, not VSTest. For a focused run,
use `--filter-class` with a fully qualified test class name. Do not mix the
runner's arguments with VSTest `--logger` or `--filter` arguments.

Package versions belong in [Directory.Packages.props](Directory.Packages.props).
After an intentional dependency change, run `dotnet restore Dialarium.slnx`
without locked mode and review all affected lock files. Do not update unrelated
dependencies with an otherwise small change.

## Changes and review

- Keep changes focused, with short, clear descriptions.
- Preserve primitive bindings, raw measurement values, and theme independence.
- Document public APIs with XML comments and practical examples.
- Add tests for changed behavior and edge cases, not implementation trivia.
- Inspect appearance in all three families and both brightness variants.
- Exercise keyboard interaction, focus, and constrained layouts.
- Keep external protocols, device communication, and application policy out of
  the library.

Headless rendering tests can write review images:

```sh
DIALARIUM_SCREENSHOTS="$PWD/artifacts/screenshots" dotnet test \
  --project tests/Dialarium.Avalonia.Tests --configuration Release
```

The environment-variable syntax above is for POSIX shells; in PowerShell set
`$env:DIALARIUM_SCREENSHOTS = Join-Path $PWD "artifacts/screenshots"` before running the test.
Images are review evidence, not automatically accepted golden baselines.
Font-sensitive differences need a platform-specific review.

## Performance and release discipline

See [performance methodology](docs/performance/README.md). Do not use shared CI
timings as a product performance guarantee. Separate resource lookup and theme
switching from layout, rendering, and full application responsiveness.

Local packages may be built for testing. Publishing NuGet packages, creating
GitHub releases, and changing the public compatibility policy require maintainer
approval. No workflow in this repository publishes a package.

Push a version tag such as `v0.1.0` or `v0.1.0-alpha.1` to run CI with that
version and produce a matching NuGet package in the Linux review artifact.
Tags must use `vMAJOR.MINOR.PATCH` with an optional SemVer prerelease; build
metadata is not supported. Branch and pull request builds continue to use the
version in the project file. CI does not create tags or publish releases.
