// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

namespace Defuddle.Tests.MfracIntegration;

/// <summary>
/// Maps to <c>data/usecases/mathml-to-latex-convertion/converters/mfrac/mfrac.integration.test.ts</c>, <c>describe('mfrac (integration)')</c> in <c>mathml-to-latex@1.8.0</c>.
/// </summary>
public sealed class MfracIntegrationTests
{
    [Fact]
    public void ConvertsSingleCharContents()
    {
        Assert.Equal(
            "\\frac{x}{3}",
            DefuddleMathMlToLatex.Convert(
                "\n<root>\n<math>\n  <mfrac>\n    <mi>x</mi>\n    <mn>3</mn>\n  </mfrac>\n</math>\n</root>\n"
            )
        );
    }

    [Fact]
    public void ConvertsMultiCharContents()
    {
        Assert.Equal(
            "\\frac{a + 2}{b - 3}",
            DefuddleMathMlToLatex.Convert(
                "\n<root>\n<math>\n  <mfrac>\n    <mrow>\n      <mi>a</mi>\n      <mo>+</mo>\n      <mi>2</mi>\n    </mrow>\n    <mrow>\n      <mi>b</mi>\n      <mo>-</mo>\n      <mi>3</mi>\n    </mrow>\n  </mfrac>\n</math>\n</root>\n"
            )
        );
    }

    [Fact]
    public void ConvertsABevelledFractionJoinedWith()
    {
        Assert.Equal(
            "1/\\left(x^{3} + 3\\right)",
            DefuddleMathMlToLatex.Convert(
                "\n<root>\n<math>\n  <mfrac bevelled=\"true\">\n    <mn>1</mn>\n    <mrow>\n      <msup>\n        <mi>x</mi>\n        <mn>3</mn>\n      </msup>\n      <mo>+</mo>\n      <mn>3</mn>\n    </mrow>\n  </mfrac>\n</math>\n</root>\n"
            )
        );
    }

    [Fact]
    public void ConvertsABarLessFractionLinethickness0pt()
    {
        Assert.Equal(
            "\\genfrac{}{}{0pt}{}{n}{k}",
            DefuddleMathMlToLatex.Convert(
                "\n<root>\n<math>\n  <mfrac linethickness=\"0pt\">\n    <mrow>\n      <mi>n</mi>\n    </mrow>\n    <mrow>\n      <mi>k</mi>\n    </mrow>\n  </mfrac>\n</math>\n</root>\n"
            )
        );
    }

    [Fact]
    public void ConvertsABinomialCoefficientBarLessFractionWrappedInBareMoParentheses()
    {
        Assert.Equal(
            "\\left(\\genfrac{}{}{0pt}{}{n}{k}\\right)",
            DefuddleMathMlToLatex.Convert(
                "\n<root>\n<math>\n  <mrow>\n    <mo>(</mo>\n    <mfrac linethickness=\"0pt\">\n      <mrow>\n        <mi>n</mi>\n      </mrow>\n      <mrow>\n        <mi>k</mi>\n      </mrow>\n    </mfrac>\n    <mo>)</mo>\n  </mrow>\n</math>\n</root>\n"
            )
        );
    }

    [Fact]
    public void ConvertsABinomialCoefficientBarLessFractionWrappedInMfencedForAutoSizingParentheses()
    {
        Assert.Equal(
            "\\left(\\genfrac{}{}{0pt}{}{n}{k}\\right)",
            DefuddleMathMlToLatex.Convert(
                "\n<root>\n<math>\n  <mfenced open=\"(\" close=\")\">\n    <mfrac linethickness=\"0pt\">\n      <mrow>\n        <mi>n</mi>\n      </mrow>\n      <mrow>\n        <mi>k</mi>\n      </mrow>\n    </mfrac>\n  </mfenced>\n</math>\n</root>\n"
            )
        );
    }

    [Fact]
    public void ThrowsWhenItDoesNotHaveExactlyTwoChildren()
    {
        var ex = Assert.Throws<Defuddle.MathMlToLatex.InvalidNumberOfChildrenException>(() =>
            DefuddleMathMlToLatex.Convert(
                "\n<root>\n<math>\n  <mfrac>\n    <mi>x</mi>\n    <mn>3</mn>\n    <mi>2</mi>\n  </mfrac>\n</math>\n</root>\n"
            )
        );
        Assert.Equal("mfrac tag must have exactly 2 children. It's actually 3", ex.Message);
    }
}
