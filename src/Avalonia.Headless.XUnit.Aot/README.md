# Avalonia.Headless.XUnit.Aot

Runs xUnit v3 Native AOT tests on the Avalonia headless platform. Tests marked with `[AvaloniaFact]` or `[AvaloniaTheory]` run on the Avalonia UI thread, and `await` resumes on it.

This package is for test projects that use xUnit v3 4.x Native AOT (the `xunit.v3.aot.mtp-v2` package). Other xUnit v3 test projects use `Avalonia.Headless.XUnit`.

Point the test assembly at the application to start:

```csharp
[assembly: AvaloniaTestApplication(typeof(TestAppBuilder))]

public class TestAppBuilder
{
    public static AppBuilder BuildAvaloniaApp() => AppBuilder.Configure<App>()
        .UseHeadless(new AvaloniaHeadlessPlatformOptions());
}
```

Then write tests:

```csharp
public class WindowTests
{
    [AvaloniaFact]
    public void Window_Shows()
    {
        var window = new Window();
        window.Show();
        Assert.True(window.IsVisible);
    }
}
```

By default each test runs in its own application instance. To share one application across the assembly, add `[assembly: AvaloniaTestIsolation(AvaloniaTestIsolationLevel.PerAssembly)]`.

Tests are registered by a source generator in this package, the same way xUnit registers `[Fact]` and `[Theory]` under Native AOT. The rules for test methods are the same as xUnit's: for example, test classes and methods must be public, and data for theories comes from data attributes such as `[InlineData]` and `[MemberData]`.

See [Headless testing with xUnit](https://docs.avaloniaui.net/docs/testing/headless-xunit) for more.
