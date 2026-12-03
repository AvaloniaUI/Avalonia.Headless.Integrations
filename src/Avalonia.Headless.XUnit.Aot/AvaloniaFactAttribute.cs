using System;
using System.Runtime.CompilerServices;

namespace Avalonia.Headless.XUnit;

/// <summary>
/// Identifies an xunit test that starts on Avalonia Dispatcher
/// such that awaited expressions resume on the test's "main thread".
/// </summary>
/// <remarks>
/// Under Native AOT this attribute is only a marker: the Avalonia.Headless.XUnit.Aot source generator
/// reads it at compile time and registers the test.
/// </remarks>
[AttributeUsage(AttributeTargets.Method, AllowMultiple = false)]
[IgnoreXunitAnalyzersRule1013]
public sealed class AvaloniaFactAttribute(
    [CallerFilePath] string? sourceFilePath = null,
    [CallerLineNumber] int sourceLineNumber = -1)
    : AvaloniaFactAttributeBase(sourceFilePath, sourceLineNumber);

/// <summary>
/// The properties shared by <see cref="AvaloniaFactAttribute"/> and <see cref="AvaloniaTheoryAttribute"/>.
/// They match the properties of xunit's <c>[Fact]</c>.
/// </summary>
[AttributeUsage(AttributeTargets.Method, AllowMultiple = false)]
public abstract class AvaloniaFactAttributeBase : Attribute
{
    private protected AvaloniaFactAttributeBase(string? sourceFilePath, int sourceLineNumber)
    {
        SourceFilePath = sourceFilePath;
        SourceLineNumber = sourceLineNumber;
    }

    /// <summary>Gets the source file the test method is declared in.</summary>
    public string? SourceFilePath { get; }

    /// <summary>Gets the line the test method is declared on.</summary>
    public int SourceLineNumber { get; }

    /// <summary>Gets or sets whether this test runs outside of parallelization.</summary>
    public bool DisableParallelization { get; set; }

    /// <summary>Gets or sets the display name of the test.</summary>
    public string? DisplayName { get; set; }

    /// <summary>Gets or sets whether the test only runs when explicit tests are requested.</summary>
    public bool Explicit { get; set; }

    /// <summary>Gets or sets the reason the test is skipped.</summary>
    public string? Skip { get; set; }

    /// <summary>Gets or sets exception types that, when thrown, skip the test instead of failing it.</summary>
    public Type[]? SkipExceptions { get; set; }

    /// <summary>Gets or sets the type that declares <see cref="SkipUnless"/> or <see cref="SkipWhen"/>.</summary>
    public Type? SkipType { get; set; }

    /// <summary>Gets or sets a public static bool property; the test is skipped unless it returns <c>true</c>.</summary>
    public string? SkipUnless { get; set; }

    /// <summary>Gets or sets a public static bool property; the test is skipped when it returns <c>true</c>.</summary>
    public string? SkipWhen { get; set; }

    /// <summary>Gets or sets the timeout of the test, in milliseconds.</summary>
    public int Timeout { get; set; }
}
