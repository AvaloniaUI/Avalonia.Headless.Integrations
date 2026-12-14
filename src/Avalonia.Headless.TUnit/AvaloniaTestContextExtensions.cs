using System;
using System.Threading.Tasks;
using global::TUnit.Core;

namespace Avalonia.Headless.TUnit;

/// <summary>Dispatches work from code outside the fixture lifecycle, such as a factory's cleanup callback.</summary>
public static class AvaloniaTestContextExtensions
{
    /// <summary>Runs and awaits an operation on the current test's live Avalonia dispatcher.</summary>
    public static Task RunOnUIThreadAsync(this TestContext context, Func<Task> action)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(action);
        if (context.Execution.CustomHookExecutor is not AvaloniaTestExecutor executor)
            throw new InvalidOperationException("RunOnUIThreadAsync requires an active [AvaloniaTest] fixture.");
        return executor.RunAsync(action);
    }
}
