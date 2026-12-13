using System;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Threading;

namespace Avalonia.Headless.Integrations.UnitTests;

public class CleanupTests
{
    // Observe the final runner result, including errors raised after the body has passed.
    [Test, Arguments("dispose"), Arguments("dispatcher")]
    public async Task Cleanup_Failure_Fails_The_Case_And_Allows_Recovery(string stage, CancellationToken cancellationToken)
    {
        var start = new ProcessStartInfo("dotnet")
        {
            ArgumentList = { typeof(CleanupTests).Assembly.Location, "--treenode-filter", "/*/*/CleanupFixture/*" },
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false
        };
        start.Environment["AVALONIA_HEADLESS_FAIL"] = stage;
        if (Environment.GetCommandLineArgs().Contains("--reflection"))
            start.ArgumentList.Add("--reflection");

        using var process = Process.Start(start);
        var stdout = process.StandardOutput.ReadToEndAsync(cancellationToken);
        var stderr = process.StandardError.ReadToEndAsync(cancellationToken);
        try
        {
            await process.WaitForExitAsync(cancellationToken).WaitAsync(TimeSpan.FromSeconds(45), cancellationToken);
        }
        finally
        {
            if (!process.HasExited)
                process.Kill(entireProcessTree: true);
        }

        var log = await stdout + await stderr;
        AssertHelper.True(process.ExitCode == 2 && log.Contains($"failure in {stage}") &&
            log.Contains("failed: 1") && log.Contains("succeeded: 1"), log);
    }
}

[Explicit]
public class CleanupFixture : IAsyncDisposable
{
    private static Application s_failed;
    private static string Stage => Environment.GetEnvironmentVariable("AVALONIA_HEADLESS_FAIL");

    [Test]
    public void First_Case()
    {
        s_failed = Application.Current;
    }

    public async ValueTask DisposeAsync()
    {
        await Task.Yield();
        Dispatcher.UIThread.VerifyAccess();
        if (s_failed == Application.Current)
        {
            if (Stage == "dispose")
                throw new InvalidOperationException("failure in dispose");
            if (Stage == "dispatcher")
                Dispatcher.UIThread.Post(() => throw new InvalidOperationException("failure in dispatcher"), DispatcherPriority.SystemIdle);
        }
    }

    [Test]
    [DependsOn(nameof(First_Case), ProceedOnFailure = true)]
    public void Next_Case()
    {
        Dispatcher.UIThread.VerifyAccess();
        AssertHelper.NotNull(s_failed);
        AssertHelper.NotSame(s_failed, Application.Current);
    }
}
