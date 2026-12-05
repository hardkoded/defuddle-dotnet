// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

namespace Defuddle.Tests.LineThickness;

/// <summary>
/// Maps to <c>data/usecases/mathml-to-latex-convertion/converters/mfrac/line-thickness.test.ts</c>, <c>describe('LineThickness')</c> in <c>mathml-to-latex@1.8.0</c>.
/// </summary>
public sealed class LineThicknessTests
{
    private static string? ToLatex(string? raw) =>
        new Defuddle.MathMlToLatex.LineThickness(raw).ToLatex();

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("medium")]
    [InlineData("1")]
    [InlineData("1.0")]
    [InlineData("unknownvalue")]
    [InlineData("not-a-number")]
    public void ReturnsNullDefaultFracBarFor(string? raw)
    {
        Assert.Null(ToLatex(raw));
    }

    [Theory]
    [InlineData("0")]
    [InlineData("0pt")]
    [InlineData("0px")]
    [InlineData("0.0")]
    public void RendersBarLess0ptForZeroValue(string raw)
    {
        Assert.Equal("0pt", ToLatex(raw));
    }

    [Theory]
    [InlineData("2pt", "2pt")]
    [InlineData("0.4mm", "0.4mm")]
    [InlineData("2em", "2em")]
    [InlineData("1in", "1in")]
    public void PassesAbsoluteLengthThroughUnchanged(string raw, string latex)
    {
        Assert.Equal(latex, ToLatex(raw));
    }

    [Theory]
    [InlineData("2", "0.8pt")]
    [InlineData("3", "1.2pt")]
    public void ApproximatesUnitlessMultiplierAsPoints(string raw, string latex)
    {
        Assert.Equal(latex, ToLatex(raw));
    }

    [Theory]
    [InlineData("thin", "0.2pt")]
    [InlineData("thick", "0.8pt")]
    public void ApproximatesTheKeywordAsPoints(string raw, string latex)
    {
        Assert.Equal(latex, ToLatex(raw));
    }

    [Theory]
    [InlineData("3px", "2.25pt")]
    [InlineData("1px", "0.75pt")]
    public void ConvertsPixelsToPoints(string raw, string latex)
    {
        Assert.Equal(latex, ToLatex(raw));
    }

    [Theory]
    [InlineData("50%", "0.2pt")]
    [InlineData("100%", "0.4pt")]
    public void ResolvesPercentageAgainstTheDefaultThickness(string raw, string latex)
    {
        Assert.Equal(latex, ToLatex(raw));
    }

    [Fact]
    public void TrimsSurroundingWhitespaceAndIsCaseInsensitive()
    {
        Assert.Equal("2pt", ToLatex("  2PT  "));
        Assert.Equal("0.8pt", ToLatex(" THICK "));
    }
}
