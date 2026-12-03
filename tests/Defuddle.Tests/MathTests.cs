// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

using AngleSharp.Html.Parser;
using Defuddle;

namespace Defuddle.Tests;

/// <summary>
/// Tests of the defuddle math module (<c>elements/math.base.ts</c>). Defuddle's own tests are not part of vercel/ai, so these
/// have no upstream <c>it</c> to port.
/// </summary>
public sealed class MathTests
{
    private static string Convert(string body) =>
        DefuddlePipeline
            .ToMarkdown(
                $"<html><head><title>T</title></head><body><article><p>Intro paragraph with enough words to be content.</p>{body}</article></body></html>",
                "https://math.test/",
                null
            )
            .Content;

    [Fact]
    public void KatexAnnotationBecomesLatex()
    {
        var md = Convert(
            "<p>Value <span class=\"katex\"><span class=\"katex-mathml\"><math><semantics><mrow><mi>x</mi></mrow><annotation encoding=\"application/x-tex\">x^2</annotation></semantics></math></span><span class=\"katex-html\" aria-hidden=\"true\">x2</span></span> here.</p>"
        );

        Assert.Contains("$x^2$", md);
    }

    [Fact]
    public void MathJaxTexScriptBecomesLatex()
    {
        var md = Convert("<p>Sum <script type=\"math/tex\">\\alpha+\\beta</script> done.</p>");

        Assert.Contains("$\\alpha+\\beta$", md);
    }

    [Fact]
    public void ExtractLatexFromImageSrcDecodesQueryAndPath()
    {
        Assert.Equal(
            "\\frac{a}{b}",
            DefuddleMathBase.ExtractLatexFromImageSrc(
                "https://x.test/render?latex=%5Cfrac%7Ba%7D%7Bb%7D"
            )
        );
        Assert.Equal(
            "\\sum x",
            DefuddleMathBase.ExtractLatexFromImageSrc("https://x.test/%5Csum%20x")
        );
        Assert.Null(DefuddleMathBase.ExtractLatexFromImageSrc("https://x.test/plain.png"));
    }

    [Fact]
    public void WrapRawLatexDelimitersWrapsOnlyWithMathLibrary()
    {
        var parser = new HtmlParser();
        var withLib = parser.ParseDocument(
            "<html><head><script src=\"https://cdn/katex.min.js\"></script></head><body><p id=\"p\">Cost $5 and $x_1 + \\alpha$ end.</p></body></html>"
        );
        DefuddleMathBase.WrapRawLatexDelimiters(withLib.GetElementById("p")!, withLib);
        var math = Assert.Single(withLib.QuerySelectorAll("math"));
        Assert.Equal("x_1 + \\alpha", math.GetAttribute("data-latex"));
        Assert.Equal("inline", math.GetAttribute("display"));

        var withoutLib = parser.ParseDocument(
            "<html><body><p id=\"p\">$x_1 + \\alpha$</p></body></html>"
        );
        DefuddleMathBase.WrapRawLatexDelimiters(withoutLib.GetElementById("p")!, withoutLib);
        Assert.Empty(withoutLib.QuerySelectorAll("math"));
    }

    [Fact]
    public void MathJaxChtmlIsRebuiltAsMathMl()
    {
        var doc = new HtmlParser().ParseDocument(
            "<html><body><mjx-container><mjx-math display=\"true\"><mjx-mfrac><mjx-frac><mjx-num><mjx-mn><mjx-c>1</mjx-c></mjx-mn></mjx-num><mjx-den><mjx-mi><mjx-c>x</mjx-c></mjx-mi></mjx-den></mjx-frac></mjx-mfrac></mjx-math></mjx-container></body></html>"
        );
        var data = DefuddleMathBase.GetMathMLFromElement(doc.QuerySelector("mjx-container")!);

        Assert.NotNull(data);
        Assert.True(data!.IsBlock);
        Assert.Contains("<mfrac><mn>1</mn><mi>x</mi></mfrac>", data.Mathml);
    }
}
