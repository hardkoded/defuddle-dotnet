// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

namespace Defuddle.Tests.MfencedIntegration;

/// <summary>
/// Maps to <c>data/usecases/mathml-to-latex-convertion/converters/mfenced/mfenced.integration.test.ts</c>, <c>describe('mfenced (integration)')</c> in <c>mathml-to-latex@1.8.0</c>.
/// </summary>
public sealed class MfencedIntegrationTests
{
    [Fact]
    public void ConvertsMfencedWrappingItContentInDots()
    {
        Assert.Equal(
            "\\left(3\\right)",
            DefuddleMathMlToLatex.Convert(
                "\n<root>\n<math>\n<mfenced>\n  <mn>3</mn>\n</mfenced>\n</math>\n</root>\n"
            )
        );
    }

    [Fact]
    public void ConvertsMfencedWrappingItContentBetweenBracketAndParenthesis()
    {
        Assert.Equal(
            "\\left\\{3\\right)",
            DefuddleMathMlToLatex.Convert(
                "\n<root>\n<math>\n<mfenced open=\"{\">\n  <mn>3</mn>\n</mfenced>\n</math>\n</root>\n"
            )
        );
        Assert.Equal(
            "\\left\\{3\\right)",
            DefuddleMathMlToLatex.Convert(
                "\n<root>\n<math>\n<mfenced open=\"{\" close>\n  <mn>3</mn>\n</mfenced>\n</math>\n</root>\n"
            )
        );
    }

    [Fact]
    public void ConvertsMfencedWrappingItContentBetweenParenthesis()
    {
        Assert.Equal(
            "\\left(3\\right)",
            DefuddleMathMlToLatex.Convert(
                "\n<root>\n<math>\n<mfenced open=\"(\" close=\")\">\n  <mn>3</mn>\n</mfenced>\n</math>\n</root>\n"
            )
        );
    }

    [Fact]
    public void EscapesBraceFencesToValidLeftRightDelimitersIssue66()
    {
        Assert.Equal(
            "\\left\\{3\\right\\}",
            DefuddleMathMlToLatex.Convert(
                "\n<root>\n<math>\n<mfenced open=\"{\" close=\"}\">\n  <mn>3</mn>\n</mfenced>\n</math>\n</root>\n"
            )
        );
    }

    [Fact]
    public void ConvertsMfencedWrappingItContentInsideParenthesisAndJoiningUsingCommas()
    {
        Assert.Equal(
            "\\left(3,2,1\\right)",
            DefuddleMathMlToLatex.Convert(
                "\n<root>\n<math>\n<mfenced>\n  <mn>3</mn>\n  <mn>2</mn>\n  <mn>1</mn>\n</mfenced>\n</math>\n</root>\n"
            )
        );
    }

    [Fact]
    public void ConvertsMfencedWrappingItContentInsideParenthesesAndJoiningUsingCommas()
    {
        Assert.Equal(
            "\\left(3,2,1,7\\right)",
            DefuddleMathMlToLatex.Convert(
                "\n<root>\n<math>\n<mfenced>\n  <mn>3</mn>\n  <mn>2</mn>\n  <mn>1</mn>\n  <mn>7</mn>\n</mfenced>\n</math>\n</root>\n"
            )
        );
    }

    [Fact]
    public void ParseMfencedWrappingItContentInsideParenthesesAndJoiningUsing()
    {
        Assert.Equal(
            "\\left(3;2;1\\right)",
            DefuddleMathMlToLatex.Convert(
                "\n<root>\n<math>\n<mfenced separators=';;;'>\n  <mn>3</mn>\n  <mn>2</mn>\n  <mn>1</mn>\n</mfenced>\n</math>\n</root>\n"
            )
        );
    }

    [Fact]
    public void ConvertsMfencedWrappingItContentInsideParenthesesAndJoiningUsingForTheFirstForTheSecondAndOn()
    {
        Assert.Equal(
            "\\left(3;2.1.7\\right)",
            DefuddleMathMlToLatex.Convert(
                "\n<root>\n<math>\n<mfenced separators=';.'>\n  <mn>3</mn>\n  <mn>2</mn>\n  <mn>1</mn>\n  <mn>7</mn>\n</mfenced>\n</math>\n</root>\n"
            )
        );
    }

    [Fact]
    public void ConvertsMfencedWrappingItContentInsideParenthesesAndJoiningUsingEmptyString()
    {
        Assert.Equal(
            "\\left(3217\\right)",
            DefuddleMathMlToLatex.Convert(
                "\n<root>\n<math>\n<mfenced separators=''>\n  <mn>3</mn>\n  <mn>2</mn>\n  <mn>1</mn>\n  <mn>7</mn>\n</mfenced>\n</math>\n</root>\n"
            )
        );
    }

