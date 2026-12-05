// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

namespace Defuddle.Tests.FenceNormalizerIntegration;

/// <summary>
/// Maps to <c>data/usecases/mathml-to-latex-convertion/fence-normalizer.integration.test.ts</c>, <c>describe('normalize-fences (integration)')</c> in <c>mathml-to-latex@1.8.0</c>.
/// </summary>
public sealed class NormalizeFencesIntegrationTests
{
    [Fact]
    public void ConvertsBareParenthesesCollapseToASingleStretchyPair()
    {
        Assert.Equal(
            "\\left(x + y\\right)",
            DefuddleMathMlToLatex.Convert(
                "<math><mrow><mo>(</mo><mi>x</mi><mo>+</mo><mi>y</mi><mo>)</mo></mrow></math>"
            )
        );
    }

    [Fact]
    public void ConvertsBareSquareBrackets()
    {
        Assert.Equal(
            "\\left[x\\right]",
            DefuddleMathMlToLatex.Convert(
                "<math><mrow><mo>[</mo><mi>x</mi><mo>]</mo></mrow></math>"
            )
        );
    }

    [Fact]
    public void ConvertsBareBracesValidEscapedDelimiters()
    {
        Assert.Equal(
            "\\left\\{x\\right\\}",
            DefuddleMathMlToLatex.Convert(
                "<math><mrow><mo>{</mo><mi>x</mi><mo>}</mo></mrow></math>"
            )
        );
    }

    [Fact]
    public void ConvertsMixedDelimitersHalfOpenInterval()
    {
        Assert.Equal(
            "\\left(a , b\\right]",
            DefuddleMathMlToLatex.Convert(
                "<math><mrow><mo>(</mo><mi>a</mi><mo>,</mo><mi>b</mi><mo>]</mo></mrow></math>"
            )
        );
    }

    [Fact]
    public void ConvertsNestedPairs()
    {
        Assert.Equal(
            "\\left(\\left[a\\right]\\right)",
            DefuddleMathMlToLatex.Convert(
                "<math><mrow><mo>(</mo><mo>[</mo><mi>a</mi><mo>]</mo><mo>)</mo></mrow></math>"
            )
        );
    }

    [Fact]
    public void ConvertsAnUnmatchedOpenerStaysSelfBalanced()
    {
        Assert.Equal(
            "\\left(\\right. a",
            DefuddleMathMlToLatex.Convert("<math><mrow><mo>(</mo><mi>a</mi></mrow></math>")
        );
    }

    [Fact]
    public void ConvertsAMatchedVerticalBarPairAbsoluteValue()
    {
        Assert.Equal(
            "\\left|x\\right|",
            DefuddleMathMlToLatex.Convert(
                "<math><mrow><mo>|</mo><mi>x</mi><mo>|</mo></mrow></math>"
            )
        );
    }

    [Fact]
    public void ConvertsConsecutiveBarPairsDoNotCross()
    {
        Assert.Equal(
            "\\left|a\\right| + \\left|b\\right|",
            DefuddleMathMlToLatex.Convert(
                "<math><mrow><mo>|</mo><mi>a</mi><mo>|</mo><mo>+</mo><mo>|</mo><mi>b</mi><mo>|</mo></mrow></math>"
            )
        );
    }

    [Fact]
    public void ConvertsABarPairAroundATableBecomesAVmatrixDeterminant()
    {
        Assert.Equal(
            "\\begin{vmatrix} 1 & 2 \\\\ 3 & 4 \\end{vmatrix}",
            DefuddleMathMlToLatex.Convert(
                "\n<math>\n  <mrow>\n    <mo>|</mo>\n    <mtable>\n      <mtr><mtd><mn>1</mn></mtd><mtd><mn>2</mn></mtd></mtr>\n      <mtr><mtd><mn>3</mn></mtd><mtd><mn>4</mn></mtd></mtr>\n    </mtable>\n    <mo>|</mo>\n  </mrow>\n</math>\n"
            )
        );
    }

