# Avalonia.Headless.NUnit

Runs NUnit tests on the Avalonia headless platform. Tests marked with `[AvaloniaTest]` or `[AvaloniaTheory]`, together with their `[SetUp]` and `[TearDown]` methods, run on the Avalonia UI thread, and `await` resumes on it.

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
    [AvaloniaTest]
    public void Window_Shows()
    {
        var window = new Window();
        window.Show();
        Assert.That(window.IsVisible, Is.True);
    }
}
```

By default each test runs in its own application instance. To share one application across the assembly, add `[assembly: AvaloniaTestIsolation(AvaloniaTestIsolationLevel.PerAssembly)]`.

See [Headless testing with NUnit](https://docs.avaloniaui.net/docs/testing/headless-nunit) for more.
