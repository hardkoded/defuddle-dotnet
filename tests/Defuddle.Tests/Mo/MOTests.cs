// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

using Defuddle.MathMlToLatex;

namespace Defuddle.Tests.Mo;

/// <summary>
/// Maps to <c>data/usecases/mathml-to-latex-convertion/converters/mo/mo.test.ts</c>, <c>describe('MO')</c> in <c>mathml-to-latex@1.8.0</c>.
/// </summary>
public sealed class MOTests
{
    private static MathMlElement Mo(string value) => new("mo", value, [], []);

    [Theory]
    [InlineData("returns a simple operator as-is", "+", "+")]
    [InlineData("maps a known operator glyph to its command", "∑", "\\sum")]
    [InlineData("trims surrounding whitespace", "  =  ", "=")]
    public void Name(string name, string value, string expected)
    {
        Assert.NotNull(name);
        Assert.Equal(expected, new MO(Mo(value)).Convert());
    }
}
