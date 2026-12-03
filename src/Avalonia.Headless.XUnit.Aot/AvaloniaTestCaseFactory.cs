using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Threading.Tasks;
using Xunit.Sdk;
using Xunit.v3;

namespace Avalonia.Headless.XUnit;

/// <summary>
/// Makes the test cases of an xunit test case factory run on the Avalonia UI thread.
/// </summary>
/// <remarks>
/// The Avalonia.Headless.XUnit.Aot source generator creates this for methods marked with
/// <see cref="AvaloniaFactAttribute"/> or <see cref="AvaloniaTheoryAttribute"/>,
/// wrapping the factory xunit itself would create for <c>[Fact]</c> or <c>[Theory]</c>.
/// </remarks>
[EditorBrowsable(EditorBrowsableState.Never)]
public sealed class AvaloniaTestCaseFactory(ICodeGenTestCaseFactory innerFactory) : ICodeGenTestCaseFactory
{
    /// <inheritdoc/>
    public async ValueTask<IReadOnlyCollection<ICodeGenTestCase>> Generate(
        ITestFrameworkDiscoveryOptions discoveryOptions,
        ICodeGenTestMethod testMethod,
        DisposalTracker disposalTracker)
    {
        var testCases = await innerFactory.Generate(discoveryOptions, testMethod, disposalTracker);

        // Only test cases that run tests are wrapped. Skipped test cases and those reporting
        // discovery errors don't run any test code, so xunit runs them as usual.
        return testCases
            .Select(testCase => testCase is CodeGenTestCase ? new AvaloniaTestCase(testCase) : testCase)
            .ToArray();
    }
}
