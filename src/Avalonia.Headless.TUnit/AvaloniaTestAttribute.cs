using System;
using System.Threading.Tasks;
using global::TUnit.Core;
using global::TUnit.Core.Interfaces;

namespace Avalonia.Headless.TUnit;

/// <summary>
/// Runs the fixture lifecycle, test hooks and test body on the Avalonia headless UI thread.
/// Apply to a fixture, its base class or a test assembly. Keep TUnit's normal test and data attributes.
/// </summary>
[AttributeUsage(AttributeTargets.Assembly | AttributeTargets.Class)]
public sealed class AvaloniaTestAttribute : Attribute, ITestDiscoveryEventReceiver, ITestRegisteredEventReceiver, IScopedAttribute
{
    /// <inheritdoc />
    public int Order => 0;

    /// <inheritdoc />
    public Type ScopeType => typeof(AvaloniaTestAttribute);

    /// <inheritdoc />
    public ValueTask OnTestDiscovered(DiscoveredTestContext context)
    {
        context.AddParallelConstraint(new NotInParallelConstraint([]));
        return default;
    }

    /// <inheritdoc />
    public ValueTask OnTestRegistered(TestRegisteredContext context)
    {
        var executor = new AvaloniaTestExecutor(context.TestContext);
        context.RegisterCleanup(executor.FinishAsync);
        context.SetTestExecutor(executor);
        context.SetHookExecutor(executor);
        return default;
    }

    /// <summary>Releases a shared application after TUnit finishes the session's fixtures.</summary>
    [After(HookType.TestSession)]
    public static Task StopSession(TestSessionContext context) => HeadlessApplication.StopSessionAsync(context);
}
