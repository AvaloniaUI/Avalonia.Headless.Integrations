#if TUNIT
using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Xml.Linq;
using Avalonia.Threading;

namespace Avalonia.Headless.Integrations.UnitTests;

public class CleanupTests
{
    // Observe the final runner result, including errors raised after the body has passed.
    [Test, Arguments("dispatcher"), Arguments("pending"), Arguments("exit"), Arguments("shutdown")]
#if PERTEST
    [Arguments("dispose")]
#endif
    public async Task Cleanup_Failure_Fails_The_Case_And_Allows_Recovery(string stage, CancellationToken cancellationToken)
    {
        var (exitCode, log, results) = await RunChild("CleanupFixture", stage, cancellationToken);
        var message = stage is "exit" or "shutdown" ? "dispatcher stopped unexpectedly" : $"failure in {stage}";
        AssertHelper.True(exitCode == 2 && log.Contains(message), log);
        AssertHelper.Equal(2, results.Length);
        AssertHelper.Equal("Failed", Outcome(nameof(CleanupFixture.First_Case)));
        AssertHelper.Equal("Passed", Outcome(nameof(CleanupFixture.Next_Case)));

        string Outcome(string name) => results.Single(x => x.Attribute("testName").Value.Contains(name)).Attribute("outcome").Value;
    }

    [Test, NotInParallel("database")]
    public void Keyed_Test_Keeps_Global_Exclusion()
    {
        Dispatcher.UIThread.VerifyAccess();
        var constraints = TestContext.Current.Parallelism.Constraints.OfType<NotInParallelConstraint>().ToArray();
        AssertHelper.Equal(0, constraints.First().NotInParallelConstraintKeys.Count);
        AssertHelper.True(constraints.Any(c => c.NotInParallelConstraintKeys.Contains("database")));
    }

    [Test]
    public async Task Conflicting_Schedules_Are_Rejected(CancellationToken cancellationToken)
    {
        var (exitCode, log, results) = await RunChild("SchedulingFixture", null, cancellationToken);
        AssertHelper.True(exitCode == 2, log);
        AssertHelper.Equal(3, results.Length);
        AssertHelper.True(results.All(x => x.Attribute("outcome").Value == "Failed" && x.Value.Contains("requires exclusive scheduling")), log);
    }

#if PERTEST
    [Test]
    public async Task Another_Assembly_Can_Start_Only_After_The_Owner_Stops(CancellationToken cancellationToken)
    {
        var (exitCode, log, results) = await RunChild("Ownership*", null, cancellationToken);
        AssertHelper.True(exitCode == 0, log);
        AssertHelper.Equal(2, results.Length);
        AssertHelper.True(results.All(x => x.Attribute("outcome").Value == "Passed"), log);
    }
#endif

    private static async Task<(int ExitCode, string Log, XElement[] Results)> RunChild(string fixture, string stage, CancellationToken cancellationToken)
    {
        var report = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid()}.trx");
        var assembly = Path.Combine(AppContext.BaseDirectory, typeof(CleanupTests).Assembly.GetName().Name + ".dll");
        var runWithDotnet = File.Exists(assembly);
        var start = new ProcessStartInfo(runWithDotnet ? "dotnet" : Environment.ProcessPath)
        {
            ArgumentList = { "--treenode-filter", $"/*/*/{fixture}/*", "--report-trx", "--report-trx-filename", report },
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false
        };
        if (runWithDotnet)
            start.ArgumentList.Insert(0, assembly);
        start.Environment["AVALONIA_HEADLESS_FAIL"] = stage;
        if (Environment.GetCommandLineArgs().Contains("--reflection"))
            start.ArgumentList.Add("--reflection");

        using var process = Process.Start(start);
        var stdout = process.StandardOutput.ReadToEndAsync(cancellationToken);
        var stderr = process.StandardError.ReadToEndAsync(cancellationToken);
        try
        {
            await process.WaitForExitAsync(cancellationToken).WaitAsync(TimeSpan.FromSeconds(45), cancellationToken);
            var log = await stdout + await stderr;
            AssertHelper.True(File.Exists(report), log);
            var results = XDocument.Load(report).Descendants().Where(x => x.Name.LocalName == "UnitTestResult").ToArray();
            return (process.ExitCode, log, results);
        }
        finally
        {
            if (!process.HasExited)
                process.Kill(entireProcessTree: true);
            File.Delete(report);
        }
    }
}

[Explicit]
public class SchedulingFixture
{
    [Test, ParallelGroup("group")]
    public void Group() { }

    [Test, NotInParallel("early", Order = -1)]
    public void KeyedFirst() { }

    [Test, NotInParallel("late", Order = 10)]
    public void DifferentOrder() { }
}

[Explicit]
public class CleanupFixture : IAsyncDisposable
{
    private static Application s_failed;
    private static bool s_resumed;
    private static bool s_disposedAfterResume;
    private static string Stage => Environment.GetEnvironmentVariable("AVALONIA_HEADLESS_FAIL");

    [Test]
    public async Task First_Case()
    {
        s_failed = Application.Current;
        if (Stage == "pending")
        {
            Dispatcher.UIThread.Post(() => throw new InvalidOperationException("failure in pending"));
            await Dispatcher.UIThread.InvokeAsync(() => s_resumed = true, DispatcherPriority.Background);
        }
        if (Stage == "exit")
            Dispatcher.UIThread.ExitAllFrames();
        if (Stage == "shutdown")
            Dispatcher.UIThread.InvokeShutdown();
    }

    public async ValueTask DisposeAsync()
    {
        await Task.Yield();
        Dispatcher.UIThread.VerifyAccess();
        if (s_failed == Application.Current)
        {
            s_disposedAfterResume = s_resumed;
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
        if (Stage == "pending")
            AssertHelper.True(s_disposedAfterResume);
    }
}
#endif
