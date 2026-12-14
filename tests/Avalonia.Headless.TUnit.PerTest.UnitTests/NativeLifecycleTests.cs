using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Threading;
using Microsoft.Extensions.DependencyInjection;
using TUnit.Core.Interfaces;

namespace Avalonia.Headless.Integrations.UnitTests;

[ClassConstructor<NativeLifecycleTests.Factory>]
public sealed class NativeLifecycleTests(NativeLifecycleTests.Service service) : IAsyncInitializer, IAsyncDisposable
{
    private static readonly List<string> s_events = [];
    private readonly TextBox _input = new();
    private readonly Window _window = new() { Width = 200, Height = 100 };
    private string _caption;

    [MethodDataSource(nameof(CaptionValue))]
    public required string Caption
    {
        get => _caption;
        set
        {
            Record("setter");
            _caption = value;
            _input.Text = value;
        }
    }

    public static string CaptionValue() => "Injected";

    public async Task InitializeAsync()
    {
        await Task.Yield();
        Record("initialize");
        AssertHelper.Equal(CaptionValue(), Caption);
        _window.Content = _input;
        _window.Show();
    }

    [Before(HookType.Test)]
    public void Focus()
    {
        Record("before");
        _input.Focus();
        _input.CaretIndex = _input.Text.Length;
    }

    [Test, Retry(1)]
    public async Task Retry_Preserves_The_Application_Until_Factory_Cleanup()
    {
        var context = TestContext.Current;
        AssertHelper.Same(service.Context, context);
        await Task.Run(() => context.RunOnUIThreadAsync(async () =>
        {
            await Task.Yield();
            AssertHelper.Same(context, TestContext.Current);
            Record("nested");
            _window.KeyTextInput("!");
        }));

        AssertHelper.Equal("Injected!", _input.Text);
        var resources = Application.Current.Resources;
        AssertHelper.False(resources.ContainsKey("temporary"));
        resources["temporary"] = true;
        if (context.Execution.CurrentRetryAttempt == 0)
        {
            resources["retry"] = service;
            throw new InvalidOperationException("Exercise a retry with a live factory scope.");
        }

        AssertHelper.True(resources["retry"] is Service { Disposed: false } previous && previous != service);
        resources.Remove("retry");
    }

    [After(HookType.Test)]
    public void AfterTest() => Record("after");

    public async ValueTask DisposeAsync()
    {
        await Task.Yield();
        Record("dispose");
        _window.Close();
        Application.Current.Resources.Remove("temporary");
    }

    private static void Record(string name)
    {
        Dispatcher.UIThread.VerifyAccess();
        s_events.Add(name);
    }

    public sealed class Service : IDisposable
    {
        public TestContext Context { get; } = TestContext.Current;
        public bool Disposed { get; private set; }

        public void Dispose()
        {
            Disposed = true;
            Record("scope");
        }
    }

    public sealed class Factory : IClassConstructor, ITestRegisteredEventReceiver
    {
        public int Order => 0;

        public ValueTask OnTestRegistered(TestRegisteredContext context)
        {
            s_events.Clear();
            s_events.Add("registered");
            return default;
        }

        async Task<object> IClassConstructor.Create(
            [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] Type type,
            ClassConstructorMetadata metadata)
        {
            await Task.Yield();
            Record("create");
            var application = Application.Current;
            var dispatcher = Dispatcher.UIThread;
            var provider = new ServiceCollection().AddScoped<Service>().BuildServiceProvider();
            var scope = provider.CreateAsyncScope();
            (metadata.TestBuilderContext.Events.OnDispose ??= new()).Add(async (_, test) =>
            {
                await test.RunOnUIThreadAsync(async () =>
                {
                    AssertHelper.Same(application, Application.Current);
                    AssertHelper.Same(dispatcher, Dispatcher.UIThread);
                    Record("factory");
                    await scope.DisposeAsync();
                    await provider.DisposeAsync();
                });
            }, int.MaxValue);

            return ActivatorUtilities.CreateInstance(scope.ServiceProvider, type);
        }
    }

    public sealed class Verification
    {
        [Test]
        [DependsOn<NativeLifecycleTests>(nameof(Retry_Preserves_The_Application_Until_Factory_Cleanup))]
        public void Both_Attempts_Are_Disposed_Before_The_Next_Case()
        {
            const string attempt = "create,setter,initialize,before,nested,after,dispose";
            AssertHelper.Equal($"registered,{attempt},{attempt},factory,scope,factory,scope", string.Join(",", s_events));
            AssertHelper.False(Application.Current.Resources.ContainsKey("retry"));
        }
    }
}
