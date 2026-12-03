using System;
using System.Runtime.CompilerServices;

namespace Avalonia.Headless.XUnit;

/// <summary>
/// Identifies an xunit theory that starts on Avalonia Dispatcher
/// such that awaited expressions resume on the test's "main thread".
/// </summary>
/// <remarks>
/// Under Native AOT this attribute is only a marker: the Avalonia.Headless.XUnit.Aot source generator
/// reads it at compile time and registers the theory.
/// </remarks>
[AttributeUsage(AttributeTargets.Method, AllowMultiple = false)]
[IgnoreXunitAnalyzersRule1013]
public sealed class AvaloniaTheoryAttribute(
    [CallerFilePath] string? sourceFilePath = null,
    [CallerLineNumber] int sourceLineNumber = -1)
    : AvaloniaFactAttributeBase(sourceFilePath, sourceLineNumber)
{
    /// <summary>Gets or sets whether data rows are enumerated when the test runs instead of during discovery.</summary>
    public bool DisableDiscoveryEnumeration { get; set; }

    /// <summary>Gets or sets whether the data row index is included in the test display name.</summary>
    public bool IncludeTestCaseIndex { get; set; }

    /// <summary>Gets or sets whether a theory without data is skipped instead of failing.</summary>
    public bool SkipTestWithoutData { get; set; }
}
