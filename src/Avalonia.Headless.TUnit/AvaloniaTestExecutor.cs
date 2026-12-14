using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using global::TUnit.Core;
using global::TUnit.Core.Interfaces;

namespace Avalonia.Headless.TUnit;

internal sealed class AvaloniaTestExecutor(TestContext context) : ITestExecutor, IHookExecutor, ITestInstanceExecutor
{
    private readonly SemaphoreSlim _operations = new(1, 1);
    private HeadlessApplication? _application;
    private List<Exception>? _cleanupErrors;
    private bool _finished;

    public int Order => 0;

    public ValueTask<object> CreateTestInstance(TestContext testContext, Func<ValueTask<object>> action, CancellationToken cancellationToken)
        => ExecuteAsync(action);

    public ValueTask SetTestInstanceProperties(TestContext testContext, Func<ValueTask> action, CancellationToken cancellationToken)
        => ExecuteAsync(action);

    public ValueTask InitializeTestInstance(TestContext testContext, Func<ValueTask> action, CancellationToken cancellationToken)
        => ExecuteAsync(action);

    public async ValueTask DisposeTestInstance(TestContext testContext, Func<ValueTask> action, CancellationToken cancellationToken)
    {
        try
        {
            await ExecuteAsync(action).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            // TUnit suppresses fixture disposal exceptions. Report them after the final attempt.
            (_cleanupErrors ??= []).Add(ex);
            throw;
        }
    }

    public ValueTask ExecuteTest(TestContext testContext, Func<ValueTask> action) => ExecuteAsync(action);
    public ValueTask ExecuteBeforeTestHook(MethodMetadata method, TestContext testContext, Func<ValueTask> action) => ExecuteAsync(action);
    public ValueTask ExecuteAfterTestHook(MethodMetadata method, TestContext testContext, Func<ValueTask> action) => ExecuteAsync(action);

    private async ValueTask ExecuteAsync(Func<ValueTask> action)
    {
        await ExecuteAsync(async () =>
        {
            await action();
            return 0;
        }).ConfigureAwait(false);
    }

    private async ValueTask<T> ExecuteAsync<T>(Func<ValueTask<T>> action)
    {
        // After a timeout, teardown must wait for the body to actually leave the UI thread.
        await _operations.WaitAsync().ConfigureAwait(false);
        try
        {
            ObjectDisposedException.ThrowIf(_finished, this);
            _application ??= HeadlessApplication.Acquire(context);
            return await _application.InvokeAsync(context, action).ConfigureAwait(false);
        }
        finally
        {
            _operations.Release();
        }
    }

    internal Task RunAsync(Func<Task> action)
    {
        var application = _application ?? throw new InvalidOperationException("No active Avalonia application for this test.");
        return application.InvokeAsync(context, async () =>
        {
            await action();
            return 0;
        });
    }

    public async ValueTask FinishAsync()
    {
        await _operations.WaitAsync().ConfigureAwait(false);
        try
        {
            _finished = true;
            var application = _application;
            _application = null;
            if (application == null)
                return;

            try
            {
                await application.ReleaseAsync(context).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                (_cleanupErrors ??= []).Add(ex);
            }

            if (_cleanupErrors != null)
            {
                var failure = new AggregateException("Avalonia headless cleanup failed.", _cleanupErrors);
                _cleanupErrors = null;
                using var current = context.MakeCurrent();
                Console.Error.WriteLine(failure);
                if (context.Execution.Result is { State: TestState.Passed, IsOverridden: false })
                    context.Execution.OverrideResult(TestState.Failed, failure.ToString());
            }
        }
        finally
        {
            _operations.Release();
        }
    }

    public ValueTask ExecuteBeforeTestDiscoveryHook(MethodMetadata method, BeforeTestDiscoveryContext context, Func<ValueTask> action) => action();
    public ValueTask ExecuteAfterTestDiscoveryHook(MethodMetadata method, TestDiscoveryContext context, Func<ValueTask> action) => action();
    public ValueTask ExecuteBeforeTestSessionHook(MethodMetadata method, TestSessionContext context, Func<ValueTask> action) => action();
    public ValueTask ExecuteAfterTestSessionHook(MethodMetadata method, TestSessionContext context, Func<ValueTask> action) => action();
    public ValueTask ExecuteBeforeAssemblyHook(MethodMetadata method, AssemblyHookContext context, Func<ValueTask> action) => action();
    public ValueTask ExecuteAfterAssemblyHook(MethodMetadata method, AssemblyHookContext context, Func<ValueTask> action) => action();
    public ValueTask ExecuteBeforeClassHook(MethodMetadata method, ClassHookContext context, Func<ValueTask> action) => action();
    public ValueTask ExecuteAfterClassHook(MethodMetadata method, ClassHookContext context, Func<ValueTask> action) => action();
}