    [Fact]
    public void ShouldNotAddCommaToPmatrixBasedOnMfenced()
    {
        Assert.Equal(
            "\\begin{pmatrix} x_{1} & A \\\\ x_{2} & B \\end{pmatrix}",
            DefuddleMathMlToLatex.Convert(
                "\n<math xmlns=\"http://www.w3.org/1998/Math/MathML\">\n<mfenced open=\"(\" close=\")\" separators=\"\">\n  <mtable>\n    <mtr>\n      <mtd><msub><mi>x</mi><mn>1</mn></msub></mtd>\n      <mtd><mi>A</mi></mtd>\n    </mtr>\n    <mtr>\n      <mtd><msub><mi>x</mi><mn>2</mn></msub></mtd>\n      <mtd><mi>B</mi></mtd>\n    </mtr>\n  </mtable>\n</mfenced>\n</math>\n"
            )
        );
    }

    [Fact]
    public void ShouldNotAddCommaToLinearSystemBasedOnMfenced()
    {
        Assert.Equal(
            "\\begin{cases} x + y = 1 \\\\ x - y = 3 \\end{cases}",
            DefuddleMathMlToLatex.Convert(
                "\n<math xmlns=\"http://www.w3.org/1998/Math/MathML\" display=\"block\">\n<mrow data-mjx-texclass=\"INNER\">\n  <mo data-mjx-texclass=\"OPEN\">{</mo>\n  <mtable columnalign=\"left left\" columnspacing=\"1em\" rowspacing=\".2em\">\n    <mtr>\n      <mtd>\n        <mi>x</mi>\n        <mo>+</mo>\n        <mi>y</mi>\n        <mo>=</mo>\n        <mn>1</mn>\n      </mtd>\n    </mtr>\n    <mtr>\n      <mtd>\n        <mi>x</mi>\n        <mo>\u2212</mo>\n        <mi>y</mi>\n        <mo>=</mo>\n        <mn>3</mn>\n      </mtd>\n    </mtr>\n  </mtable>\n  <mo data-mjx-texclass=\"CLOSE\" fence=\"true\" stretchy=\"true\" symmetric=\"true\"></mo>\n</mrow>\n</math>\n"
            )
        );
    }

    [Fact]
    public void ReturnsABmatrixRepresentationInLatex()
    {
        Assert.Equal(
            "A = \\begin{bmatrix} x & y \\\\ z & w \\end{bmatrix}",
            DefuddleMathMlToLatex.Convert(
                "\n<root>\n<math xmlns = \"http://www.w3.org/1998/Math/MathML\">\n  <mrow>\n    <mi>A</mi>\n    <mo>=</mo>\n    <mfenced open = \"[\" close=\"]\">\n      <mtable>\n        <mtr>\n          <mtd><mi>x</mi></mtd>\n          <mtd><mi>y</mi></mtd>\n        </mtr>\n        <mtr>\n          <mtd><mi>z</mi></mtd>\n          <mtd><mi>w</mi></mtd>\n        </mtr>\n      </mtable>\n    </mfenced>\n  </mrow>\n</math>\n</root>\n"
            )
        );
    }

    [Fact]
    public void ReturnsAPmatrixRepresentationInLatex()
    {
        Assert.Equal(
            "A = \\begin{pmatrix} x & y \\\\ z & w \\end{pmatrix}",
            DefuddleMathMlToLatex.Convert(
                "\n<root>\n<math xmlns = \"http://www.w3.org/1998/Math/MathML\">\n  <mrow>\n    <mi>A</mi>\n    <mo>=</mo>\n    <mfenced open = \"(\" close=\")\">\n      <mtable>\n        <mtr>\n          <mtd><mi>x</mi></mtd>\n          <mtd><mi>y</mi></mtd>\n        </mtr>\n        <mtr>\n          <mtd><mi>z</mi></mtd>\n          <mtd><mi>w</mi></mtd>\n        </mtr>\n      </mtable>\n    </mfenced>\n  </mrow>\n</math>\n</root>\n"
            )
        );
    }

    [Fact]
    public void ReturnsAVmatrixRepresentationInLatex()
    {
        Assert.Equal(
            "A = \\begin{vmatrix} x & y \\\\ z & w \\end{vmatrix}",
            DefuddleMathMlToLatex.Convert(
                "\n<root>\n<math xmlns = \"http://www.w3.org/1998/Math/MathML\">\n  <mrow>\n    <mi>A</mi>\n    <mo>=</mo>\n    <mfenced open = \"|\" close=\"|\">\n      <mtable>\n        <mtr>\n          <mtd><mi>x</mi></mtd>\n          <mtd><mi>y</mi></mtd>\n        </mtr>\n        <mtr>\n          <mtd><mi>z</mi></mtd>\n          <mtd><mi>w</mi></mtd>\n        </mtr>\n      </mtable>\n    </mfenced>\n  </mrow>\n</math>\n</root>\n"
            )
        );
    }

