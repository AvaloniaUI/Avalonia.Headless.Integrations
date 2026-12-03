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
#endif
    public async Task Async_Theory_Should_Continue_On_Dispatcher_Thread(int delay)
    {
        var app = Application.Current;

        await Task.Delay(delay, CancellationToken);

        Dispatcher.UIThread.VerifyAccess();
        AssertHelper.Same(app, Application.Current);
    }

    private static CancellationToken CancellationToken =>
#if NUNIT
        TestContext.CurrentContext.CancellationToken;
#elif XUNIT
        TestContext.Current.CancellationToken;
#endif
}
