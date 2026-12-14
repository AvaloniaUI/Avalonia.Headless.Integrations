using System;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Headless;
using Avalonia.Headless.TUnit;
using Avalonia.Threading;
using TUnit.Core.Interfaces;

[assembly: AvaloniaTest]
[assembly: AvaloniaTestIsolation(AvaloniaTestIsolationLevel.PerAssembly)]

namespace Avalonia.Headless.Integrations.UnitTests;

// This assembly and its PerTest contender run together in a child test host.
[Explicit]
public class OwnershipFixture
{
    public static Application Owner { get; private set; }
    public static Dispatcher OwnerDispatcher { get; private set; }

    [Test]
    public async Task Acquire_Shared_Application()
    {
        Owner = Application.Current;
        OwnerDispatcher = Dispatcher.UIThread;
        await ExpectRejection("Another headless fixture is still active");
        await VerifyOwner();
    }

    [After(HookType.Class)]
    public static async Task Release_Shared_Application()
    {
        // Registration cleanup has released the active fixture gate, but the assembly still owns the app.
        await ExpectRejection("Another assembly owns the shared Avalonia application");
        await OwnerDispatcher.InvokeAsync(VerifyOwner);
        await AvaloniaTestAttribute.StopSession(TestSessionContext.Current);
    }

    private static async Task VerifyOwner()
    {
        OwnerDispatcher.VerifyAccess();
        await Assert.That(Application.Current).IsSameReferenceAs(Owner);
        await Assert.That(Dispatcher.UIThread).IsSameReferenceAs(OwnerDispatcher);
    }

    private static async Task ExpectRejection(string message)
    {
        var other = TestSessionContext.Current.AllTests.Single(test =>
            test.ClassContext.AssemblyContext.Assembly != typeof(OwnershipFixture).Assembly);
        var executor = (ITestExecutor)other.Execution.CustomHookExecutor;
        try
        {
            await executor.ExecuteTest(other, () => throw new Exception("The competing assembly entered the dispatcher."));
        }
        catch (InvalidOperationException ex) when (ex.Message.Contains(message))
        {
            return;
        }

        throw new Exception("Expected the competing assembly to be rejected.");
    }
}
