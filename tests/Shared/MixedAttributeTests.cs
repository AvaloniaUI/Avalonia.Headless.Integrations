#if XUNIT
using System.Threading;
using Avalonia.Threading;

namespace Avalonia.Headless.Integrations.UnitTests;

/// <summary>
/// A test class with both xunit's and Avalonia's attributes. Under Native AOT, xunit's source generator
/// and the Avalonia one both register this class, so this also checks that their output doesn't clash.
/// </summary>
public class MixedAttributeTests
{
    [Fact]
    public void Fact_Should_Not_Run_On_Dispatcher_Thread()
    {
        AssertHelper.False(SynchronizationContext.Current is AvaloniaSynchronizationContext);
    }

    [AvaloniaFact]
    public void AvaloniaFact_Should_Run_On_Dispatcher_Thread()
    {
        AssertHelper.True(SynchronizationContext.Current is AvaloniaSynchronizationContext);
        Dispatcher.UIThread.VerifyAccess();
    }
}
#endif
