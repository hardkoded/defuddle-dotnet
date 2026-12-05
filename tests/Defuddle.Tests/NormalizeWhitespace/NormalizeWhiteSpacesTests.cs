// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

using Sut = Defuddle.MathMlToLatex.NormalizeWhitespace;

namespace Defuddle.Tests.NormalizeWhitespace;

/// <summary>
/// Maps to <c>data/helpers/normalize-whitespace.test.ts</c>, <c>describe('normalizeWhiteSpaces')</c> in <c>mathml-to-latex@1.8.0</c>.
/// </summary>
public sealed class NormalizeWhiteSpacesTests
{
    [Theory]
    [InlineData("collapses runs of spaces", "a   b", "a b")]
    [InlineData("collapses tabs and newlines", "a\t\n  b", "a b")]
    [InlineData("leaves single spaces untouched", "a b c", "a b c")]
    [InlineData("trims nothing, only collapses", "  a  ", " a ")]
    [InlineData("handles an empty string", "", "")]
    public void NormalizeWhiteSpaces(string name, string input, string expected)
    {
        Assert.NotEmpty(name);
        Assert.Equal(expected, Sut.NormalizeWhiteSpaces(input));
    }
}
