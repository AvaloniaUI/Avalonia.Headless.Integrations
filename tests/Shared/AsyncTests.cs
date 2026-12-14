using System.Threading;
using System.Threading.Tasks;
using Avalonia.Threading;

namespace Avalonia.Headless.Integrations.UnitTests;

public class AsyncTests
{
#if NUNIT
    [AvaloniaTest]
#elif XUNIT
    [AvaloniaFact]
#elif TUNIT
    [Test]
#endif
    public async Task Async_Test_Should_Continue_On_Dispatcher_Thread()
    {
        var app = Application.Current;

        await Task.Delay(10, CancellationToken);

        Dispatcher.UIThread.VerifyAccess();
        AssertHelper.Same(app, Application.Current);
    }

#if NUNIT
    [AvaloniaTheory, TestCase(1), TestCase(10)]
#elif XUNIT
    [AvaloniaTheory, InlineData(1), InlineData(10)]
#elif TUNIT
    [Test, Arguments(1), Arguments(10)]
#endif
    public async Task Async_Theory_Should_Continue_On_Dispatcher_Thread(int delay)
    {
        var app = Application.Current;

        await Task.Delay(delay, CancellationToken);

        Dispatcher.UIThread.VerifyAccess();
        AssertHelper.Same(app, Application.Current);
    }

#if XUNIT
    // xunit can't serialize this data, so the theory is enumerated at run time instead of at discovery.
    public static TheoryData<NonSerializableDelay> NonSerializableDelays => [new NonSerializableDelay(1), new NonSerializableDelay(10)];

    public sealed record NonSerializableDelay(int Value);

    [AvaloniaTheory, MemberData(nameof(NonSerializableDelays))]
    public async Task Delay_Enumerated_Theory_Should_Continue_On_Dispatcher_Thread(NonSerializableDelay delay)
    {
        Dispatcher.UIThread.VerifyAccess();
        var app = Application.Current;

        await Task.Delay(delay.Value, CancellationToken);

        Dispatcher.UIThread.VerifyAccess();
        AssertHelper.Same(app, Application.Current);
    }
#endif

    private static CancellationToken CancellationToken =>
#if NUNIT
        TestContext.CurrentContext.CancellationToken;
#elif XUNIT
        TestContext.Current.CancellationToken;
#elif TUNIT
        TestContext.Current.Execution.CancellationToken;
#endif
}
