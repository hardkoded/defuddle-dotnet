// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

namespace Defuddle.Tests.MathVariants;

/// <summary>
/// Maps to <c>describe('math rules variant differences')</c> in <c>tests/math-variants.test.ts</c>. Upstream mocks
/// <c>temml</c> in two tests. The port passes a renderer to <see cref="DefuddleMath.CreateMathRules"/>.
/// </summary>
public sealed class MathRulesVariantDifferencesTests
{
    private const string LatexOnly =
        """<div><script type="math/tex; mode=display" id="target">\frac{a}{b}</script></div>""";

    private const string MathmlOnly =
        """<div><mjx-container id="target"><mjx-assistive-mml><math><mfrac><mi>a</mi><mi>b</mi></mfrac></math></mjx-assistive-mml></mjx-container></div>""";

    [Fact]
    public void CoreKeepsLaTeXOnlyMathAsText()
    {
        var (result, _) = MathVariantsHelpers.Transform("core", LatexOnly);

        Assert.Equal("block", result.GetAttribute("display"));
        Assert.Equal("\\frac{a}{b}", result.GetAttribute("data-latex"));
        Assert.Empty(result.Children);
        Assert.Equal("\\frac{a}{b}", result.TextContent);
    }

    [Fact]
    public void FullConvertsLaTeXOnlyMathToMathML()
    {
        var (result, _) = MathVariantsHelpers.Transform("full", LatexOnly);

        Assert.Equal("block", result.GetAttribute("display"));
        Assert.Equal("\\frac{a}{b}", result.GetAttribute("data-latex"));
        Assert.NotNull(result.QuerySelector("mfrac"));
    }

    [Fact]
    public void FullFallsBackToLaTeXTextWhenLaTeXConversionThrows()
    {
        var rules = DefuddleMath.CreateMathRules(
            (_, _) => throw new InvalidOperationException("boom")
        );
        var (result, _) = MathVariantsHelpers.Transform(rules, LatexOnly);

        Assert.Empty(result.Children);
        Assert.Equal("\\frac{a}{b}", result.TextContent);
    }

    [Fact]
    public void FullFallsBackToLaTeXTextWhenConversionYieldsNoMathElement()
    {
        var rules = DefuddleMath.CreateMathRules((_, _) => "<span></span>");
        var (result, _) = MathVariantsHelpers.Transform(rules, LatexOnly);

        Assert.Empty(result.Children);
        Assert.Equal("\\frac{a}{b}", result.TextContent);
    }

    [Fact]
    public void CoreLeavesDataLatexEmptyForMathMLWithoutALaTeXSource()
    {
        var (result, _) = MathVariantsHelpers.Transform("core", MathmlOnly);

        Assert.Equal(string.Empty, result.GetAttribute("data-latex"));
        Assert.NotNull(result.QuerySelector("mfrac"));
    }

    [Fact]
    public void FullDerivesDataLatexFromMathMLWithoutALaTeXSource()
    {
        var (result, _) = MathVariantsHelpers.Transform("full", MathmlOnly);

        Assert.Equal("\\frac{a}{b}", result.GetAttribute("data-latex"));
        Assert.NotNull(result.QuerySelector("mfrac"));
    }

    [Fact]
    public void FullKeepsMathMLAndEmptyDataLatexWhenMathMLConversionThrows()
    {
        // Upstream mocks the converter. A fraction with one child makes it throw.
        var (result, _) = MathVariantsHelpers.Transform(
            "full",
            MathmlOnly.Replace("<mi>b</mi>", string.Empty)
        );

        Assert.Equal(string.Empty, result.GetAttribute("data-latex"));
        Assert.NotNull(result.QuerySelector("mfrac"));
    }
}
