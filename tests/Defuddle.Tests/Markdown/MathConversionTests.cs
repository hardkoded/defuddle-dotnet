// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

namespace Defuddle.Tests.Markdown;

/// <summary>Port of <c>describe('math conversion')</c> in <c>tests/markdown.test.ts</c>.</summary>
public sealed class MathConversionTests
{
    [Fact]
    public void ShouldPreferMathMLOverDegradedDataLatex()
    {
        var markdown = MarkdownConverter.CreateMarkdownContent(
            """
                            <p>
                                Test
                                <math data-latex="fan-outfan-in">
                                    <mrow>
                                        <msqrt><mi>x</mi></msqrt>
                                        <mo>&#x2190;</mo>
                                        <mi>y</mi>
                                    </mrow>
                                </math>
                            </p>
            """,
            "https://example.com"
        );
        Assert.Contains("\\sqrt", markdown);
        Assert.Contains("\\leftarrow", markdown);
        Assert.DoesNotContain("fan-outfan-in", markdown);
    }

    [Fact]
    public void ShouldPreferComplexMathMLOverRenderedTextDataLatex()
    {
        var markdown = MarkdownConverter.CreateMarkdownContent(
            """
                            <p>
                                <math display="inline" data-latex="rt(θ)=πθ(at|st)πθold(at|st)">
                                    <mrow>
                                        <msub><mi>r</mi><mi>t</mi></msub>
                                        <mo stretchy="false">(</mo><mi>θ</mi><mo stretchy="false">)</mo>
                                        <mo>=</mo>
                                        <mfrac>
                                            <mrow>
                                                <msub><mi>π</mi><mrow><mi>θ</mi></mrow></msub>
                                                <mo stretchy="false">(</mo>
                                                <msub><mi>a</mi><mi>t</mi></msub>
                                                <mo stretchy="false">|</mo>
                                                <msub><mi>s</mi><mi>t</mi></msub>
                                                <mo stretchy="false">)</mo>
                                            </mrow>
                                            <mrow>
                                                <msub>
                                                    <mi>π</mi>
                                                    <mrow><msub><mi>θ</mi><mrow><mtext>old</mtext></mrow></msub></mrow>
                                                </msub>
                                                <mo stretchy="false">(</mo>
                                                <msub><mi>a</mi><mi>t</mi></msub>
                                                <mo stretchy="false">|</mo>
                                                <msub><mi>s</mi><mi>t</mi></msub>
                                                <mo stretchy="false">)</mo>
                                            </mrow>
                                        </mfrac>
                                    </mrow>
                                </math>
                            </p>
            """,
            "https://example.com"
        );
        Assert.Contains("$$", markdown);
        Assert.Contains("\\frac", markdown);
        Assert.Contains("r_{t}", markdown);
        Assert.Contains("\\pi_{\\theta}", markdown);
        Assert.Contains("\\theta_{\\text{old}}", markdown);
        Assert.DoesNotContain("rt(θ)=πθ(at|st)πθold(at|st)", markdown);
    }

    [Fact]
    public void ShouldWrapBlockAlignedMathMLInAnAlignedEnvironment()
    {
        var markdown = MarkdownConverter.CreateMarkdownContent(
            """
                            <p>
                                <math display="block">
                                    <mtable>
                                        <mtr>
                                            <mtd><mi>a</mi></mtd>
                                            <mtd><mo>=</mo></mtd>
                                            <mtd><mi>b</mi></mtd>
                                        </mtr>
                                        <mtr>
                                            <mtd><mi>c</mi></mtd>
                                            <mtd><mo>=</mo></mtd>
                                            <mtd><mi>d</mi></mtd>
                                        </mtr>
                                    </mtable>
                                </math>
                            </p>
            """,
            "https://example.com"
        );
        Assert.Contains("$$", markdown);
        Assert.Contains("\\begin{aligned}", markdown);
        Assert.Contains("&", markdown);
        Assert.Contains("\\\\", markdown);
        Assert.Contains("\\end{aligned}", markdown);
    }

    [Fact]
    public void ShouldTreatParagraphOnlyInlineMathAsBlockMath()
    {
        var markdown = MarkdownConverter.CreateMarkdownContent(
            "\n\t\t\t\t<p><math display=\"inline\" data-latex=\"x^2\">x2</math></p>\n\t\t\t",
            "https://example.com"
        );
        Assert.Equal("$$\nx^2\n$$", markdown.Trim());
    }

    [Fact]
    public void ShouldPreserveValidInlineDataLatexWithoutMathML()
    {
        var markdown = MarkdownConverter.CreateMarkdownContent(
            "\n\t\t\t\t<p>Value <math data-latex=\"x^2\">x2</math> now.</p>\n\t\t\t",
            "https://example.com"
        );
        Assert.Contains("Value $x^2$ now.", markdown);
    }

    [Fact]
    public void ShouldNotDoubleWrapExistingLaTeXEnvironments()
    {
        var markdown = MarkdownConverter.CreateMarkdownContent(
            """
                            <p><math data-latex="\begin{align*}a&=b\\c&=d\end{align*}">\begin{align*}a&=b\\c&=d\end{align*}</math></p>
            """,
            "https://example.com"
        );
        Assert.Contains("\\begin{align*}", markdown);
        Assert.Contains("\\end{align*}", markdown);
        Assert.DoesNotContain("\\begin{aligned}", markdown);
    }
}