    [Fact]
    public void ConvertsAnOddVerticalBarStaysSelfBalanced()
    {
        Assert.Equal(
            "\\left(a\\right) \\left|\\right. b",
            DefuddleMathMlToLatex.Convert(
                "<math><mrow><mo>(</mo><mi>a</mi><mo>)</mo><mo>|</mo><mi>b</mi></mrow></math>"
            )
        );
    }

    [Fact]
    public void ConvertsAMatchedDoubleBarPairNormRendersWithDelimiters()
    {
        Assert.Equal(
            "\\left\\|a\\right\\|",
            DefuddleMathMlToLatex.Convert(
                "<math><mrow><mo>||</mo><mi>a</mi><mo>||</mo></mrow></math>"
            )
        );
    }

    [Fact]
    public void ConvertsADoubleBarPairAroundATableBecomesAVmatrix()
    {
        Assert.Equal(
            "\\begin{Vmatrix} 1 & 2 \\\\ 3 & 4 \\end{Vmatrix}",
            DefuddleMathMlToLatex.Convert(
                "\n<math>\n  <mrow>\n    <mo>||</mo>\n    <mtable>\n      <mtr><mtd><mn>1</mn></mtd><mtd><mn>2</mn></mtd></mtr>\n      <mtr><mtd><mn>3</mn></mtd><mtd><mn>4</mn></mtd></mtr>\n    </mtable>\n    <mo>||</mo>\n  </mrow>\n</math>\n"
            )
        );
    }

    [Fact]
    public void ConvertsAnUnmatchedDoubleBarStaysAValidSelfBalancedNormDelimiter()
    {
        Assert.Equal(
            "\\left(a\\right) \\left\\|\\right. b",
            DefuddleMathMlToLatex.Convert(
                "<math><mrow><mo>(</mo><mi>a</mi><mo>)</mo><mo>||</mo><mi>b</mi></mrow></math>"
            )
        );
    }

    [Fact]
    public void ConvertsAParallelToGlyphPairNormIssue43RendersWithDelimiters()
    {
        Assert.Equal(
            "\\left\\|P\\right\\|",
            DefuddleMathMlToLatex.Convert(
                "<math><mrow><mo>\u2225</mo><mi>P</mi><mo>\u2225</mo></mrow></math>"
            )
        );
    }

    [Fact]
    public void ConvertsADoubleVerticalLineGlyphPairRendersWithDelimiters()
    {
        Assert.Equal(
            "\\left\\|P\\right\\|",
            DefuddleMathMlToLatex.Convert(
                "<math><mrow><mo>\u2016</mo><mi>P</mi><mo>\u2016</mo></mrow></math>"
            )
        );
    }

    [Fact]
    public void ConvertsALoneParallelToGlyphKeepsItsRelationalMeaning()
    {
        Assert.Equal(
            "a \\parallel b",
            DefuddleMathMlToLatex.Convert(
                "<math><mrow><mi>a</mi><mo>\u2225</mo><mi>b</mi></mrow></math>"
            )
        );
    }

    [Fact]
    public void ConvertsALoneDoubleVerticalLineGlyphKeepsItsStandaloneMeaning()
    {
        Assert.Equal(
            "a \\parallel b",
            DefuddleMathMlToLatex.Convert(
                "<math><mrow><mi>a</mi><mo>\u2016</mo><mi>b</mi></mrow></math>"
            )
        );
    }

    [Fact]
    public void ConvertsAScriptedNormClosesThroughTheScriptBaseIssue43()
    {
        Assert.Equal(
            "\\left\\|P\\right\\|_{F}^{2}",
            DefuddleMathMlToLatex.Convert(
                "<math><mo>\u2225</mo><mi>P</mi><msubsup><mrow><mo>\u2225</mo></mrow><mi>F</mi><mn>2</mn></msubsup></math>"
            )
        );
    }

