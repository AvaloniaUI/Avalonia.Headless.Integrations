using System;
using System.ComponentModel;

namespace Avalonia.Headless.XUnit;

/// <summary>
/// Tells xunit's analyzers that methods marked with the attribute this is applied to are tests.
/// </summary>
/// <remarks>
/// Under Native AOT, <see cref="AvaloniaFactAttribute"/> and <see cref="AvaloniaTheoryAttribute"/> can't derive from
/// xunit's own attributes. Without this, rule xUnit1013 reports them as public methods without a test attribute
/// whenever a test class also has <c>[Fact]</c> or <c>[Theory]</c> methods. The analyzer matches it by name.
/// </remarks>
[EditorBrowsable(EditorBrowsableState.Never)]
[AttributeUsage(AttributeTargets.Class, AllowMultiple = false, Inherited = false)]
public sealed class IgnoreXunitAnalyzersRule1013Attribute : Attribute;
