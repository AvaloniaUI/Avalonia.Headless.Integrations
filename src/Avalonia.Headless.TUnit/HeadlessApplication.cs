using System;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Threading;
using global::TUnit.Core;

namespace Avalonia.Headless.TUnit;

internal sealed class HeadlessApplication
{
    // Avalonia's UI dispatcher is process-wide. The scheduler normally excludes other tests.
    // The guard also covers other host requests while a cancelled fixture is still unwinding.
    private static readonly SemaphoreSlim s_gate = new(1, 1);
    private static HeadlessApplication? s_shared;

    private readonly AssemblyHookContext _owner;
    private readonly HeadlessUnitTestSession _session;
    private readonly TaskCompletionSource<Dispatcher> _ready = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly TaskCompletionSource _stop = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly TaskCompletionSource _finished = new(TaskCreationOptions.RunContinuationsAsynchronously);

    private HeadlessApplication(AssemblyHookContext owner)
    {
        _owner = owner;
        var entryPoint = owner.Assembly.GetCustomAttribute<AvaloniaTestApplicationAttribute>()?.AppBuilderEntryPointType
            ?? typeof(Application);

        // A worker must not retain the requesting test's ambient execution context.
        using (ExecutionContext.SuppressFlow())
            _session = HeadlessUnitTestSession.StartNew(entryPoint);

        _ = PumpAsync();
    }

    public static HeadlessApplication Acquire(TestContext context)
    {
        foreach (var constraint in context.Parallelism.Constraints)
        {
            if (constraint is ParallelGroupConstraint or NotInParallelConstraint { NotInParallelConstraintKeys.Count: > 0 })
                throw new InvalidOperationException("AvaloniaTest requires exclusive scheduling. Remove ParallelGroup and keyed NotInParallel attributes.");
        }

        if (!s_gate.Wait(0))
            throw new InvalidOperationException("Another headless fixture is still active in this process.");

        try
        {
            var owner = context.ClassContext.AssemblyContext;
            if (s_shared != null)
            {
                if (s_shared._owner != owner)
                    throw new InvalidOperationException("Another assembly owns the shared Avalonia application. Run it in a separate test process.");

                return s_shared;
            }

            var isolation = owner.Assembly.GetCustomAttribute<AvaloniaTestIsolationAttribute>()?.IsolationLevel
                ?? AvaloniaTestIsolationLevel.PerTest;
            // Keep one isolated dispatch open for the entire shared lifetime. This also resets
            // the global application when a persistent test host finishes the request.
            return isolation switch
            {
                AvaloniaTestIsolationLevel.PerAssembly => s_shared = new HeadlessApplication(owner),
                AvaloniaTestIsolationLevel.PerTest => new HeadlessApplication(owner),
                _ => throw new ArgumentOutOfRangeException(nameof(isolation))
            };
        }
        catch
        {
            s_gate.Release();
            throw;
        }
    }

    private async Task PumpAsync()
    {
        try
        {
            // Cancelling the frame can strand a continuation that needs the dispatcher for teardown.
            await _session.Dispatch(async () =>
            {
                _ready.TrySetResult(Dispatcher.UIThread);
                await _stop.Task;
                return 0;
            }, CancellationToken.None).ConfigureAwait(false);
            _finished.TrySetResult();
        }
        catch (Exception ex)
        {
            _ready.TrySetException(ex);
            _finished.TrySetException(ex);
        }
    }

    public async Task<T> InvokeAsync<T>(TestContext context, Func<ValueTask<T>> action)
    {
        var dispatcher = await _ready.Task.ConfigureAwait(false);
        if (_finished.Task.IsCompleted)
            await ThrowStoppedAsync().ConfigureAwait(false);

        var operation = dispatcher.InvokeAsync(async () =>
        {
            using (context.MakeCurrent())
                return await action();
        });

        if (await Task.WhenAny(operation, _finished.Task).ConfigureAwait(false) != operation)
            await ThrowStoppedAsync().ConfigureAwait(false);

        return await operation.ConfigureAwait(false);
    }

    private async Task ThrowStoppedAsync()
    {
        await _finished.Task.ConfigureAwait(false);
        throw new InvalidOperationException("The headless application has already stopped.");
    }

    public async Task ReleaseAsync(TestContext context)
    {
        try
        {
            if (this == s_shared)
            {
                await InvokeAsync(context, () =>
                {
                    Dispatcher.UIThread.RunJobs();
                    return new ValueTask<int>(0);
                }).ConfigureAwait(false);
            }
            else
                await StopAsync().ConfigureAwait(false);
        }
        finally
        {
            s_gate.Release();
        }
    }

    public static async Task StopSessionAsync(TestSessionContext context)
    {
        if (s_shared?._owner.TestSessionContext != context)
            return;

        await s_gate.WaitAsync().ConfigureAwait(false);
        try
        {
            if (s_shared?._owner.TestSessionContext == context)
            {
                var app = s_shared;
                s_shared = null;
                await app.StopAsync().ConfigureAwait(false);
            }
        }
        finally
        {
            s_gate.Release();
        }
    }

    private async Task StopAsync()
    {
        _stop.TrySetResult();
        try
        {
            // Dispatch can finish inline on the worker. Join it from an asynchronous continuation.
            await _finished.Task.ConfigureAwait(false);
        }
        finally
        {
            await _session.DisposeAsync().ConfigureAwait(false);
        }
    }
}
