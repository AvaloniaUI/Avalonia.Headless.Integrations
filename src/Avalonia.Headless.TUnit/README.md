# Avalonia.Headless.TUnit

Runs TUnit fixtures on the Avalonia headless UI thread. Reference `Avalonia.Headless.TUnit` and `TUnit` in your .NET 10 or later test project. The integration uses Avalonia.Headless 12.2.1 and TUnit.Core 1.92.1 or later.

```csharp
using System;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.TUnit;
using TUnit.Core;

[assembly: AvaloniaTestApplication(typeof(TestAppBuilder))]

public static class TestAppBuilder
{
    public static AppBuilder BuildAvaloniaApp() => AppBuilder.Configure<Application>()
        .UseHeadless(new AvaloniaHeadlessPlatformOptions());
}

[AvaloniaTest]
public class WindowTests : IAsyncDisposable
{
    private readonly Window _window = new();

    [Before(HookType.Test)]
    public void Show() => _window.Show();

    [Test]
    public async Task Window_Is_Visible()
    {
        await Task.Yield();
        await Assert.That(_window.IsVisible).IsTrue();
    }

    public ValueTask DisposeAsync()
    {
        _window.Close();
        return ValueTask.CompletedTask;
    }
}
```

Apply `[AvaloniaTest]` to a fixture or base class, or use `[assembly: AvaloniaTest]` for a UI test assembly. Keep TUnit's ordinary test and data attributes.

## Fixture lifetime

Construction, injected property assignment, fixture initialization, ordinary per-test hooks, the body and fixture disposal run on the same dispatcher. TUnit keeps its native class constructor and ownership of dependencies. A fixture can use `[ClassConstructor<MyFactory>]` alongside `[AvaloniaTest]`. A factory can marshal its own cleanup explicitly inside `Create`:

```csharp
metadata.TestBuilderContext.Events.OnDispose += async (_, context) =>
    await context.RunOnUIThreadAsync(async () => await scope.DisposeAsync());
```

Await all dispatched work. Discovery, data sources, shared dependencies, event receivers and broader hooks keep their TUnit execution contexts. TUnit may read injected or initializer property getters outside the dispatcher. Store their values in plain fields if setters update controls.

## Isolation and cleanup

By default each test case gets a fresh application. Retries recreate the fixture and share that case's application until final factory and data-row cleanup. Close windows and undo application changes in teardown before a retry.

Use `[assembly: AvaloniaTestIsolation(AvaloniaTestIsolationLevel.PerAssembly)]` to share an application across cases in one assembly for one run. Run unrelated assemblies in separate processes while a shared application is active.

The adapter requests exclusive scheduling. You can keep a default-order `[NotInParallel("database")]` on a method, class or assembly. The UI test still runs exclusively, even against tests using other keys. TUnit uses the first `NotInParallel` constraint for scheduling. The adapter rejects a key that takes precedence over global exclusion or specifies a different order. It also rejects `[ParallelGroup]`, which limits exclusion to the group. Avoid competing executors on these fixtures.

Fixture disposal and dispatcher failures fail an otherwise passing test. A previous failure or explicit result override takes precedence. TUnit handles errors in factory event handlers separately and can log them without failing the test. A failed application startup or dispatcher ends the shared lifetime. The next case gets a fresh application.

Cancellation is cooperative. A pending initializer or body must unwind before the dispatcher can be released. Use an external process timeout for unresponsive tests.

## Rendering and input

For the themed rendering tests, add `Avalonia.Skia` and `Avalonia.Themes.Simple` to the test project at the same version as Avalonia.Headless. Replace the app builder from the first example with this application and register it using `[assembly: AvaloniaTestApplication(typeof(TestApplication))]`.

```csharp
public class TestApplication : Application
{
    public TestApplication() => Styles.Add(new Avalonia.Themes.Simple.SimpleTheme());

    public static AppBuilder BuildAvaloniaApp() => AppBuilder.Configure<TestApplication>()
        .UseHarfBuzz()
        .UseSkia()
        .UseHeadless(new AvaloniaHeadlessPlatformOptions { UseHeadlessDrawing = false });
}
```

After showing a window, `window.CaptureRenderedFrame()` advances the render timer and returns a disposable bitmap. Capture the first frame before requesting a compositor snapshot. Close windows in teardown, especially when sharing an application.
