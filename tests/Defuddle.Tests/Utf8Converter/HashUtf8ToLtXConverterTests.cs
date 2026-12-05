// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

using Defuddle.MathMlToLatex;

namespace Defuddle.Tests.Utf8Converter;

/// <summary>
/// Maps to <c>syntax/utf8-converter.test.ts</c>, <c>describe('HashUTF8ToLtXConverter')</c> in <c>mathml-to-latex@1.8.0</c>.
/// </summary>
public sealed class HashUtf8ToLtXConverterTests
{
    private readonly HashUtf8ToLtXConverter _converter = new();

    [Theory]
    [InlineData("returns an alphanumeric character as-is", "a", "a")]
    [InlineData("returns a digit as-is", "7", "7")]
    [InlineData("maps an accented vowel to its accent command", "á", "\\acute{a}")]
    [InlineData("maps a tilde vowel to its accent command", "ã", "\\tilde{a}")]
    [InlineData(
        "maps a unicode math-alphanumeric character to its font command",
        "𝐀",
        "\\mathbf{A}"
    )]
    [InlineData("returns an unmapped symbol unchanged", "+", "+")]
    public void Name(string name, string input, string expected)
    {
        Assert.NotNull(name);
        Assert.Equal(expected, _converter.Convert(input));
    }
}
