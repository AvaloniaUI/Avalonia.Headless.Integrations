using System.Threading;
using System.Threading.Tasks;
using Xunit.Sdk;
using Xunit.v3;

namespace Avalonia.Headless.XUnit;

internal sealed class AvaloniaTestRunner : CodeGenTestRunnerBase<CodeGenTestRunnerContext, ICodeGenTest>
{
    public static AvaloniaTestRunner Instance { get; } = new();

    private AvaloniaTestRunner()
    {
    }

    public async ValueTask<RunSummary> Run(
        ICodeGenTest test,
        IMessageBus messageBus,
        ExplicitOption explicitOption,
        ExceptionAggregator aggregator,
        CancellationTokenSource cancellationTokenSource,
        ParallelMode parallelMode,
        ExecutionScheduler scheduler,
        FixtureMappingManager caseFixtureMappings,
        HeadlessUnitTestSession session)
    {
        await using var ctxt = new CodeGenTestRunnerContext(
            test,
            messageBus,
            explicitOption,
            aggregator,
            cancellationTokenSource,
            parallelMode,
            scheduler,
            caseFixtureMappings);
        await ctxt.InitializeAsync();

        return await AvaloniaTestExecution.RunTestOnUIThread(
            session,
            () => Run(ctxt),
            ctxt.CancellationTokenSource.Token);
    }
}
