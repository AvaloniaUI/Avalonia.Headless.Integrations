# Avalonia Headless test framework integrations

Packages that run unit tests on the [Avalonia](https://github.com/AvaloniaUI/Avalonia) headless platform, with each test running on the Avalonia UI thread:

| Package | Test framework | Documentation |
| --- | --- | --- |
| `Avalonia.Headless.XUnit` | xUnit v3 | [Headless testing with xUnit](https://docs.avaloniaui.net/docs/testing/headless-xunit) |
| `Avalonia.Headless.NUnit` | NUnit 4 | [Headless testing with NUnit](https://docs.avaloniaui.net/docs/testing/headless-nunit) |

Both packages are built on `HeadlessUnitTestSession` from the `Avalonia.Headless` package, which stays in the Avalonia repository.
These packages were built in the Avalonia repository up to version 12.2.

## Repository layout

- `src/` - the shipped packages.
- `tests/Shared/` - tests of the integrations. Each project in `tests/` compiles these sources for one test framework (`XUNIT` or `NUNIT`) and one isolation level (`PERTEST` defined or not).
- `build/` - the NUKE build that compiles, tests and packs the repository.
- `build-common/` - a submodule with the build targets, signing key and CI workflows shared by Avalonia libraries.

Tests of `Avalonia.Headless` itself, such as input, rendering and popups, stay in the Avalonia repository.

## Build

Clone with submodules (`git clone --recursive`, or `git submodule update --init` after cloning).

```
dotnet run --project build/_build.csproj
```

Locally, this builds, tests and packs, then installs the packages as version `9999.0.0-localbuild` into the local NuGet cache, so other solutions can use them without a feed.
On CI it runs the `CreateNugetPackages` target instead.

Nightly packages are versioned `12.3.999-cibuildNNNNNNN-alpha`. The release versioning has not been decided yet.

To build against a different Avalonia version, change `AvaloniaVersion` in `Directory.Build.props`. That version is also the minimum `Avalonia.Headless` version the packages depend on.
