// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

namespace Defuddle.Tests.MencloseIntegration;

/// <summary>
/// Maps to <c>data/usecases/mathml-to-latex-convertion/converters/menclose.integration.test.ts</c>, <c>describe('menclose (integration)')</c> in <c>mathml-to-latex@1.8.0</c>.
/// </summary>
public sealed class MencloseIntegrationTests
{
    [Fact]
    public void ConvertsMencloseTagJustJoiningItsContentInsideLongDivisionLatexEquivalentCommands()
    {
        Assert.Equal(
            "\\overline{\\left.\\right)a + 2}",
            DefuddleMathMlToLatex.Convert(
                "\n<root>\n<math>\n  <menclose>\n    <mi>a</mi>\n    <mo>+</mo>\n    <mi>2</mi>\n  </menclose>\n</math>\n</root>\n"
            )
        );
        Assert.Equal(
            "\\overline{\\left.\\right)a + 2}",
            DefuddleMathMlToLatex.Convert(
                "\n<root>\n<math>\n  <menclose notation=\"longdiv\">\n    <mi>a</mi>\n    <mo>+</mo>\n    <mi>2</mi>\n  </menclose>\n</math>\n</root>\n"
            )
        );
    }

    [Fact]
    public void ConvertsMencloseTagJustJoiningItsContentInsideActuarialLatexEquivalentCommands()
    {
        Assert.Equal(
            "\\overline{\\left.a + 2\\right|}",
            DefuddleMathMlToLatex.Convert(
                "\n<root>\n<math>\n  <menclose notation=\"actuarial\">\n    <mi>a</mi>\n    <mo>+</mo>\n    <mi>2</mi>\n  </menclose>\n</math>\n</root>\n"
            )
        );
        Assert.Equal(
            "\\sqrt{a + 2}",
            DefuddleMathMlToLatex.Convert(
                "\n<root>\n<math>\n  <menclose notation=\"radical\">\n    <mi>a</mi>\n    <mo>+</mo>\n    <mi>2</mi>\n  </menclose>\n</math>\n</root>\n"
            )
        );
    }

    [Fact]
    public void ConvertsMencloseTagJustJoiningItsContentInsideBoxedCommand()
    {
        Assert.Equal(
            "\\boxed{E = m c^{2}}",
            DefuddleMathMlToLatex.Convert(
                "\n<root>\n<math>\n  <menclose notation=\"box\">\n    <mrow>\n      <mi>E</mi>\n      <mo>=</mo>\n      <mi>m</mi>\n      <msup>\n        <mi>c</mi>\n        <mn>2</mn>\n      </msup>\n    </mrow>\n  </menclose>\n</math>\n</root>\n"
            )
        );
        Assert.Equal(
            "\\boxed{E = m c^{2}}",
            DefuddleMathMlToLatex.Convert(
                "\n<root>\n<math>\n  <menclose notation=\"roundedbox\">\n    <mrow>\n      <mi>E</mi>\n      <mo>=</mo>\n      <mi>m</mi>\n      <msup>\n        <mi>c</mi>\n        <mn>2</mn>\n      </msup>\n    </mrow>\n  </menclose>\n</math>\n</root>\n"
            )
        );
        Assert.Equal(
            "\\boxed{E = m c^{2}}",
            DefuddleMathMlToLatex.Convert(
                "\n<root>\n<math>\n  <menclose notation=\"circle\">\n    <mrow>\n      <mi>E</mi>\n      <mo>=</mo>\n      <mi>m</mi>\n      <msup>\n        <mi>c</mi>\n        <mn>2</mn>\n      </msup>\n    </mrow>\n  </menclose>\n</math>\n</root>\n"
            )
        );
    }

    [Fact]
    public void ConvertsMencloseTagJustJoiningItsContentWithLeftBar()
    {
        Assert.Equal(
            "\\left|E = m c^{2}",
            DefuddleMathMlToLatex.Convert(
                "\n<root>\n<math>\n  <menclose notation=\"left\">\n    <mrow>\n      <mi>E</mi>\n      <mo>=</mo>\n      <mi>m</mi>\n      <msup>\n        <mi>c</mi>\n        <mn>2</mn>\n      </msup>\n    </mrow>\n  </menclose>\n</math>\n</root>\n"
            )
        );
    }

