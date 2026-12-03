// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

using AngleSharp.Dom;

namespace Defuddle.Tests.MathVariants;

/// <summary>
/// Maps to <c>describe.each(['core', 'full'])('math rules (%s)')</c> in <c>tests/math-variants.test.ts</c>. "core" is the
/// rules of <c>math.core.ts</c>, "full" those of <c>math.full.ts</c>.
/// </summary>
public sealed class MathRulesTests
{
    [Theory]
    [InlineData("core")]
    [InlineData("full")]
    public void CopiesExistingMathMLAndSetsMathAttributes(string variant)
    {
        var (result, _) = MathVariantsHelpers.Transform(variant, MathVariantsHelpers.DataMathml);

        Assert.Equal("math", result.LocalName);
        Assert.Equal(MathVariantsHelpers.MathmlNamespace, result.GetAttribute("xmlns"));
        Assert.Equal("inline", result.GetAttribute("display"));
        Assert.Equal("x", result.GetAttribute("data-latex"));
        Assert.Equal("x", result.QuerySelector("mi")?.TextContent);
    }

    [Theory]
    [InlineData("core")]
    [InlineData("full")]
    public void TransformsClonedContentInItsOwnerDocumentWithoutMutatingTheOriginal(string variant)
    {
        var document = TestHelpers.ParseDocument(
            $"<html><body>{MathVariantsHelpers.DataMathml}</body></html>"
        );
        var originalHtml = document.DocumentElement.OuterHtml;
        var clone = (IElement)document.DocumentElement.Clone(true);
        var element = clone.QuerySelector("#target")!;

        // The pipeline passes the original document while transforming cloned nodes.
        var result = MathVariantsHelpers.Rules(variant)[0].Transform(element, document);
        Assert.Same(element.Owner, result.Owner);
        element.Replace(result);

        Assert.Equal("x", clone.QuerySelector("math mi")?.TextContent);
        Assert.Equal("x", clone.QuerySelector("math")?.GetAttribute("data-latex"));
        Assert.Null(clone.QuerySelector("script[type^=\"math/\"], .MathJax_Preview"));
        Assert.Equal("keep", clone.QuerySelector("p")?.TextContent);
        Assert.Equal(originalHtml, document.DocumentElement.OuterHtml);
    }

    [Theory]
    [InlineData("core")]
    [InlineData("full")]
    public void RemovesSiblingMathScriptsAndPreviewsButKeepsOtherContent(string variant)
    {
        var (_, parent) = MathVariantsHelpers.Transform(variant, MathVariantsHelpers.DataMathml);

        Assert.Null(parent.QuerySelector("script[type^=\"math/\"]"));
        Assert.Null(parent.QuerySelector(".MathJax_Preview"));
        Assert.Equal("keep", parent.QuerySelector("p")?.TextContent);
    }

    [Theory]
    [InlineData("core")]
    [InlineData("full")]
    public void KeepsSiblingMathScriptsWhenTheTargetIsItselfAMathScript(string variant)
    {
        var (_, parent) = MathVariantsHelpers.Transform(
            variant,
            """<div><script type="math/tex" id="target">a^2</script><script type="math/tex">b^2</script></div>"""
        );

        Assert.Equal(2, parent.QuerySelectorAll("script[type=\"math/tex\"]").Length);
    }

    [Theory]
    [InlineData("core")]
    [InlineData("full")]
    public void ReadsBlockDisplayAndLaTeXFromAlttext(string variant)
    {
        var (result, _) = MathVariantsHelpers.Transform(variant, MathVariantsHelpers.BlockAlttext);

        Assert.Equal("block", result.GetAttribute("display"));
        Assert.Equal("x+1", result.GetAttribute("data-latex"));
        Assert.Equal(3, result.QuerySelectorAll("mi, mo, mn").Length);
    }

    [Theory]
    [InlineData("core")]
    [InlineData("full")]
    public void ReadsLaTeXFromAKaTeXAnnotation(string variant)
    {
        var (result, _) = MathVariantsHelpers.Transform(variant, MathVariantsHelpers.Katex);

        Assert.Equal("y", result.GetAttribute("data-latex"));
        Assert.Equal("y", result.QuerySelector("annotation")?.TextContent);
    }
}
