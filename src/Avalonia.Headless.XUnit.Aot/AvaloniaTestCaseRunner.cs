using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Xunit.Sdk;
using Xunit.v3;

namespace Avalonia.Headless.XUnit;

internal sealed class AvaloniaTestCaseRunner
    : CodeGenTestCaseRunnerBase<AvaloniaTestCaseRunnerContext, ICodeGenTestCase, ICodeGenTest>
{
    public static AvaloniaTestCaseRunner Instance { get; } = new();

    private AvaloniaTestCaseRunner()
    {
    }

    public async ValueTask<RunSummary> Run(
        ICodeGenTestCase testCase,
        IReadOnlyCollection<ICodeGenTest> tests,
        ExplicitOption explicitOption,
        IMessageBus messageBus,
        ExceptionAggregator aggregator,
        CancellationTokenSource cancellationTokenSource,
        ParallelMode parallelMode,
        ExecutionScheduler scheduler,
        FixtureMappingManager methodFixtureMappings)
    {
        var session = HeadlessUnitTestSession.GetOrStartForAssembly(testCase.TestClass.Class.Assembly);

        await using var ctxt = new AvaloniaTestCaseRunnerContext(
            testCase,
            tests,
            explicitOption,
            messageBus,
            aggregator,
            testCase.TestCaseDisplayName,
            testCase.SkipReason,
            cancellationTokenSource,
            parallelMode,
            scheduler,
            methodFixtureMappings,
            session);
        await ctxt.InitializeAsync();

        return await Run(ctxt);
    }
}

internal sealed class AvaloniaTestCaseRunnerContext(
    ICodeGenTestCase testCase,
    IReadOnlyCollection<ICodeGenTest> tests,
    ExplicitOption explicitOption,
    IMessageBus messageBus,
    ExceptionAggregator aggregator,
    string displayName,
    string? skipReason,
    CancellationTokenSource cancellationTokenSource,
    ParallelMode parallelMode,
    ExecutionScheduler scheduler,
    FixtureMappingManager methodFixtureMappings,
    HeadlessUnitTestSession session)
    : CodeGenTestCaseRunnerBaseContext<ICodeGenTestCase, ICodeGenTest>(
        testCase,
        tests,
        explicitOption,
        messageBus,
        aggregator,
        displayName,
        skipReason,
        cancellationTokenSource,
        parallelMode,
        scheduler,
        methodFixtureMappings)
{
    public override ValueTask<RunSummary> RunTest(ICodeGenTest test)
        => AvaloniaTestRunner.Instance.Run(
            test,
            MessageBus,
            ExplicitOption,
            Aggregator.Clone(),
            CancellationTokenSource,
            ParallelMode,
            Scheduler,
            CaseFixtureMappings,
            session);
}
