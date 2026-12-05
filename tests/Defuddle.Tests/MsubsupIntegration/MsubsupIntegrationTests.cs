// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

namespace Defuddle.Tests.MsubsupIntegration;

/// <summary>
/// Maps to <c>data/usecases/mathml-to-latex-convertion/converters/msubsup.integration.test.ts</c>, <c>describe('msubsup (integration)')</c> in <c>mathml-to-latex@1.8.0</c>.
/// </summary>
public sealed class MsubsupIntegrationTests
{
    [Fact]
    public void JoinItsChildrenUsingAndAndWrappingInBrackets()
    {
        Assert.Equal(
            "\\int_{0}^{1}",
            DefuddleMathMlToLatex.Convert(
                "\n<root>\n<math>\n  <msubsup>\n    <mo> &#x222B; </mo>\n    <mn> 0 </mn>\n    <mn> 1 </mn>\n  </msubsup>\n</math>\n</root>\n"
            )
        );
    }

    [Fact]
    public void WrapsBaseInsideParenthesesWhenThereAreEmptySpacesOnIt()
    {
        Assert.Equal(
            "\\left(x + y\\right)_{0}^{1}",
            DefuddleMathMlToLatex.Convert(
                "\n<root>\n<math>\n  <msubsup>\n    <mrow>\n      <mn>x</mn>\n      <mo>+</mo>\n      <mn>y</mn>\n    </mrow>\n    <mn> 0 </mn>\n    <mn> 1 </mn>\n  </msubsup>\n</math>\n</root>\n"
            )
        );
    }

    [Fact]
    public void ThrowsInvalidNumberOfChildrenError()
    {
        var ex = Assert.Throws<Defuddle.MathMlToLatex.InvalidNumberOfChildrenException>(() =>
            DefuddleMathMlToLatex.Convert(
                "\n<root>\n<math>\n  <msubsup>\n    <mo> &#x222B; </mo>\n    <mn> 0 </mn>\n    <mn> 1 </mn>\n    <mn> 5 </mn>\n  </msubsup>\n</math>\n</root>\n"
            )
        );
        Assert.Equal("msubsup tag must have exactly 3 children. It's actually 4", ex.Message);
    }
}
