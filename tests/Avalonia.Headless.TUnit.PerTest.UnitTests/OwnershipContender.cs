using Avalonia.Threading;

namespace Avalonia.Headless.Integrations.UnitTests;

[Explicit]
public class OwnershipContender
{
    [Test]
    [DependsOn<OwnershipFixture>(nameof(OwnershipFixture.Acquire_Shared_Application))]
    public void Acquire_After_Owner_Stops()
    {
        Dispatcher.UIThread.VerifyAccess();
        AssertHelper.NotNull(OwnershipFixture.Owner);
        AssertHelper.NotNull(Application.Current);
        AssertHelper.NotSame(OwnershipFixture.Owner, Application.Current);
        AssertHelper.NotSame(OwnershipFixture.OwnerDispatcher, Dispatcher.UIThread);
    }
}