    [Fact]
    public void ConvertsMencloseTagJustJoiningItsContentWithRightBar()
    {
        Assert.Equal(
            "E = m c^{2}\\right|",
            DefuddleMathMlToLatex.Convert(
                "\n<root>\n<math>\n  <menclose notation=\"right\">\n    <mrow>\n      <mi>E</mi>\n      <mo>=</mo>\n      <mi>m</mi>\n      <msup>\n        <mi>c</mi>\n        <mn>2</mn>\n      </msup>\n    </mrow>\n  </menclose>\n</math>\n</root>\n"
            )
        );
    }

    [Fact]
    public void ConvertsMencloseTagJustJoiningItsContentWithOverlineCommand()
    {
        Assert.Equal(
            "\\overline{E = m c^{2}}",
            DefuddleMathMlToLatex.Convert(
                "\n<root>\n<math>\n  <menclose notation=\"top\">\n    <mrow>\n      <mi>E</mi>\n      <mo>=</mo>\n      <mi>m</mi>\n      <msup>\n        <mi>c</mi>\n        <mn>2</mn>\n      </msup>\n    </mrow>\n  </menclose>\n</math>\n</root>\n"
            )
        );
    }

    [Fact]
    public void ConvertsMencloseTagJustJoiningItsContentWithUnderlineCommand()
    {
        Assert.Equal(
            "\\underline{a + 2}",
            DefuddleMathMlToLatex.Convert(
                "\n<root>\n<math>\n  <menclose notation=\"bottom\">\n    <mi>a</mi>\n    <mo>+</mo>\n    <mi>2</mi>\n  </menclose>\n</math>\n</root>\n"
            )
        );
    }

    [Fact]
    public void ConvertsMencloseTagJustJoiningItsContentWithLeftBottomToRightTopCross()
    {
        Assert.Equal(
            "\\cancel{a + 2}",
            DefuddleMathMlToLatex.Convert(
                "\n<root>\n<math>\n  <menclose notation=\"updiagonalstrike\">\n    <mi>a</mi>\n    <mo>+</mo>\n    <mi>2</mi>\n  </menclose>\n</math>\n</root>\n"
            )
        );
    }

    [Fact]
    public void ConvertsMencloseTagJustJoiningItsContentWithLeftTopToRightBottomCross()
    {
        Assert.Equal(
            "\\bcancel{a + 2}",
            DefuddleMathMlToLatex.Convert(
                "\n<root>\n<math>\n  <menclose notation=\"downdiagonalstrike\">\n    <mi>a</mi>\n    <mo>+</mo>\n    <mi>2</mi>\n  </menclose>\n</math>\n</root>\n"
            )
        );
    }

    [Fact]
    public void ConvertsMencloseTagJustJoiningItsContentWithHorizontalCross()
    {
        Assert.Equal(
            "\\hcancel{a + 2}",
            DefuddleMathMlToLatex.Convert(
                "\n<root>\n<math>\n  <menclose notation=\"horizontalstrike\">\n    <mi>a</mi>\n    <mo>+</mo>\n    <mi>2</mi>\n  </menclose>\n</math>\n</root>\n"
            )
        );
        Assert.Equal(
            "\\hcancel{a + 2}",
            DefuddleMathMlToLatex.Convert(
                "\n<root>\n<math>\n  <menclose notation=\"verticalstrike\">\n    <mi>a</mi>\n    <mo>+</mo>\n    <mi>2</mi>\n  </menclose>\n</math>\n</root>\n"
            )
        );
    }

    [Fact]
    public void ConvertsMencloseTagJustJoiningItsContentWithUnderlineAndRightBar()
    {
        Assert.Equal(
            "\\cancelto{}{a + 2}",
            DefuddleMathMlToLatex.Convert(
                "\n<root>\n<math>\n  <menclose notation=\"updiagonalarrow\">\n    <mi>a</mi>\n    <mo>+</mo>\n    <mi>2</mi>\n  </menclose>\n</math>\n</root>\n"
            )
        );
        Assert.Equal(
            "\\underline{a + 2\\right|}",
            DefuddleMathMlToLatex.Convert(
                "\n<root>\n<math>\n  <menclose notation=\"madruwb\">\n    <mi>a</mi>\n    <mo>+</mo>\n    <mi>2</mi>\n  </menclose>\n</math>\n</root>\n"
            )
        );
        Assert.Equal(
            "{\\angle \\underline{a + 2}}",
            DefuddleMathMlToLatex.Convert(
                "\n<root>\n<math>\n  <menclose notation=\"phasorangle\">\n    <mi>a</mi>\n    <mo>+</mo>\n    <mi>2</mi>\n  </menclose>\n</math>\n</root>\n"
            )
        );
    }
}
