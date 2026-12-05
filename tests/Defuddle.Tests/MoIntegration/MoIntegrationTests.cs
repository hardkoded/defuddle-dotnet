// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

namespace Defuddle.Tests.MoIntegration;

/// <summary>
/// Maps to <c>data/usecases/mathml-to-latex-convertion/converters/mo/mo.integration.test.ts</c>, <c>describe('mo (integration)')</c> in <c>mathml-to-latex@1.8.0</c>.
/// </summary>
public sealed class MoIntegrationTests
{
    [Fact]
    public void ConvertsASimpleOperatorAsAString()
    {
        Assert.Equal(
            "+",
            DefuddleMathMlToLatex.Convert("\n<root>\n<math>\n  <mo>+</mo>\n</math>\n</root>\n")
        );
    }

    [Fact]
    public void ConvertsADividerPreservingIt()
    {
        Assert.Equal(
            "x = 4 / 5",
            DefuddleMathMlToLatex.Convert(
                "\n<math>\n<mi>x</mi>\n<mo>=</mo>\n<mn>4</mn>\n<mrow>\n  <mo>/</mo>\n</mrow>\n<mn>5</mn>\n</math>\n"
            )
        );
    }

    [Fact]
    public void ConvertsAGlyphOperatorAsALaTeXCommand()
    {
        Assert.Equal(
            "\\star",
            DefuddleMathMlToLatex.Convert("\n<root>\n<math>\n  <mo>*</mo>\n</math>\n</root>\n")
        );
    }

    [Fact]
    public void ConvertsACharOperator()
    {
        Assert.Equal(
            "b",
            DefuddleMathMlToLatex.Convert("\n<root>\n<math>\n  <mo>b</mo>\n</math>\n</root>\n")
        );
    }

    [Fact]
    public void ConvertsACharOperatorCommandSpacingItFromTheNextTag()
    {
        Assert.Equal(
            "a \\Rightarrow b",
            DefuddleMathMlToLatex.Convert(
                "\n<root>\n<math xmlns=\"http://www.w3.org/1998/Math/MathML\">\n  <mstyle displaystyle=\"true\">\n    <mi>a</mi>\n    <mo>&#x21D2;</mo>\n    <mi>b</mi>\n  </mstyle>\n</math>\n</root>\n"
            )
        );
    }

    [Fact]
    public void ConvertsAnOpeningBraceOperatorIntoAnEscapedDelimiterIssue66()
    {
        Assert.Equal(
            "\\left\\{\\right.",
            DefuddleMathMlToLatex.Convert("\n<root>\n<math>\n  <mo>{</mo>\n</math>\n</root>\n")
        );
    }

    [Fact]
    public void ConvertsAClosingBraceOperatorIntoAnEscapedDelimiterIssue66()
    {
        Assert.Equal(
            "\\left.\\right\\}",
            DefuddleMathMlToLatex.Convert("\n<root>\n<math>\n  <mo>}</mo>\n</math>\n</root>\n")
        );
    }
}
