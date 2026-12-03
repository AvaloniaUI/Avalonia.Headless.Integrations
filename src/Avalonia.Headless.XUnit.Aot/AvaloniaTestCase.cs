using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Xunit.Sdk;
using Xunit.v3;

namespace Avalonia.Headless.XUnit;

/// <summary>
/// Wraps a test case created by xunit, and runs its tests on the Avalonia UI thread.
/// </summary>
internal sealed class AvaloniaTestCase(ICodeGenTestCase inner)
    : CodeGenTestCaseBase(
        inner.DisableParallelization,
        inner.Explicit,
        inner.SkipExceptions,
        inner.SkipReason,
        inner.SkipUnless,
        inner.SkipWhen,
        inner.SourceFilePath,
        inner.SourceLineNumber,
        inner.TestCaseDisplayName,
        inner.TestMethod,
        inner.Timeout,
        inner.Traits,
        inner.UniqueID),
    ISelfExecutingCodeGenTestCase
{
    public override ValueTask<IReadOnlyCollection<ICodeGenTest>> CreateTests() => inner.CreateTests();

    public override void PreInvoke() => inner.PreInvoke();

    public override void PostInvoke() => inner.PostInvoke();

    public async ValueTask<RunSummary> Run(
        ExplicitOption explicitOption,
        IMessageBus messageBus,
        ExceptionAggregator aggregator,
        CancellationTokenSource cancellationTokenSource,
        ParallelMode parallelMode,
        ExecutionScheduler scheduler,
        FixtureMappingManager methodFixtureMappings)
    {
        var tests = await aggregator.RunAsync(CreateTests, []);

        return AvaloniaTestExecution.RunTestCaseBlocking(() => AvaloniaTestCaseRunner.Instance.Run(
            this,
            tests,
            explicitOption,
            messageBus,
            aggregator,
            cancellationTokenSource,
            parallelMode,
            scheduler,
            methodFixtureMappings));
    }
}