    [Fact]
    public void ReturnsABmatrixRepresentationInLatex2()
    {
        Assert.Equal(
            "A = \\begin{Bmatrix} x & y \\\\ z & w \\end{Bmatrix}",
            DefuddleMathMlToLatex.Convert(
                "\n<root>\n<math xmlns = \"http://www.w3.org/1998/Math/MathML\">\n  <mrow>\n    <mi>A</mi>\n    <mo>=</mo>\n    <mfenced open = \"{\" close=\"}\">\n      <mtable>\n        <mtr>\n          <mtd><mi>x</mi></mtd>\n          <mtd><mi>y</mi></mtd>\n        </mtr>\n        <mtr>\n          <mtd><mi>z</mi></mtd>\n          <mtd><mi>w</mi></mtd>\n        </mtr>\n      </mtable>\n    </mfenced>\n  </mrow>\n</math>\n</root>\n"
            )
        );
    }

    [Fact]
    public void ReturnsAVmatrixRepresentationInLatex2()
    {
        Assert.Equal(
            "A = \\begin{Vmatrix} x & y \\\\ z & w \\end{Vmatrix}",
            DefuddleMathMlToLatex.Convert(
                "\n<root>\n<math xmlns = \"http://www.w3.org/1998/Math/MathML\">\n  <mrow>\n    <mi>A</mi>\n    <mo>=</mo>\n    <mfenced open = \"||\" close=\"||\">\n      <mtable>\n        <mtr>\n          <mtd><mi>x</mi></mtd>\n          <mtd><mi>y</mi></mtd>\n        </mtr>\n        <mtr>\n          <mtd><mi>z</mi></mtd>\n          <mtd><mi>w</mi></mtd>\n        </mtr>\n      </mtable>\n    </mfenced>\n  </mrow>\n</math>\n</root>\n"
            )
        );
    }

    [Fact]
    public void ReturnsAMatrixRepresentationInLatex()
    {
        Assert.Equal(
            "A = \\begin{bmatrix} x & y \\\\ z & w \\end{bmatrix}",
            DefuddleMathMlToLatex.Convert(
                "\n<root>\n<math xmlns = \"http://www.w3.org/1998/Math/MathML\">\n  <mrow>\n    <mi>A</mi>\n    <mo>=</mo>\n    <mfenced>\n      <mtable>\n        <mtr>\n          <mtd><mi>x</mi></mtd>\n          <mtd><mi>y</mi></mtd>\n        </mtr>\n        <mtr>\n          <mtd><mi>z</mi></mtd>\n          <mtd><mi>w</mi></mtd>\n        </mtr>\n      </mtable>\n    </mfenced>\n  </mrow>\n</math>\n</root>\n"
            )
        );
    }

    [Fact]
    public void RendersAnMtableWithCurlyFencesAsABmatrix()
    {
        Assert.Equal(
            "\\begin{Bmatrix} 1 & 2 \\\\ 3 & 4 \\end{Bmatrix}",
            DefuddleMathMlToLatex.Convert(
                "<math><mfenced open=\"{\" close=\"}\"><mtable><mtr><mtd><mn>1</mn></mtd><mtd><mn>2</mn></mtd></mtr><mtr><mtd><mn>3</mn></mtd><mtd><mn>4</mn></mtd></mtr></mtable></mfenced></math>"
            )
        );
    }

    [Fact]
    public void RendersAnMtableWithPipeFencesAsAVmatrix()
    {
        Assert.Equal(
            "\\begin{vmatrix} 1 & 2 \\\\ 3 & 4 \\end{vmatrix}",
            DefuddleMathMlToLatex.Convert(
                "<math><mfenced open=\"|\" close=\"|\"><mtable><mtr><mtd><mn>1</mn></mtd><mtd><mn>2</mn></mtd></mtr><mtr><mtd><mn>3</mn></mtd><mtd><mn>4</mn></mtd></mtr></mtable></mfenced></math>"
            )
        );
    }

    [Fact]
    public void RendersAnMtableWithDoublePipeFencesAsAVmatrix()
    {
        Assert.Equal(
            "\\begin{Vmatrix} 1 & 2 \\\\ 3 & 4 \\end{Vmatrix}",
            DefuddleMathMlToLatex.Convert(
                "<math><mfenced open=\"||\" close=\"||\"><mtable><mtr><mtd><mn>1</mn></mtd><mtd><mn>2</mn></mtd></mtr><mtr><mtd><mn>3</mn></mtd><mtd><mn>4</mn></mtd></mtr></mtable></mfenced></math>"
            )
        );
    }

    [Fact]
    public void RendersAnMtableWithMismatchedFencesAsAWrappedGenericMatrix()
    {
        Assert.Equal(
            "\\left[\\begin{matrix} 1 & 2 \\\\ 3 & 4 \\end{matrix}\\right\\}",
            DefuddleMathMlToLatex.Convert(
                "<math><mfenced open=\"[\" close=\"}\"><mtable><mtr><mtd><mn>1</mn></mtd><mtd><mn>2</mn></mtd></mtr><mtr><mtd><mn>3</mn></mtd><mtd><mn>4</mn></mtd></mtr></mtable></mfenced></math>"
            )
        );
    }
}
