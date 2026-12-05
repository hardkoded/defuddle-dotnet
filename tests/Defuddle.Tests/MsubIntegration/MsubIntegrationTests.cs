// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

namespace Defuddle.Tests.MsubIntegration;

/// <summary>
/// Maps to <c>data/usecases/mathml-to-latex-convertion/converters/msub.integration.test.ts</c>, <c>describe('msub (integration)')</c> in <c>mathml-to-latex@1.8.0</c>.
/// </summary>
public sealed class MsubIntegrationTests
{
    [Fact]
    public void ConvertsMsubJoiningItsTwoCharContentsWithAndWrapSubscriptInBrackets()
    {
        Assert.Equal(
            "x_{2}",
            DefuddleMathMlToLatex.Convert(
                "\n<root>\n<math>\n  <msub>\n    <mi>x</mi>\n    <mn>2</mn>\n  </msub>\n</math>\n</root>\n"
            )
        );
    }

    [Fact]
    public void ConvertsMsubJoiningItsTwoCharContentsWithAndWrapExponentInBrackets()
    {
        Assert.Equal(
            "x_{a + b}",
            DefuddleMathMlToLatex.Convert(
                "\n<root>\n<math>\n  <msub>\n    <mi>x</mi>\n    <mrow>\n      <mn>a</mn>\n      <mo>+</mo>\n      <mn>b</mn>\n    </mrow>\n  </msub>\n</math>\n</root>\n"
            )
        );
    }

    [Fact]
    public void ConvertsMsubJoiningItsMultiCharContentsWithAndWrapBaseInParenthesis()
    {
        Assert.Equal(
            "\\left(x + y\\right)_{2}",
            DefuddleMathMlToLatex.Convert(
                "\n<root>\n<math>\n  <msub>\n    <mrow>\n      <mn>x</mn>\n      <mo>+</mo>\n      <mn>y</mn>\n    </mrow>\n    <mi>2</mi>\n  </msub>\n</math>\n</root>\n"
            )
        );
    }

    [Fact]
    public void ConvertsMsubJoiningItsMultiCharContentsWithWrapBaseInParenthesisAndSubscriptInBrackets()
    {
        Assert.Equal(
            "\\left(x + y\\right)_{2 + 2}",
            DefuddleMathMlToLatex.Convert(
                "\n<root>\n<math>\n  <msub>\n    <mrow>\n      <mn>x</mn>\n      <mo>+</mo>\n      <mn>y</mn>\n    </mrow>\n    <mrow>\n      <mn>2</mn>\n      <mo>+</mo>\n      <mn>2</mn>\n    </mrow>\n  </msub>\n</math>\n</root>\n"
            )
        );
    }

    [Fact]
    public void ThrowsInvalidNumberOfChildrenError()
    {
        var ex = Assert.Throws<Defuddle.MathMlToLatex.InvalidNumberOfChildrenException>(() =>
            DefuddleMathMlToLatex.Convert(
                "\n<root>\n<math>\n  <msub>\n    <mi>x</mi>\n    <mn>2</mn>\n    <mn>3</mn>\n  </msub>\n</math>\n</root>\n"
            )
        );
        Assert.Equal("msub tag must have exactly 2 children. It's actually 3", ex.Message);
    }
}
