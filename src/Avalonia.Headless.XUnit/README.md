# Avalonia.Headless.XUnit

Runs xUnit v3 tests on the Avalonia headless platform. Tests marked with `[AvaloniaFact]` or `[AvaloniaTheory]` run on the Avalonia UI thread, and `await` resumes on it.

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

See [Headless testing with xUnit](https://docs.avaloniaui.net/docs/testing/headless-xunit) for more.
