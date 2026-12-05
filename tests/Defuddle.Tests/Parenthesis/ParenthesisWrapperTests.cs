// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

using Defuddle.MathMlToLatex;

namespace Defuddle.Tests.Parenthesis;

/// <summary>
/// Maps to <c>data/helpers/wrappers/parenthesis.test.ts</c>, <c>describe('ParenthesisWrapper')</c> in <c>mathml-to-latex@1.8.0</c>.
/// </summary>
public sealed class ParenthesisWrapperTests
{
    [Fact]
    public void WrapsAStringInAutoSizingParentheses()
    {
        Assert.Equal("\\left(x + y\\right)", new ParenthesisWrapper().Wrap("x + y"));
    }

    [Fact]
    public void WrapIfMoreThanOneCharWrapsWhenLongerThanOneCharacter()
    {
        Assert.Equal("\\left(xy\\right)", new ParenthesisWrapper().WrapIfMoreThanOneChar("xy"));
    }

    [Theory]
    [InlineData("x")]
    [InlineData("")]
    public void WrapIfMoreThanOneCharLeavesUntouchedWhenItIsAtMostOneCharacter(string value)
    {
        Assert.Equal(value, new ParenthesisWrapper().WrapIfMoreThanOneChar(value));
    }
}
