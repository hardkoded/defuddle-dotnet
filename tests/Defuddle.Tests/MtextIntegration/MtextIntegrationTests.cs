// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

namespace Defuddle.Tests.MtextIntegration;

/// <summary>
/// Maps to <c>data/usecases/mathml-to-latex-convertion/converters/mtext/mtext.integration.test.ts</c>, <c>describe('mtext (integration)')</c> in <c>mathml-to-latex@1.8.0</c>.
/// </summary>
public sealed class MtextIntegrationTests
{
    [Fact]
    public void WrapItsContentInsideTextCommand()
    {
        Assert.Equal(
            "\\text{ Theorem of Pythagoras }",
            DefuddleMathMlToLatex.Convert(
                "\n<root>\n<math xmlns = \"http://www.w3.org/1998/Math/MathML\">\n  <mtext> Theorem of Pythagoras </mtext>\n</math>\n</root>\n"
            )
        );
        Assert.Equal(
            "\\text{ Theorem of Pythagoras }",
            DefuddleMathMlToLatex.Convert(
                "\n<root>\n<math xmlns = \"http://www.w3.org/1998/Math/MathML\">\n  <mtext mathvariant=\"normal\"> Theorem of Pythagoras </mtext>\n</math>\n</root>\n"
            )
        );
        Assert.Equal(
            "\\textbf{ Theorem of Pythagoras }",
            DefuddleMathMlToLatex.Convert(
                "\n<root>\n<math xmlns = \"http://www.w3.org/1998/Math/MathML\">\n  <mtext mathvariant=\"bold\"> Theorem of Pythagoras </mtext>\n</math>\n</root>\n"
            )
        );
        Assert.Equal(
            "\\textit{ Theorem of Pythagoras }",
            DefuddleMathMlToLatex.Convert(
                "\n<root>\n<math xmlns = \"http://www.w3.org/1998/Math/MathML\">\n  <mtext mathvariant=\"italic\"> Theorem of Pythagoras </mtext>\n</math>\n</root>\n"
            )
        );
        Assert.Equal(
            "\\textbf{\\textit{ Theorem of Pythagoras }}",
            DefuddleMathMlToLatex.Convert(
                "\n<root>\n<math xmlns = \"http://www.w3.org/1998/Math/MathML\">\n  <mtext mathvariant=\"bold-italic\"> Theorem of Pythagoras </mtext>\n</math>\n</root>\n"
            )
        );
        Assert.Equal(
            "\\mathbb{R}",
            DefuddleMathMlToLatex.Convert(
                "\n<root>\n<math xmlns = \"http://www.w3.org/1998/Math/MathML\">\n  <mtext mathvariant=\"double-struck\">R</mtext>\n</math>\n</root>\n"
            )
        );
        Assert.Equal(
            "\\mathfrak{Creepy}",
            DefuddleMathMlToLatex.Convert(
                "\n<root>\n<math xmlns = \"http://www.w3.org/1998/Math/MathML\">\n  <mtext mathvariant=\"fraktur\">Creepy</mtext>\n</math>\n</root>\n"
            )
        );
        Assert.Equal(
            "\\mathfrak{Creepy}",
            DefuddleMathMlToLatex.Convert(
                "\n<root>\n<math xmlns = \"http://www.w3.org/1998/Math/MathML\">\n  <mtext mathvariant=\"bold-fraktur\">Creepy</mtext>\n</math>\n</root>\n"
            )
        );
        Assert.Equal(
            "\\mathtt{simple text}",
            DefuddleMathMlToLatex.Convert(
                "\n<root>\n<math xmlns = \"http://www.w3.org/1998/Math/MathML\">\n  <mtext mathvariant=\"monospace\">simple text</mtext>\n</math>\n</root>\n"
            )
        );
        Assert.Equal(
            "\\text{Creepy}",
            DefuddleMathMlToLatex.Convert(
                "\n<root>\n<math xmlns = \"http://www.w3.org/1998/Math/MathML\">\n  <mtext mathvariant=\"script\">Creepy</mtext>\n</math>\n</root>\n"
            )
        );
        Assert.Equal(
            "\\text{Creepy}",
            DefuddleMathMlToLatex.Convert(
                "\n<root>\n<math xmlns = \"http://www.w3.org/1998/Math/MathML\">\n  <mtext mathvariant=\"bold-script\">Creepy</mtext>\n</math>\n</root>\n"
            )
        );
    }
}
