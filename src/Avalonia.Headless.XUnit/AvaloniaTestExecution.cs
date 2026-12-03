using System;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Threading;
using Xunit.v3;

namespace Avalonia.Headless.XUnit;

/// <summary>
/// How Avalonia tests are run, shared by the reflection-based and the Native AOT integrations.
/// </summary>
internal static class AvaloniaTestExecution
{
    /// <summary>
    /// Runs a test case on a thread pool thread and blocks the calling xunit thread until it completes.
    /// </summary>
    public static RunSummary RunTestCaseBlocking(Func<ValueTask<RunSummary>> runTestCase)
    {
        // We need to block the XUnit thread to ensure its concurrency throttle is effective.
        // See https://github.com/AArnott/Xunit.StaFact/pull/55#issuecomment-826187354 for details.
        return Task.Run(async () => await runTestCase())
            .GetAwaiter()
            .GetResult();
    }

    /// <summary>
    /// Runs a test on the session's UI thread, then drains the dispatcher before returning.
    /// </summary>
    public static Task<RunSummary> RunTestOnUIThread(
        HeadlessUnitTestSession session,
        Func<ValueTask<RunSummary>> runTest,
        CancellationToken cancellationToken)
    {
        return session.Dispatch(
            async () =>
            {
                var dispatcher = Dispatcher.UIThread;
                var summary = await runTest();
                dispatcher.RunJobs();
                return summary;
            },
            cancellationToken);
    }
}
