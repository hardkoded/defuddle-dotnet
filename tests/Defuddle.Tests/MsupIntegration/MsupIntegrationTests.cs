// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

namespace Defuddle.Tests.MsupIntegration;

/// <summary>
/// Maps to <c>data/usecases/mathml-to-latex-convertion/converters/msup.integration.test.ts</c>, <c>describe('msup (integration)')</c> in <c>mathml-to-latex@1.8.0</c>.
/// </summary>
public sealed class MsupIntegrationTests
{
    [Fact]
    public void ConvertsMsupJoiningItsTwoCharContentsWithAndWrapExponentInBrackets()
    {
        Assert.Equal(
            "x^{2}",
            DefuddleMathMlToLatex.Convert(
                "\n<root>\n<math>\n  <msup>\n    <mi>x</mi>\n    <mn>2</mn>\n  </msup>\n</math>\n</root>\n"
            )
        );
        Assert.Equal(
            "x^{a + b}",
            DefuddleMathMlToLatex.Convert(
                "\n<root>\n<math>\n  <msup>\n    <mi>x</mi>\n    <mrow>\n      <mn>a</mn>\n      <mo>+</mo>\n      <mn>b</mn>\n    </mrow>\n  </msup>\n</math>\n</root>\n"
            )
        );
    }

    [Fact]
    public void ConvertsMsupJoiningItsMultiCharContentsWithAndWrapBaseInParenthesis()
    {
        Assert.Equal(
            "\\left(x + y\\right)^{2}",
            DefuddleMathMlToLatex.Convert(
                "\n<root>\n<math>\n  <msup>\n    <mrow>\n      <mn>x</mn>\n      <mo>+</mo>\n      <mn>y</mn>\n    </mrow>\n    <mi>2</mi>\n  </msup>\n</math>\n</root>\n"
            )
        );
    }

    [Fact]
    public void ConvertsMsupJoiningItsMultiCharContentsWithWrapBaseInParenthesisAndExponentInBrackets()
    {
        Assert.Equal(
            "\\left(x + y\\right)^{2 + 2}",
            DefuddleMathMlToLatex.Convert(
                "\n<root>\n<math>\n  <msup>\n    <mrow>\n      <mn>x</mn>\n      <mo>+</mo>\n      <mn>y</mn>\n    </mrow>\n    <mrow>\n      <mn>2</mn>\n      <mo>+</mo>\n      <mn>2</mn>\n    </mrow>\n  </msup>\n</math>\n</root>\n"
            )
        );
    }

    [Fact]
    public void ThrowsInvalidNumberOfChildrenError()
    {
        var ex = Assert.Throws<Defuddle.MathMlToLatex.InvalidNumberOfChildrenException>(() =>
            DefuddleMathMlToLatex.Convert(
                "\n<root>\n<math>\n  <msup>\n    <mi>x</mi>\n    <mn>2</mn>\n    <mn>3</mn>\n  </msup>\n</math>\n</root>\n"
            )
        );
        Assert.Equal("msup tag must have exactly 2 children. It's actually 3", ex.Message);
    }
}
