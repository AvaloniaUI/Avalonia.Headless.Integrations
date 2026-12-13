#if NUNIT || TUNIT

using System.Threading.Tasks;

namespace Avalonia.Headless.Integrations.UnitTests;

public class AsyncSetupTests
{
    private static int s_instanceCount;

#if TUNIT
    [Before(HookType.Test)]
#else
    [SetUp]
#endif
    public async Task SetUp()
    {
        await Task.Delay(100);
        ++s_instanceCount;
    }

#if TUNIT
    [Test, Arguments(1), Arguments(2)]
#else
    [AvaloniaTest, TestCase(1), TestCase(2)]
#endif
    public void Async_Setup_TearDown_Should_Work(int index)
    {
        AssertHelper.Equal(1, s_instanceCount);
    }

#if TUNIT
    [After(HookType.Test)]
#else
    [TearDown]
#endif
    public async Task TearDown()
    {
        await Task.Delay(100);
        --s_instanceCount;
    }
}

#endif
