// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

namespace Defuddle.Tests.MrowIntegration;

/// <summary>
/// Maps to <c>data/usecases/mathml-to-latex-convertion/converters/mrow/mrow.integration.test.ts</c>, <c>describe('mrow (integration)')</c> in <c>mathml-to-latex@1.8.0</c>.
/// </summary>
public sealed class MrowIntegrationTests
{
    [Fact]
    public void WrapsItsContent()
    {
        Assert.Equal(
            "2 + 2",
            DefuddleMathMlToLatex.Convert(
                "\n<root>\n<math>\n  <mrow>\n    <mn>2</mn>\n    <mo>+</mo>\n    <mn>2</mn>\n  </mrow>\n</math>\n</root>\n"
            )
        );
    }

    [Fact]
    public void ConvertsTheMathJaxPiecewiseShapeBraceTableNoClosingOperatorToCases()
    {
        Assert.Equal(
            "\\begin{cases} x \\\\ y \\end{cases}",
            DefuddleMathMlToLatex.Convert(
                "\n<math>\n  <mrow>\n    <mo>{</mo>\n    <mtable>\n      <mtr><mtd><mi>x</mi></mtd></mtr>\n      <mtr><mtd><mi>y</mi></mtd></mtr>\n    </mtable>\n  </mrow>\n</math>\n"
            )
        );
    }
}
