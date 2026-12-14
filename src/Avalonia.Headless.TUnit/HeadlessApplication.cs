using System;
using System.Collections.Generic;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Threading;
using global::TUnit.Core;

namespace Avalonia.Headless.TUnit;

internal sealed class HeadlessApplication
{
    private const string UnexpectedExit = "The Avalonia dispatcher stopped unexpectedly.";

    // Avalonia's UI dispatcher is process-wide. The scheduler normally excludes other tests.
    // The guard also covers other host requests while a cancelled fixture is still unwinding.
    private static readonly SemaphoreSlim s_gate = new(1, 1);
    private static HeadlessApplication? s_shared;

    private readonly AssemblyHookContext _owner;
    private readonly HeadlessUnitTestSession _session;
    private readonly TaskCompletionSource<DispatcherFrame> _ready = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly TaskCompletionSource _finished = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private List<Exception>? _postedErrors;
    private bool _stopRequested;

    private HeadlessApplication(AssemblyHookContext owner)
    {
        _owner = owner;
        var entryPoint = owner.Assembly.GetCustomAttribute<AvaloniaTestApplicationAttribute>()?.AppBuilderEntryPointType
            ?? typeof(Application);

        // A worker must not retain the requesting test's ambient execution context.
        using (ExecutionContext.SuppressFlow())
        {
            _session = HeadlessUnitTestSession.StartNew(entryPoint);
            _ = PumpAsync();
        }
    }

    public static HeadlessApplication Acquire(TestContext context)
    {
        // TUnit groups by the first NotInParallel. A later key adds no restriction to global
        // exclusion, but its Order would be lost. ParallelGroup limits exclusion to the group.
        NotInParallelConstraint? first = null;
        foreach (var constraint in context.Parallelism.Constraints)
        {
            if (constraint is NotInParallelConstraint serial)
            {
                first ??= serial;
                if (serial.NotInParallelConstraintKeys.Count == 0 ||
                    (first.NotInParallelConstraintKeys.Count == 0 && first.Order == serial.Order))
                    continue;
            }
            else if (constraint is not ParallelGroupConstraint)
                continue;

            throw new InvalidOperationException("AvaloniaTest requires exclusive scheduling. Remove ParallelGroup or the conflicting NotInParallel order.");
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
            // Dispatch's async overload waits for the task after the frame exits. Own the frame
            // so an unexpected dispatcher shutdown cannot strand a continuation on that thread.
            await _session.Dispatch(() =>
            {
                var frame = new DispatcherFrame();
                frame.Dispatcher.UnhandledException += OnUnhandledException;
                try
                {
                    _ready.TrySetResult(frame);
                    frame.Dispatcher.PushFrame(frame);
                }
                finally
                {
                    frame.Dispatcher.UnhandledException -= OnUnhandledException;
                }
                if (!_stopRequested)
                    throw new InvalidOperationException(UnexpectedExit);
            }, CancellationToken.None).ConfigureAwait(false);
            ThrowPostedErrors();
            _finished.TrySetResult();
        }
        catch (Exception ex)
        {
            _ready.TrySetException(ex);
            _finished.TrySetException(ex);
        }
    }

    private void OnUnhandledException(object? sender, DispatcherUnhandledExceptionEventArgs args)
    {
        // Keep pumping until any pending fixture operation and its teardown have completed.
        if (!args.Handled)
        {
            (_postedErrors ??= []).Add(args.Exception);
            args.Handled = true;
        }
    }

    private void ThrowPostedErrors()
    {
        if (_postedErrors != null)
            throw new AggregateException("Unhandled Avalonia dispatcher error.", _postedErrors);
    }

    public async Task<T> InvokeAsync<T>(TestContext context, Func<ValueTask<T>> action)
    {
        var frame = await _ready.Task.ConfigureAwait(false);
        if (_finished.Task.IsCompleted)
            await ThrowStoppedAsync().ConfigureAwait(false);

        var operation = frame.Dispatcher.InvokeAsync(async () =>
        {
            using (context.MakeCurrent())
            {
                var result = await action();
                if (!frame.Continue)
                    throw new InvalidOperationException(UnexpectedExit);
                return result;
            }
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
                try
                {
                    await InvokeAsync(context, () =>
                    {
                        Dispatcher.UIThread.RunJobs();
                        ThrowPostedErrors();
                        return new ValueTask<int>(0);
                    }).ConfigureAwait(false);
                }
                catch
                {
                    // A failed startup or pump cannot serve subsequent tests.
                    s_shared = null;
                    await StopAsync().ConfigureAwait(false);
                    throw;
                }
            }
            else
                await StopAsync().ConfigureAwait(false);
        }
        finally
        {
            s_gate.Release();
        }
    }

    [After(HookType.TestSession)]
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
        try
        {
            if (_ready.Task.IsCompletedSuccessfully && !_finished.Task.IsCompleted)
            {
                var frame = await _ready.Task.ConfigureAwait(false);
                frame.Dispatcher.Post(() =>
                {
                    // A queued stop can run after a test called ExitAllFrames but before PushFrame returns.
                    _stopRequested = frame.Continue;
                    frame.Continue = false;
                });
            }

            // Dispatch can finish inline on the worker. Join it from an asynchronous continuation.
            await _finished.Task.ConfigureAwait(false);
        }
        finally
        {
            await _session.DisposeAsync().ConfigureAwait(false);
        }
    }
}
