// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

namespace Defuddle.Tests.MmultiscriptIntegration;

/// <summary>
/// Maps to <c>data/usecases/mathml-to-latex-convertion/converters/mmultiscript.integration.test.ts</c>, <c>describe('mmultiscript (integration)')</c> in <c>mathml-to-latex@1.8.0</c>.
/// </summary>
public sealed class MmultiscriptIntegrationTests
{
    [Fact]
    public void HandlesItAsItWereASubsupTag()
    {
        Assert.Equal(
            "{N a}_{11}^{+}",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\" display=\"block\">\n<mmultiscripts>\n<mrow>\n  <mi>N</mi>\n  <mi>a</mi>\n</mrow>\n<mrow>\n  <mn>11</mn>\n</mrow>\n<mrow>\n  <mi>+</mi>\n</mrow>\n</mmultiscripts>\n</math>"
            )
        );
        Assert.Equal(
            "{N a}_{11}",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\" display=\"block\">\n<mmultiscripts>\n<mrow>\n  <mi>N</mi>\n  <mi>a</mi>\n</mrow>\n<mrow>\n  <mn>11</mn>\n</mrow>\n<none/>\n</mmultiscripts>\n</math>"
            )
        );
        Assert.Equal(
            "{N a}^{+}",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\" display=\"block\">\n<mmultiscripts>\n<mrow>\n  <mi>N</mi>\n  <mi>a</mi>\n</mrow>\n<none/>\n<mrow>\n  <mn>+</mn>\n</mrow>\n</mmultiscripts>\n</math>"
            )
        );
    }

    [Fact]
    public void AddsPrescriptToLatexSubsupExpression()
    {
        Assert.Equal(
            "{}_{b}^{a}X_{d}^{c}",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\" display=\"block\">\n<mmultiscripts>\n\n<mi>X</mi>      <!-- base expression -->  \n\n<mi>d</mi>      <!-- postsubscript -->\n<mi>c</mi>      <!-- postsuperscript -->\n\n<mprescripts />\n<mi>b</mi>      <!-- presubscript -->\n<mi>a</mi>      <!-- presuperscript -->\n\n</mmultiscripts>\n</math>"
            )
        );
        Assert.Equal(
            "{}_{b}X^{c}",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\" display=\"block\">\n<mmultiscripts>\n\n<mi>X</mi>      <!-- base expression -->\n\n<none />        <!-- postsubscript -->\n<mi>c</mi>      <!-- postsuperscript -->\n\n<mprescripts />\n<mi>b</mi>      <!-- presubscript -->\n<none />        <!-- presuperscript -->\n\n</mmultiscripts>\n</math>"
            )
        );
    }

    [Fact]
    public void AddsPrescriptAndIgnoreSubsup()
    {
        Assert.Equal(
            "{}_{b}X",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\" display=\"block\">\n<mmultiscripts>\n<mi>X</mi>      <!-- base expression -->\n<mprescripts />\n<mi>b</mi>      <!-- presubscript -->\n<none />        <!-- presuperscript -->\n\n</mmultiscripts>\n</math>"
            )
        );
    }

    [Fact]
    public void ShouldTrimEmptySpacesAtTheStartAndEnd()
    {
        Assert.Equal(
            "x",
            DefuddleMathMlToLatex.Convert(
                "\n<math xmlns=\"http://www.w3.org/1998/Math/MathML\">\n<mi></mi>\n<mi>x</mi>\n<mi></mi>\n<mi></mi>\n</math>"
            )
        );
    }

    [Fact]
    public void RendersAnOddTrailingScriptAsALoneSubscript()
    {
        Assert.Equal(
            "{N a}_{11}",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\" display=\"block\">\n<mmultiscripts>\n<mrow>\n  <mi>N</mi>\n  <mi>a</mi>\n</mrow>\n<mrow>\n  <mn>11</mn>\n</mrow>\n</mmultiscripts>\n</math>"
            )
        );
    }

    [Fact]
    public void KeepsEveryScriptPairSeparatingPairsWithEmptyAtomsNoDoubleSubscript()
    {
        Assert.Equal(
            "F_{1}^{2}{}_{3}^{4}",
            DefuddleMathMlToLatex.Convert(
                "<math>\n<mmultiscripts>\n  <mi>F</mi>\n  <mn>1</mn><mn>2</mn>\n  <mn>3</mn><mn>4</mn>\n</mmultiscripts>\n</math>"
            )
        );
    }

    [Fact]
    public void FindsMprescriptsAfterMultiplePostscriptPairs()
    {
        Assert.Equal(
            "{}_{9}^{3}X_{5}^{6}{}_{7}^{8}",
            DefuddleMathMlToLatex.Convert(
                "<math>\n<mmultiscripts>\n  <mi>X</mi>\n  <mn>5</mn><mn>6</mn>\n  <mn>7</mn><mn>8</mn>\n  <mprescripts/>\n  <mn>9</mn><mn>3</mn>\n</mmultiscripts>\n</math>"
            )
        );
    }

    [Fact]
    public void AcceptsABaseOnlyElementAsTheSpecAllows()
    {
        Assert.Equal(
            "X",
            DefuddleMathMlToLatex.Convert("<math><mmultiscripts><mi>X</mi></mmultiscripts></math>")
        );
    }

    [Fact]
    public void ThrowsWhenTheBaseIsMissingEntirely()
    {
        var ex = Assert.Throws<Defuddle.MathMlToLatex.InvalidNumberOfChildrenException>(() =>
            DefuddleMathMlToLatex.Convert("<math><mmultiscripts></mmultiscripts></math>")
        );
        Assert.Equal(
            "mmultiscripts tag must have at least 1 children. It's actually 0",
            ex.Message
        );
    }
}
