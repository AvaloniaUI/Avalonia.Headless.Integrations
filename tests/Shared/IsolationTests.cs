using System;
using System.Reflection;
using System.Runtime.CompilerServices;
using Avalonia.Threading;

namespace Avalonia.Headless.Integrations.UnitTests;

public class IsolationTests
{
    private static WeakReference<Application> s_previousAppRef;
    private static WeakReference<Dispatcher> s_previousDispatcherRef;

#if NUNIT
    [AvaloniaTheory]
    [TestCase(1), TestCase(2), TestCase(3)]
#elif XUNIT
    [AvaloniaTheory]
    [InlineData(1), InlineData(2), InlineData(3)]
    [System.Diagnostics.CodeAnalysis.UnconditionalSuppressMessage(
        "Usage",
        "xUnit1026:Theory methods should use all of their parameters",
        Justification = "Used to run the test several times with the proper isolation level")]
#elif TUNIT
    [Test, Arguments(1), Arguments(2), Arguments(3)]
#endif
    public void Application_Instance_Should_Match_Isolation_Level(int runIndex)
    {
        var currentApp = Application.Current;
        var currentDispatcher = Dispatcher.UIThread;
        AssertHelper.NotNull(currentApp);

        if (s_previousAppRef is not null && s_previousDispatcherRef is not null)
        {
            var isolationLevel =
                GetType().Assembly.GetCustomAttribute<AvaloniaTestIsolationAttribute>()?.IsolationLevel ??
                AvaloniaTestIsolationLevel.PerTest;

            if (isolationLevel == AvaloniaTestIsolationLevel.PerTest)
            {
                AssertNotReused(currentApp, currentDispatcher);
                GC.Collect();
                GC.WaitForPendingFinalizers();
                GC.Collect();

                AssertHelper.False(s_previousAppRef.TryGetTarget(out _),
                    "Previous Application instance should have been collected.");
                AssertHelper.False(s_previousDispatcherRef.TryGetTarget(out _),
                    "Previous Dispatcher instance should have been collected.");
            }
            else if (isolationLevel == AvaloniaTestIsolationLevel.PerAssembly)
            {
                AssertHelper.True(s_previousAppRef.TryGetTarget(out var previousApp),
                    "Previous Application instance should still be alive.");
                AssertHelper.True(s_previousDispatcherRef.TryGetTarget(out var previousDispatcher),
                    "Previous Dispatcher instance should still be alive.");

                AssertHelper.True(previousApp == currentApp);
                AssertHelper.True(previousDispatcher == currentDispatcher);
            }
            else
            {
                throw new InvalidOperationException($"Unknown isolation level: {isolationLevel}");
            }
        }

        s_previousAppRef = new WeakReference<Application>(currentApp);
        s_previousDispatcherRef = new WeakReference<Dispatcher>(currentDispatcher);
    }

    // Check identity while the old targets may still exist. Drop the strong locals before forcing GC.
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void AssertNotReused(Application currentApp, Dispatcher currentDispatcher)
    {
        if (s_previousAppRef.TryGetTarget(out var previousApp))
            AssertHelper.NotSame(previousApp, currentApp);
        if (s_previousDispatcherRef.TryGetTarget(out var previousDispatcher))
            AssertHelper.NotSame(previousDispatcher, currentDispatcher);
    }
}
