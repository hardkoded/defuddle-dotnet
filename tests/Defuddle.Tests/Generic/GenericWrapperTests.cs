// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

using Defuddle.MathMlToLatex;

namespace Defuddle.Tests.Generic;

/// <summary>
/// Maps to <c>data/helpers/wrappers/generic.test.ts</c>, <c>describe('GenericWrapper')</c> in <c>mathml-to-latex@1.8.0</c>.
/// </summary>
public sealed class GenericWrapperTests
{
    [Fact]
    public void WrapsAStringWithTheGivenAutoSizingDelimiters()
    {
        Assert.Equal("\\left(x + y\\right)", new GenericWrapper("(", ")").Wrap("x + y"));
    }

    [Theory]
    [InlineData("opening brace", "{", ".", "\\left\\{x\\right.")]
    [InlineData("closing brace", ".", "}", "\\left.x\\right\\}")]
    [InlineData("both braces", "{", "}", "\\left\\{x\\right\\}")]
    public void EscapesAToAValidLatexDelimiterIssue66(
        string name,
        string open,
        string close,
        string latex
    )
    {
        Assert.NotEmpty(name);
        Assert.Equal(latex, new GenericWrapper(open, close).Wrap("x"));
    }

    [Fact]
    public void MapsADoubleBarToTheNormDelimiter()
    {
        Assert.Equal("\\left\\|x\\right\\|", new GenericWrapper("||", "||").Wrap("x"));
    }

    [Theory]
    [InlineData("parallel-to glyph (U+2225)", "∥")]
    [InlineData("double vertical line glyph (U+2016)", "‖")]
    public void MapsTheToTheNormDelimiterIssue43(string name, string fence)
    {
        Assert.NotEmpty(name);
        Assert.Equal("\\left\\|x\\right\\|", new GenericWrapper(fence, fence).Wrap("x"));
    }
}
