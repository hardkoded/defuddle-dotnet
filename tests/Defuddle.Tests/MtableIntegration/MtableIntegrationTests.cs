// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

namespace Defuddle.Tests.MtableIntegration;

/// <summary>
/// Maps to <c>data/usecases/mathml-to-latex-convertion/converters/mtable/mtable.integration.test.ts</c>, <c>describe('mtable (integration)')</c> in <c>mathml-to-latex@1.8.0</c>.
/// </summary>
public sealed class MtableIntegrationTests
{
    [Fact]
    public void WrapsABareTableInAMatrixEnvironmentIssue74()
    {
        Assert.Equal(
            "\\begin{matrix}1 & 2 \\\\ 3 & 4\\end{matrix}",
            DefuddleMathMlToLatex.Convert(
                "\n<math>\n  <mtable>\n    <mtr>\n      <mtd><mn>1</mn></mtd>\n      <mtd><mn>2</mn></mtd>\n    </mtr>\n    <mtr>\n      <mtd><mn>3</mn></mtd>\n      <mtd><mn>4</mn></mtd>\n    </mtr>\n  </mtable>\n</math>\n"
            )
        );
    }

    [Fact]
    public void WrapsANestedMtableInAMatrixEnvironment()
    {
        Assert.Equal(
            "\\begin{matrix}\\begin{matrix}1\\end{matrix}\\end{matrix}",
            DefuddleMathMlToLatex.Convert(
                "\n<math>\n  <mtable>\n    <mtr>\n      <mtd>\n        <mtable>\n          <mtr><mtd><mn>1</mn></mtd></mtr>\n        </mtable>\n      </mtd>\n    </mtr>\n  </mtable>\n</math>\n"
            )
        );
    }

    [Fact]
    public void WrapsABareTableDeclaringRightLeftColumnAlignmentInAnAlignedEnvironment()
    {
        Assert.Equal(
            "\\begin{aligned}a_{1} & = b \\\\ a_{2} & = c\\end{aligned}",
            DefuddleMathMlToLatex.Convert(
                "\n<math display=\"block\">\n  <mtable columnalign=\"right left\">\n    <mtr>\n      <mtd><msub><mi>a</mi><mn>1</mn></msub></mtd>\n      <mtd><mo>=</mo><mi>b</mi></mtd>\n    </mtr>\n    <mtr>\n      <mtd><msub><mi>a</mi><mn>2</mn></msub></mtd>\n      <mtd><mo>=</mo><mi>c</mi></mtd>\n    </mtr>\n  </mtable>\n</math>\n"
            )
        );
    }

    [Fact]
    public void KeepsABareTableWithoutColumnalignOnMatrixEvenWhenRowsStartWithRelations()
    {
        Assert.Equal(
            "\\begin{matrix}x & = 1 \\\\ y & \\leq 2\\end{matrix}",
            DefuddleMathMlToLatex.Convert(
                "\n<math>\n  <mtable>\n    <mtr>\n      <mtd><mi>x</mi></mtd>\n      <mtd><mo>=</mo><mn>1</mn></mtd>\n    </mtr>\n    <mtr>\n      <mtd><mi>y</mi></mtd>\n      <mtd><mo>&#x2264;</mo><mn>2</mn></mtd>\n    </mtr>\n  </mtable>\n</math>\n"
            )
        );
    }

    [Fact]
    public void WrapsAnOrphanMtrNoMtableAncestorInAMatrixEnvironment()
    {
        Assert.Equal(
            "y \\begin{matrix}a & b\\end{matrix}",
            DefuddleMathMlToLatex.Convert(
                "\n<math>\n  <mrow>\n    <mi>y</mi>\n    <mtr>\n      <mtd><mi>a</mi></mtd>\n      <mtd><mi>b</mi></mtd>\n    </mtr>\n  </mrow>\n</math>\n"
            )
        );
    }

    [Fact]
    public void KeepsAFencedTableOnItsMatrixEnvironmentWithoutDoubleWrapping()
    {
        Assert.Equal(
            "\\begin{pmatrix} 1 & 2 \\end{pmatrix}",
            DefuddleMathMlToLatex.Convert(
                "\n<math>\n  <mo>(</mo>\n  <mtable>\n    <mtr>\n      <mtd><mn>1</mn></mtd>\n      <mtd><mn>2</mn></mtd>\n    </mtr>\n  </mtable>\n  <mo>)</mo>\n</math>\n"
            )
        );
    }
}
