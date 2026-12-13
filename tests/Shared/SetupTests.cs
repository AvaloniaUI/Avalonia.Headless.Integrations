using System;
using Avalonia.Threading;

namespace Avalonia.Headless.Integrations.UnitTests;

public class SetupTests
#if XUNIT || TUNIT
    : IDisposable
#endif
{
    private static int s_instanceCount;
    private Application _setupApp;

#if NUNIT
    [SetUp]
    public void SetUp()
#elif XUNIT || TUNIT
    public SetupTests()
#endif
    {
        Dispatcher.UIThread.VerifyAccess();
        _setupApp = Application.Current;
        ++s_instanceCount;
    }

#if NUNIT
    [AvaloniaTest, TestCase(1), TestCase(2)]
#elif XUNIT
    [AvaloniaTheory, InlineData(1), InlineData(2)]
    [System.Diagnostics.CodeAnalysis.UnconditionalSuppressMessage(
        "Usage",
        "xUnit1026:Theory methods should use all of their parameters",
        Justification = "Used to run the test several times")]
#elif TUNIT
    [Test, Arguments(1), Arguments(2)]
#endif
    public void Setup_TearDown_Should_Work(int index)
    {
        AssertHelper.Equal(1, s_instanceCount);
    }

#if NUNIT
    [AvaloniaTest]
#elif XUNIT
    [AvaloniaFact]
#elif TUNIT
    [Test]
#endif
    public void Setup_Runs_In_The_Same_Application_As_Test()
    {
        AssertHelper.True(_setupApp is TestApplication, "Setup should run inside the TestApplication.");
        AssertHelper.Same(_setupApp, Application.Current);
    }

#if NUNIT
    [TearDown]
    public void TearDown()
#elif XUNIT || TUNIT
    public void Dispose()
#endif
    {
        Dispatcher.UIThread.VerifyAccess();
        AssertHelper.Same(_setupApp, Application.Current);
        --s_instanceCount;
    }
}