    [Fact]
    public void ConvertsAScriptedNormWithTheDoubleVerticalLineGlyphClosesThroughTheScriptBase()
    {
        Assert.Equal(
            "\\left\\|P\\right\\|_{F}^{2}",
            DefuddleMathMlToLatex.Convert(
                "<math><mo>\u2016</mo><mi>P</mi><msubsup><mrow><mo>\u2016</mo></mrow><mi>F</mi><mn>2</mn></msubsup></math>"
            )
        );
    }

    [Fact]
    public void ConvertsTwoScriptedNormsDoNotCrossPair()
    {
        Assert.Equal(
            "\\left\\|P\\right\\|_{F}^{2} + \\left\\|Q\\right\\|_{F}^{2}",
            DefuddleMathMlToLatex.Convert(
                "<math><mo>\u2225</mo><mi>P</mi><msubsup><mrow><mo>\u2225</mo></mrow><mi>F</mi><mn>2</mn></msubsup><mo>+</mo><mo>\u2225</mo><mi>Q</mi><msubsup><mrow><mo>\u2225</mo></mrow><mi>F</mi><mn>2</mn></msubsup></math>"
            )
        );
    }

    [Fact]
    public void ConvertsAnEvaluatedAtBarClosesThroughTheMsubBase()
    {
        Assert.Equal(
            "\\left|f\\right|_{a}",
            DefuddleMathMlToLatex.Convert(
                "<math><mo>|</mo><mi>f</mi><msub><mrow><mo>|</mo></mrow><mi>a</mi></msub></math>"
            )
        );
    }

    [Fact]
    public void ConvertsAScriptedBarWithNoOpenFrameStaysUntouched()
    {
        Assert.Equal(
            "\\parallel_{F}^{2}",
            DefuddleMathMlToLatex.Convert(
                "<math><msubsup><mrow><mo>\u2225</mo></mrow><mi>F</mi><mn>2</mn></msubsup></math>"
            )
        );
    }

    [Fact]
    public void ConvertsAParallelToGlyphPairAroundATableBecomesAVmatrix()
    {
        Assert.Equal(
            "\\begin{Vmatrix} 1 & 2 \\\\ 3 & 4 \\end{Vmatrix}",
            DefuddleMathMlToLatex.Convert(
                "\n<math>\n  <mrow>\n    <mo>\u2225</mo>\n    <mtable>\n      <mtr><mtd><mn>1</mn></mtd><mtd><mn>2</mn></mtd></mtr>\n      <mtr><mtd><mn>3</mn></mtd><mtd><mn>4</mn></mtd></mtr>\n    </mtable>\n    <mo>\u2225</mo>\n  </mrow>\n</math>\n"
            )
        );
    }

    [Fact]
    public void ConvertsALoneSeparatorBarStaysUntouched()
    {
        Assert.Equal(
            "a \\left|\\right. b",
            DefuddleMathMlToLatex.Convert(
                "<math><mrow><mi>a</mi><mo>|</mo><mi>b</mi></mrow></math>"
            )
        );
    }

    [Fact]
    public void ConvertsAnEvenCountOfSeparatorBarsIsPairedKnownLimitation()
    {
        Assert.Equal(
            "x \\left|y\\right| z",
            DefuddleMathMlToLatex.Convert(
                "<math><mrow><mi>x</mi><mo>|</mo><mi>y</mi><mo>|</mo><mi>z</mi></mrow></math>"
            )
        );
    }

    [Fact]
    public void ConvertsBareParenthesesAroundATableBecomeAPmatrix()
    {
        Assert.Equal(
            "\\begin{pmatrix} 1 & 2 \\\\ 3 & 4 \\end{pmatrix}",
            DefuddleMathMlToLatex.Convert(
                "\n<math>\n  <mrow>\n    <mo>(</mo>\n    <mtable>\n      <mtr><mtd><mn>1</mn></mtd><mtd><mn>2</mn></mtd></mtr>\n      <mtr><mtd><mn>3</mn></mtd><mtd><mn>4</mn></mtd></mtr>\n    </mtable>\n    <mo>)</mo>\n  </mrow>\n</math>\n"
            )
        );
    }
}
