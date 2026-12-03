# Avalonia Headless test framework integrations

Packages that run unit tests on the [Avalonia](https://github.com/AvaloniaUI/Avalonia) headless platform, with each test running on the Avalonia UI thread:

| Package | Test framework | Documentation |
| --- | --- | --- |
| `Avalonia.Headless.XUnit` | xUnit v3 | [Headless testing with xUnit](https://docs.avaloniaui.net/docs/testing/headless-xunit) |
| `Avalonia.Headless.XUnit.Aot` | xUnit v3 4.x Native AOT | [Headless testing with xUnit](https://docs.avaloniaui.net/docs/testing/headless-xunit) |
| `Avalonia.Headless.NUnit` | NUnit 4 | [Headless testing with NUnit](https://docs.avaloniaui.net/docs/testing/headless-nunit) |

All packages are built on `HeadlessUnitTestSession` from the `Avalonia.Headless` package, which stays in the Avalonia repository.
`Avalonia.Headless.XUnit` and `Avalonia.Headless.NUnit` were built in the Avalonia repository up to version 12.2.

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

To build against a different Avalonia version, change `AvaloniaVersion` in `Directory.Build.props`. That version is also the minimum `Avalonia.Headless` version the packages depend on.

## Nightly and release packages

Every push to `main` runs the [Nightly](.github/workflows/nightly.yml) workflow, which pushes packages versioned `12.3.999-cibuildNNNNNNN-alpha` to the nightly feed.

To release version `X.Y.Z`:

1. Push a branch named `release/X.Y.Z`. The branch name sets the package version, so there is no version file to update.
2. The [Release](.github/workflows/release.yml) workflow builds, tests and packs `X.Y.Z`, then its `push` job pushes the packages to the release manager feed.
   That job runs in the `release` environment, which holds the `RELEASE_MANAGER_API_KEY` secret and the `RELEASE_MANAGER_UPLOAD_URL` variable, and waits for approval if the environment requires it.

The Nightly workflow also runs on `release/*` branches, so the release packages are pushed to the nightly feed as well.
