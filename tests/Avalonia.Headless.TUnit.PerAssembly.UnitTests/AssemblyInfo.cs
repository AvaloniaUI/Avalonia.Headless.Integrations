global using Avalonia.Headless.TUnit;
using Avalonia.Headless;
using Avalonia.Headless.Integrations.UnitTests;

[assembly: AvaloniaTest]
[assembly: AvaloniaTestApplication(typeof(TestApplication))]
[assembly: AvaloniaTestIsolation(AvaloniaTestIsolationLevel.PerAssembly)]
