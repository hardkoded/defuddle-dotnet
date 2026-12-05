// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

namespace Defuddle.Tests.MiIntegration;

/// <summary>
/// Maps to <c>data/usecases/mathml-to-latex-convertion/converters/mi/mi.integration.test.ts</c>, <c>describe('mi (integration)')</c> in <c>mathml-to-latex@1.8.0</c>.
/// </summary>
public sealed class MiIntegrationTests
{
    [Fact]
    public void ConvertsASingleIdentifier()
    {
        Assert.Equal("a", DefuddleMathMlToLatex.Convert("<root><math><mi>a</mi></math></root>"));
    }

    [Fact]
    public void ConvertsAnIdentifierWithoutARootWrapper()
    {
        Assert.Equal("b", DefuddleMathMlToLatex.Convert("<math><mi>b</mi></math>"));
    }

    [Fact]
    public void ConvertsSpacedIdentifiersHonoringTheMathvariant()
    {
        Assert.Equal(
            "\\Delta x",
            DefuddleMathMlToLatex.Convert(
                "\n<math xmlns=\"http://www.w3.org/1998/Math/MathML\">\n<mi mathvariant=\"normal\">\u0394</mi>\n<mi>x</mi>\n</math>"
            )
        );
    }

    [Fact]
    public void ConvertsADoubleStruckIdentifierRaisedToAPower()
    {
        Assert.Equal(
            "\\mathbb{R}^{n}",
            DefuddleMathMlToLatex.Convert(
                "\n<math>\n<msup>\n  <mrow>\n    <mi mathvariant=\"double-struck\">R</mi>\n  </mrow>\n  <mrow>\n    <mi>n</mi>\n  </mrow>\n</msup>\n</math>\n"
            )
        );
    }

    [Fact]
    public void ConvertsAnIdentifierWithSurroundingSpacesTrimmed()
    {
        Assert.Equal("a", DefuddleMathMlToLatex.Convert("<root><math><mi> a </mi></math></root>"));
    }

    [Fact]
    public void ConvertsASpecialCharacterAsALaTeXCommand()
    {
        Assert.Equal(
            "\\infty",
            DefuddleMathMlToLatex.Convert("<root><math><mi> &#x221E; </mi></math></root>")
        );
    }

    [Fact]
    public void ConvertsABlankIdentifierAsASpacedTextrm()
    {
        Assert.Equal(
            "\\textrm{ }",
            DefuddleMathMlToLatex.Convert("<root><math><mi>  </mi></math></root>")
        );
    }

    [Fact]
    public void AppliesTheBoldMathvariant()
    {
        Assert.Equal(
            "\\mathbf{x}",
            DefuddleMathMlToLatex.Convert("<math><mi mathvariant=\"bold\">x</mi></math>")
        );
    }

    [Fact]
    public void AppliesTheItalicMathvariant()
    {
        Assert.Equal(
            "\\mathit{x}",
            DefuddleMathMlToLatex.Convert("<math><mi mathvariant=\"italic\">x</mi></math>")
        );
    }

    [Fact]
    public void AppliesTheBoldItalicMathvariant()
    {
        Assert.Equal(
            "\\mathbf{\\mathit{x}}",
            DefuddleMathMlToLatex.Convert("<math><mi mathvariant=\"bold-italic\">x</mi></math>")
        );
    }

    [Fact]
    public void AppliesTheBoldFrakturMathvariant()
    {
        Assert.Equal(
            "\\mathbf{\\mathfrak{x}}",
            DefuddleMathMlToLatex.Convert("<math><mi mathvariant=\"bold-fraktur\">x</mi></math>")
        );
    }

    [Fact]
    public void AppliesTheScriptMathvariant()
    {
        Assert.Equal(
            "\\mathcal{x}",
            DefuddleMathMlToLatex.Convert("<math><mi mathvariant=\"script\">x</mi></math>")
        );
    }

    [Fact]
    public void AppliesTheBoldScriptMathvariant()
    {
        Assert.Equal(
            "\\mathbf{\\mathcal{x}}",
            DefuddleMathMlToLatex.Convert("<math><mi mathvariant=\"bold-script\">x</mi></math>")
        );
    }

    [Fact]
    public void AppliesTheFrakturMathvariant()
    {
        Assert.Equal(
            "\\mathfrak{x}",
            DefuddleMathMlToLatex.Convert("<math><mi mathvariant=\"fraktur\">x</mi></math>")
        );
    }

    [Fact]
    public void AppliesTheSansSerifMathvariant()
    {
        Assert.Equal(
            "\\mathsf{x}",
            DefuddleMathMlToLatex.Convert("<math><mi mathvariant=\"sans-serif\">x</mi></math>")
        );
    }

    [Fact]
    public void AppliesTheBoldSansSerifMathvariant()
    {
        Assert.Equal(
            "\\mathbf{\\mathsf{x}}",
            DefuddleMathMlToLatex.Convert("<math><mi mathvariant=\"bold-sans-serif\">x</mi></math>")
        );
    }

    [Fact]
    public void AppliesTheSansSerifItalicMathvariant()
    {
        Assert.Equal(
            "\\mathsf{\\mathit{x}}",
            DefuddleMathMlToLatex.Convert(
                "<math><mi mathvariant=\"sans-serif-italic\">x</mi></math>"
            )
        );
    }

    [Fact]
    public void AppliesTheSansSerifBoldItalicMathvariant()
    {
        Assert.Equal(
            "\\mathbf{\\mathsf{\\mathit{x}}}",
            DefuddleMathMlToLatex.Convert(
                "<math><mi mathvariant=\"sans-serif-bold-italic\">x</mi></math>"
            )
        );
    }

    [Fact]
    public void AppliesTheMonospaceMathvariant()
    {
        Assert.Equal(
            "\\mathtt{x}",
            DefuddleMathMlToLatex.Convert("<math><mi mathvariant=\"monospace\">x</mi></math>")
        );
    }

    [Fact]
    public void ConvertsAnAccentedCharacterToItsLaTeXCommand()
    {
        Assert.Equal("\\acute{a}", DefuddleMathMlToLatex.Convert("<math><mi>\u00e1</mi></math>"));
    }

    [Fact]
    public void ConvertsAUnicodeMathAlphanumericCharacterToItsLaTeXCommand()
    {
        Assert.Equal(
            "\\mathbf{A}",
            DefuddleMathMlToLatex.Convert("<math><mi>\ud835\udc00</mi></math>")
        );
    }
}
