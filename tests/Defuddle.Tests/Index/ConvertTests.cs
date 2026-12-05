// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

namespace Defuddle.Tests.Index;

/// <summary>
/// Maps to <c>index.test.ts</c>, <c>describe('#convert')</c> in <c>mathml-to-latex@1.8.0</c>.
/// </summary>
public sealed class ConvertTests
{
    [Fact]
    public void ShouldConvertProperlyToEpsilon()
    {
        Assert.Equal(
            "d = \\left(\\frac{q^{2} L}{2 \\pi \\epsilon_{0} m g}\\right)^{1 / 3}",
            DefuddleMathMlToLatex.Convert(
                "\n<math xmlns=\"http://www.w3.org/1998/Math/MathML\">\n  <mi>d</mi>\n  <mo>=</mo>\n  <msup>\n    <mrow>\n      <mfenced separators=\"|\">\n        <mrow>\n          <mfrac>\n            <mrow>\n              <msup>\n                <mrow>\n                  <mi>q</mi>\n                </mrow>\n                <mrow>\n                  <mn>2</mn>\n                </mrow>\n              </msup>\n              <mi>L</mi>\n            </mrow>\n            <mrow>\n              <mn>2</mn>\n              <mi>\u03c0</mi>\n              <msub>\n                <mrow>\n                  <mi>\u03f5</mi>\n                </mrow>\n                <mrow>\n                  <mn>0</mn>\n                </mrow>\n              </msub>\n              <mi>m</mi>\n              <mi>g</mi>\n            </mrow>\n          </mfrac>\n        </mrow>\n      </mfenced>\n    </mrow>\n    <mrow>\n      <mn>1</mn>\n      <mo>/</mo>\n      <mn>3</mn>\n    </mrow>\n  </msup>\n</math>\n"
            )
        );
    }

    [Fact]
    public void ShouldConvertProperlyToMu()
    {
        Assert.Equal(
            "2 \\mu s",
            DefuddleMathMlToLatex.Convert(
                "\n<math xmlns=\"http://www.w3.org/1998/Math/MathML\">\n  <mn>2</mn>\n  <mi>\u00b5</mi>\n  <mi>s</mi>\n</math>\n"
            )
        );
    }

    [Fact]
    public void ShouldConvertProperlyToCdotOnText()
    {
        Assert.Equal(
            "\\text{kg}\\cdot\\text{m}^{2}",
            DefuddleMathMlToLatex.Convert(
                "\n<math xmlns=\"http://www.w3.org/1998/Math/MathML\">\n  <mtext>kg\u22c5m\u00b2</mtext>\n</math>\n"
            )
        );
    }

    [Fact]
    public void ShouldConvertAlternativeToImath()
    {
        Assert.Equal(
            "E \\left(W_{\\imath}\\right) = \\mu",
            DefuddleMathMlToLatex.Convert(
                "\n<math xmlns=\"http://www.w3.org/1998/Math/MathML\">\n  <mi>E</mi>\n  <mfenced separators=\"|\">\n    <mrow>\n      <msub>\n        <mrow>\n          <mi>W</mi>\n        </mrow>\n        <mrow>\n          <mi>\u0131</mi>\n        </mrow>\n      </msub>\n    </mrow>\n  </mfenced>\n  <mo>=</mo>\n  <mi>\u03bc</mi>\n</math>\n"
            )
        );
    }

    [Fact]
    public void ShouldConvertAlternativeSquareToBlacksquare()
    {
        Assert.Equal(
            "2 \\blacksquare s",
            DefuddleMathMlToLatex.Convert(
                "\n<math xmlns=\"http://www.w3.org/1998/Math/MathML\">\n  <mn>2</mn>\n  <mi>\u220e</mi>\n  <mi>s</mi>\n</math>\n"
            )
        );
    }

    [Fact]
    public void ShouldConvertToOmegaForTagMi()
    {
        Assert.Equal(
            "\\Omega",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\u2126</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToTimesForTagMo()
    {
        Assert.Equal(
            "\\times",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mo>\u00d7</mo></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToDfrac12ForTagMn()
    {
        Assert.Equal(
            "\\dfrac{1}{2}",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mn>\u00bd</mn></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToMuForTagMi()
    {
        Assert.Equal(
            "\\mu",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\u00b5</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToThetaForTagMi()
    {
        Assert.Equal(
            "\\theta",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\u03b8</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToCheckmarkForTagMo()
    {
        Assert.Equal(
            "\\checkmark",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mo>\u2713</mo></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToLangleForTagMo()
    {
        Assert.Equal(
            "\\langle",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mo>\u2329</mo></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToLangleForTagMo2()
    {
        Assert.Equal(
            "\\langle",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mo>\u27e8</mo></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToRangleForTagMo()
    {
        Assert.Equal(
            "\\rangle",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mo>\u27e9</mo></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToDfrac14ForTagMn()
    {
        Assert.Equal(
            "\\dfrac{1}{4}",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mn>\u00bc</mn></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToLdotsForTagMo()
    {
        Assert.Equal(
            "\\ldots",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mo>\u2026</mo></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToHbarForTagMi()
    {
        Assert.Equal(
            "\\hbar",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\u210f</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToMathfrakRForTagMi()
    {
        Assert.Equal(
            "\\mathfrak{R}",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\u211c</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToThetaForTagMi2()
    {
        Assert.Equal(
            "\\theta",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\u0472</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToEmptysetForTagMi()
    {
        Assert.Equal(
            "\\emptyset",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\u00d8</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToVarrhoForTagMi()
    {
        Assert.Equal(
            "\\varrho",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\u03f1</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToPhiForTagMi()
    {
        Assert.Equal(
            "\\phi",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\u03d5</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertTToTForTagMi()
    {
        Assert.Equal(
            "T",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>T</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToCdotForTagMo()
    {
        Assert.Equal(
            "\\cdot",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mo>\u22c5</mo></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertPToPForTagMi()
    {
        Assert.Equal(
            "P",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>P</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToInftyForTagMo()
    {
        Assert.Equal(
            "\\infty",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mo>\u221e</mo></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToNablaForTagMo()
    {
        Assert.Equal(
            "\\nabla",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mo>\u2207</mo></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToEtaForTagMi()
    {
        Assert.Equal(
            "\\eta",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\u03b7</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToMathringAForTagMi()
    {
        Assert.Equal(
            "\\mathring{A}",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\u00c5</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToGammaForTagMi()
    {
        Assert.Equal(
            "\\gamma",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\u0263</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToHbarForTagMi2()
    {
        Assert.Equal(
            "\\hbar",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\u045b</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToMathringAForTagMi2()
    {
        Assert.Equal(
            "\\mathring{A}",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\u212b</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToLfloorForTagMo()
    {
        Assert.Equal(
            "\\lfloor",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mo>\u230a</mo></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToPiForTagMi()
    {
        Assert.Equal(
            "\\pi",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\u03c0</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertTo3ForTagMn()
    {
        Assert.Equal(
            "^{3}",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mn>\u00b3</mn></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToVarepsilonForTagMi()
    {
        Assert.Equal(
            "\\varepsilon",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\u0190</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToMathcalDForTagMi()
    {
        Assert.Equal(
            "\\mathcal{D}",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\ud835\udc9f</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToMathbbRForTagMi()
    {
        Assert.Equal(
            "\\mathbb{R}",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\u211d</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertTo2ForTagMn()
    {
        Assert.Equal(
            "^{2}",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mn>\u00b2</mn></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToMathcalLForTagMi()
    {
        Assert.Equal(
            "\\mathcal{L}",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\u2112</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertTo8ForTagMn()
    {
        Assert.Equal(
            "^{8}",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mn>\u2078</mn></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertTo7ForTagMn()
    {
        Assert.Equal(
            "^{7}",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mn>\u2077</mn></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToDForTagMi()
    {
        Assert.Equal(
            "\\_{D}",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\u2145</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToLceilForTagMo()
    {
        Assert.Equal(
            "\\lceil",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mo>\u2308</mo></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToRceilForTagMo()
    {
        Assert.Equal(
            "\\rceil",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mo>\u2309</mo></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToDdotYForTagMi()
    {
        Assert.Equal(
            "\\ddot{y}",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\u00ff</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToCircleForTagMo()
    {
        Assert.Equal(
            "\\circle",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mo>\u25cf</mo></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToForTagMo()
    {
        Assert.Equal(
            "\\)|",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mo>\u3017</mo></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToSquareForTagMo()
    {
        Assert.Equal(
            "\\square",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mo>\u25ab</mo></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToOmegaForTagMi2()
    {
        Assert.Equal(
            "\\omega",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\u03c9</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToMathcalFForTagMi()
    {
        Assert.Equal(
            "\\mathcal{F}",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\u2131</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToMathcalOForTagMi()
    {
        Assert.Equal(
            "\\mathcal{O}",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\ud835\udcde</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToXForTagMi()
    {
        Assert.Equal(
            "x",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\ud835\udc65</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToYForTagMi()
    {
        Assert.Equal(
            "y",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\ud835\udc66</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToIForTagMi()
    {
        Assert.Equal(
            "i",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\ud835\udc56</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToZForTagMi()
    {
        Assert.Equal(
            "z",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\ud835\udc67</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToJForTagMi()
    {
        Assert.Equal(
            "j",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\ud835\udc57</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToKForTagMi()
    {
        Assert.Equal(
            "k",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\ud835\udc58</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToMathitBForTagMi()
    {
        Assert.Equal(
            "\\mathit{B}",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\ud835\udc35</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToMathcalDForTagMi2()
    {
        Assert.Equal(
            "\\mathcal{D}",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\ud835\udcd3</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToMathitDForTagMi()
    {
        Assert.Equal(
            "\\mathit{D}",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\ud835\udc37</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToMForTagMi()
    {
        Assert.Equal(
            "m",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\ud835\udc5a</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToMathitIForTagMi()
    {
        Assert.Equal(
            "\\mathit{I}",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\ud835\udc3c</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToMathitTForTagMi()
    {
        Assert.Equal(
            "\\mathit{T}",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\ud835\udc47</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToMathitKForTagMi()
    {
        Assert.Equal(
            "\\mathit{K}",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\ud835\udc3e</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToEForTagMi()
    {
        Assert.Equal(
            "e",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\ud835\udc52</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToRForTagMi()
    {
        Assert.Equal(
            "r",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\ud835\udc5f</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToMathitVForTagMi()
    {
        Assert.Equal(
            "\\mathit{V}",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\ud835\udc49</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToMathitAForTagMi()
    {
        Assert.Equal(
            "\\mathit{A}",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\ud835\udc34</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToMathitPForTagMi()
    {
        Assert.Equal(
            "\\mathit{P}",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\ud835\udc43</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToMathcalCForTagMi()
    {
        Assert.Equal(
            "\\mathcal{C}",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\ud835\udc9e</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToEtaForTagMi2()
    {
        Assert.Equal(
            "\\eta",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\u0273</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToNuForTagMi()
    {
        Assert.Equal(
            "\\nu",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\u039d</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToIForTagMi2()
    {
        Assert.Equal(
            "i",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\u2148</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToOmegaForTagMi3()
    {
        Assert.Equal(
            "\\omega",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\u2375</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToOForTagMi()
    {
        Assert.Equal(
            "o",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\u03bf</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToFForTagMi()
    {
        Assert.Equal(
            "f",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\u0192</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToXForTagMi2()
    {
        Assert.Equal(
            "x",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\ud83c\uddfd</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToMathcalEForTagMi()
    {
        Assert.Equal(
            "\\mathcal{E}",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\u2130</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToPForTagMi()
    {
        Assert.Equal(
            "p",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\ud835\udc5d</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToAForTagMi()
    {
        Assert.Equal(
            "a",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\ud835\udc4e</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToMathitSForTagMi()
    {
        Assert.Equal(
            "\\mathit{S}",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\ud835\udc46</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToSForTagMi()
    {
        Assert.Equal(
            "s",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\ud835\udc60</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToOForTagMi2()
    {
        Assert.Equal(
            "o",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\ud835\udc5c</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToBetaForTagMi()
    {
        Assert.Equal(
            "\\beta",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\ud835\udefd</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToMathitCForTagMi()
    {
        Assert.Equal(
            "\\mathit{C}",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\ud835\udc36</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToTForTagMi()
    {
        Assert.Equal(
            "t",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\ud835\udc61</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToMathitRForTagMi()
    {
        Assert.Equal(
            "\\mathit{R}",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\ud835\udc45</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToUForTagMi()
    {
        Assert.Equal(
            "u",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\ud835\udc62</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToBForTagMi()
    {
        Assert.Equal(
            "b",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\ud835\udc4f</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToMathbbQForTagMi()
    {
        Assert.Equal(
            "\\mathbb{Q}",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\u211a</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToHatYForTagMi()
    {
        Assert.Equal(
            "\\hat{y}",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\u0177</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToMathitMForTagMi()
    {
        Assert.Equal(
            "\\mathit{M}",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\ud835\udc40</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToCForTagMi()
    {
        Assert.Equal(
            "c",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\ud835\udc50</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToNForTagMi()
    {
        Assert.Equal(
            "n",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\ud835\udc5b</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToVForTagMi()
    {
        Assert.Equal(
            "v",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\ud835\udc63</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToGForTagMi()
    {
        Assert.Equal(
            "g",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\ud835\udc54</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToForTagMi()
    {
        Assert.Equal(
            ";",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\u037e</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToWpForTagMi()
    {
        Assert.Equal(
            "\\wp",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\u2118</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToMathcalFForTagMi2()
    {
        Assert.Equal(
            "\\mathcal{F}",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\ud835\udcd5</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToCircForTagMi()
    {
        Assert.Equal(
            "\\circ",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\u0d66</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToMathbbDForTagMi()
    {
        Assert.Equal(
            "\\mathbb{D}",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\ud835\udd3b</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToMathcalRForTagMi()
    {
        Assert.Equal(
            "\\mathcal{R}",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\ud835\udd7d</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToPerpForTagMi()
    {
        Assert.Equal(
            "\\perp",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\u2534</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToHatOForTagMi()
    {
        Assert.Equal(
            "\\hat{O}",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\u00d4</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToTimesForTagMi()
    {
        Assert.Equal(
            "\\times",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\u2715</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToThetaForTagMi3()
    {
        Assert.Equal(
            "\\theta",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\u0275</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToMathbbNForTagMi()
    {
        Assert.Equal(
            "\\mathbb{N}",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\u2115</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToBetaForTagMi2()
    {
        Assert.Equal(
            "\\beta",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\u03b2</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertTo0ForTagMn()
    {
        Assert.Equal(
            "_{0}",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mn>\u2080</mn></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertTo1ForTagMn()
    {
        Assert.Equal(
            "_{1}",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mn>\u2081</mn></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertTo2ForTagMn2()
    {
        Assert.Equal(
            "_{2}",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mn>\u2082</mn></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertTo3ForTagMn2()
    {
        Assert.Equal(
            "_{3}",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mn>\u2083</mn></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertTo4ForTagMn()
    {
        Assert.Equal(
            "_{4}",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mn>\u2084</mn></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertTo5ForTagMn()
    {
        Assert.Equal(
            "_{5}",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mn>\u2085</mn></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertTo6ForTagMn()
    {
        Assert.Equal(
            "_{6}",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mn>\u2086</mn></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertTo7ForTagMn2()
    {
        Assert.Equal(
            "_{7}",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mn>\u2087</mn></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertTo8ForTagMn2()
    {
        Assert.Equal(
            "_{8}",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mn>\u2088</mn></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertTo9ForTagMn()
    {
        Assert.Equal(
            "_{9}",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mn>\u2089</mn></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToForTagMo2()
    {
        Assert.Equal(
            "\\(|",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mo>\u27e6</mo></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToForTagMo3()
    {
        Assert.Equal(
            "\\)|",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mo>\u27e7</mo></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToHatEForTagMi()
    {
        Assert.Equal(
            "\\hat{E}",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\u00ca</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToOverlineForTagMo()
    {
        Assert.Equal(
            "\\overline",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mo>\u203e</mo></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToRightarrowForTagMo()
    {
        Assert.Equal(
            "\\rightarrow",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mo>\u2192</mo></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToParallelForTagMo()
    {
        Assert.Equal(
            "\\parallel",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mo>\u2225</mo></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToMathitQForTagMi()
    {
        Assert.Equal(
            "\\mathit{Q}",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\ud835\udc44</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToFForTagMi2()
    {
        Assert.Equal(
            "f",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\ud835\udc53</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToBarIForTagMi()
    {
        Assert.Equal(
            "\\bar{I}",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\u012a</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToApproxForTagMo()
    {
        Assert.Equal(
            "\\approx",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mo>\u2248</mo></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToMidForTagMo()
    {
        Assert.Equal(
            "\\mid",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mo>\u2223</mo></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToMeasuredangleForTagMo()
    {
        Assert.Equal(
            "\\measuredangle",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mo>\u2222</mo></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToPhiForTagMi2()
    {
        Assert.Equal(
            "\\Phi",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\u0553</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToOintForTagMo()
    {
        Assert.Equal(
            "\\oint",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mo>\u222e</mo></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToIntForTagMo()
    {
        Assert.Equal(
            "\\int",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mo>\u222b</mo></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToSumForTagMo()
    {
        Assert.Equal(
            "\\sum",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mo>\u2211</mo></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToProdForTagMo()
    {
        Assert.Equal(
            "\\prod",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mo>\u220f</mo></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToPartialForTagMo()
    {
        Assert.Equal(
            "\\partial",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mo>\u2202</mo></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToForallForTagMo()
    {
        Assert.Equal(
            "\\forall",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mo>\u2200</mo></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToExistsForTagMo()
    {
        Assert.Equal(
            "\\exists",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mo>\u2203</mo></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToInForTagMo()
    {
        Assert.Equal(
            "\\in",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mo>\u2208</mo></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToNiForTagMo()
    {
        Assert.Equal(
            "\\ni",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mo>\u220b</mo></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToProptoForTagMo()
    {
        Assert.Equal(
            "\\propto",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mo>\u221d</mo></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertTo9ForTagMn2()
    {
        Assert.Equal(
            "^{9}",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mn>\u2079</mn></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToMidForTagMo2()
    {
        Assert.Equal(
            "\\mid",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mo>\u239c</mo></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToForTagMo4()
    {
        Assert.Equal(
            "-",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mo>\u23bb</mo></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToLForTagMi()
    {
        Assert.Equal(
            "l",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\ud835\udc59</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToWForTagMi()
    {
        Assert.Equal(
            "w",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\ud835\udd00</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToGgForTagMo()
    {
        Assert.Equal(
            "\\gg",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mo>\u00bb</mo></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToNuForTagMi2()
    {
        Assert.Equal(
            "\\nu",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\u03bd</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToHbarForTagMo()
    {
        Assert.Equal(
            "\\hbar",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mo>\u0127</mo></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToForTagUndefined()
    {
        Assert.Equal(
            "",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><undefined>\u1348</undefined></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToDForTagMi2()
    {
        Assert.Equal(
            "d",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\ud835\udc51</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToPiForTagMi2()
    {
        Assert.Equal(
            "\\pi",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\ud835\udf0b</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToMeasuredangleForTagMo2()
    {
        Assert.Equal(
            "\\measuredangle",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mo>\u29a8</mo></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToPiForTagMi3()
    {
        Assert.Equal(
            "\\pi",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\u043f</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToUparrowForTagMo()
    {
        Assert.Equal(
            "\\uparrow",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mo>\u2b06</mo></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToDownarrowForTagMo()
    {
        Assert.Equal(
            "\\downarrow",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mo>\u2b07</mo></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToLeftarrowForTagMo()
    {
        Assert.Equal(
            "\\leftarrow",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mo>\u2b05</mo></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToRightarrowForTagMo2()
    {
        Assert.Equal(
            "\\rightarrow",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mo>\u2b95</mo></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToEpsilonForTagMi()
    {
        Assert.Equal(
            "\\epsilon",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\u0404</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToRightarrowForTagMo3()
    {
        Assert.Equal(
            "\\Rightarrow",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mo>\u21d2</mo></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToLeftrightarrowForTagMo()
    {
        Assert.Equal(
            "\\Leftrightarrow",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mo>\u21d4</mo></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToLeftarrowForTagMo2()
    {
        Assert.Equal(
            "\\Leftarrow",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mo>\u21d0</mo></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToUparrowForTagMo2()
    {
        Assert.Equal(
            "\\Uparrow",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mo>\u21d1</mo></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToDownarrowForTagMo2()
    {
        Assert.Equal(
            "\\Downarrow",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mo>\u21d3</mo></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToHatForTagMo()
    {
        Assert.Equal(
            "\\hat",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mo>\u02c6</mo></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToForTagMo5()
    {
        Assert.Equal(
            ",",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mo>\u00b8</mo></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToHatEForTagMi2()
    {
        Assert.Equal(
            "\\hat{e}",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\u1ebf</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToMeasuredangleForTagMo3()
    {
        Assert.Equal(
            "\\measuredangle",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mo>\u29aa</mo></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToCentForTagMi()
    {
        Assert.Equal(
            "\\cent",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\u00a2</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToForTagMo6()
    {
        Assert.Equal(
            "-",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mo>\u23bc</mo></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToMathitFForTagMi()
    {
        Assert.Equal(
            "\\mathit{F}",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\ud835\udc39</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToDownarrowForTagMo3()
    {
        Assert.Equal(
            "\\downarrow",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mo>\u2193</mo></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToMathitIForTagMi2()
    {
        Assert.Equal(
            "\\mathit{I}",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\u0399</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToDeltaForTagMi()
    {
        Assert.Equal(
            "\\delta",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\u03b4</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToDownarrowForTagMo4()
    {
        Assert.Equal(
            "\\downarrow",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mo>\u2939</mo></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToRshForTagMo()
    {
        Assert.Equal(
            "\\Rsh",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mo>\u2937</mo></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToLshForTagMo()
    {
        Assert.Equal(
            "\\Lsh",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mo>\u2936</mo></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToDownarrowForTagMo5()
    {
        Assert.Equal(
            "\\downarrow",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mo>\u2935</mo></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToUparrowForTagMo3()
    {
        Assert.Equal(
            "\\uparrow",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mo>\u2934</mo></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToRightarrowForTagMo4()
    {
        Assert.Equal(
            "\\rightarrow",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mo>\u2933</mo></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToDownarrowForTagMo6()
    {
        Assert.Equal(
            "\\downarrow",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mo>\u2938</mo></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToLeftarrowForTagMo3()
    {
        Assert.Equal(
            "\\leftarrow",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mo>\u293a</mo></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToRightarrowForTagMo5()
    {
        Assert.Equal(
            "\\rightarrow",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mo>\u293b</mo></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToBreveAForTagMi()
    {
        Assert.Equal(
            "\\breve{a}",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\u0103</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertTo5ForTagMn2()
    {
        Assert.Equal(
            "^{5}",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mn>\u2075</mn></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToDeltaForTagMi2()
    {
        Assert.Equal(
            "\\Delta",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\u0394</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToHOForTagMi()
    {
        Assert.Equal(
            "\\H{o}",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\u0151</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToHatIForTagMi()
    {
        Assert.Equal(
            "\\hat{I}",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\u00ce</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToPsiForTagMi()
    {
        Assert.Equal(
            "\\psi",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\ud835\udf13</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToVarphiForTagMi()
    {
        Assert.Equal(
            "\\varphi",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\ud835\udf11</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToSqrtForTagMo()
    {
        Assert.Equal(
            "\\sqrt{}",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mo>\u221a</mo></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToHeartsuitForTagMi()
    {
        Assert.Equal(
            "\\heartsuit",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\u2665</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToThetaForTagMi4()
    {
        Assert.Equal(
            "\\theta",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\u03f4</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertTo0ForTagMn2()
    {
        Assert.Equal(
            "^{0}",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mn>\u2070</mn></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToPhiForTagMi3()
    {
        Assert.Equal(
            "\\phi",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\u0278</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToEpsilonForTagMi2()
    {
        Assert.Equal(
            "\\epsilon",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\u0454</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToOForTagMi3()
    {
        Assert.Equal(
            "o",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\u01a1</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertTo0ForTagMi()
    {
        Assert.Equal(
            "0",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\u041e</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToMathbfMForTagMi()
    {
        Assert.Equal(
            "\\mathbf{m}",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\u0e21</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToDotEForTagMi()
    {
        Assert.Equal(
            "\\dot{E}",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\u0116</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToYForTagMi2()
    {
        Assert.Equal(
            "Y",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\u03a5</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToBarAForTagMi()
    {
        Assert.Equal(
            "\\bar{a}",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\u0101</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToCdotForTagMo2()
    {
        Assert.Equal(
            "\\cdot",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mo>\u30fb</mo></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToXForTagMi3()
    {
        Assert.Equal(
            "x",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\u0445</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToEpsilonForTagMi3()
    {
        Assert.Equal(
            "\\epsilon",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\u03b5</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToEpsilonForTagMi4()
    {
        Assert.Equal(
            "\\epsilon",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\ud835\udf00</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToQForTagMi()
    {
        Assert.Equal(
            "q",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\ud835\udc5e</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToMidForTagMo3()
    {
        Assert.Equal(
            "\\mid",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mo>\u00a6</mo></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToMathbfXForTagMi()
    {
        Assert.Equal(
            "\\mathbf{X}",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\ud835\udf86</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToBowtieForTagMo()
    {
        Assert.Equal(
            "\\bowtie",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mo>\u22cb</mo></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToLtimesForTagMo()
    {
        Assert.Equal(
            "\\ltimes",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mo>\u22ca</mo></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToRtimesForTagMo()
    {
        Assert.Equal(
            "\\rtimes",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mo>\u22c9</mo></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToJoinForTagMo()
    {
        Assert.Equal(
            "\\Join",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mo>\u22c8</mo></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToVarphiForTagMi2()
    {
        Assert.Equal(
            "\\varphi",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\u03c6</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToPoundsForTagMo()
    {
        Assert.Equal(
            "\\pounds",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mo>\u00a3</mo></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToMeasuredangleForTagMo4()
    {
        Assert.Equal(
            "\\measuredangle",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mo>\u29ab</mo></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToMeasuredangleForTagMo5()
    {
        Assert.Equal(
            "\\measuredangle",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mo>\u29a9</mo></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToUparrowForTagMo4()
    {
        Assert.Equal(
            "\\uparrow",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mo>\u2191</mo></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToSquareForTagMo2()
    {
        Assert.Equal(
            "\\square",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mo>\u25b1</mo></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToBlacksquareForTagMo()
    {
        Assert.Equal(
            "\\blacksquare",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mo>\u25b0</mo></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToSquareForTagMo3()
    {
        Assert.Equal(
            "\\square",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mo>\u25af</mo></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToBlacksquareForTagMo2()
    {
        Assert.Equal(
            "\\blacksquare",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mo>\u25ae</mo></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToSquareForTagMo4()
    {
        Assert.Equal(
            "\\square",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mo>\u25ad</mo></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToMathbfEForTagMi()
    {
        Assert.Equal(
            "\\mathbf{E}",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\u0395</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToNeqForTagMo()
    {
        Assert.Equal(
            "\\neq",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mo>\u2260</mo></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToEquivForTagMo()
    {
        Assert.Equal(
            "\\equiv",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mo>\u2261</mo></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToLeqForTagMo()
    {
        Assert.Equal(
            "\\leq",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mo>\u2264</mo></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToGeqForTagMo()
    {
        Assert.Equal(
            "\\geq",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mo>\u2265</mo></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToSubsetForTagMo()
    {
        Assert.Equal(
            "\\subset",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mo>\u2282</mo></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToSupsetForTagMo()
    {
        Assert.Equal(
            "\\supset",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mo>\u2283</mo></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToSubseteqForTagMo()
    {
        Assert.Equal(
            "\\subseteq",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mo>\u2286</mo></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToSupseteqForTagMo()
    {
        Assert.Equal(
            "\\supseteq",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mo>\u2287</mo></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToUlcornerForTagMo()
    {
        Assert.Equal(
            "\\ulcorner",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mo>\u29a3</mo></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToBigodotForTagMo()
    {
        Assert.Equal(
            "\\bigodot",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mo>\u2a2e</mo></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToCirclearrowleftForTagMo()
    {
        Assert.Equal(
            "\\circlearrowleft",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mo>\u27f2</mo></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToCirclearrowrightForTagMo()
    {
        Assert.Equal(
            "\\circlearrowright",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mo>\u27f3</mo></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToLeftarrowForTagMo4()
    {
        Assert.Equal(
            "\\leftarrow",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mo>\u27f5</mo></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToRightarrowForTagMo6()
    {
        Assert.Equal(
            "\\rightarrow",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mo>\u27f6</mo></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToMathcalRForTagMi2()
    {
        Assert.Equal(
            "\\mathcal{R}",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\u211f</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToAlphaForTagMi()
    {
        Assert.Equal(
            "\\alpha",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\u03b1</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToForTagMi2()
    {
        Assert.Equal(
            "",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\u0924</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToNearrowForTagMo()
    {
        Assert.Equal(
            "\\nearrow",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mo>\u2197</mo></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToMForTagMi2()
    {
        Assert.Equal(
            "m",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\u1e41</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToXiForTagMi()
    {
        Assert.Equal(
            "\\Xi",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\ud835\udeb5</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToMathitJForTagMi()
    {
        Assert.Equal(
            "\\mathit{J}",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\ud835\udc3d</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToBoxForTagMo()
    {
        Assert.Equal(
            "\\Box",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mo>\u25fb</mo></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToMathitXForTagMi()
    {
        Assert.Equal(
            "\\mathit{X}",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\ud835\udc4b</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToMathitYForTagMi()
    {
        Assert.Equal(
            "\\mathit{Y}",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\ud835\udc4c</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToPhiForTagMi4()
    {
        Assert.Equal(
            "\\Phi",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\u0424</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToThetaForTagMi5()
    {
        Assert.Equal(
            "\\theta",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\u236c</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToTauForTagMi()
    {
        Assert.Equal(
            "\\tau",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\u03c4</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToMathsfBForTagMi()
    {
        Assert.Equal(
            "\\mathsf{B}",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\u0392</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToForTagMo7()
    {
        Assert.Equal(
            "/",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mo>\u29f8</mo></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToBackslashForTagMo()
    {
        Assert.Equal(
            "\\backslash",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mo>\u29f9</mo></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToTopForTagMo()
    {
        Assert.Equal(
            "\\top",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mo>\u22a4</mo></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToBarOForTagMi()
    {
        Assert.Equal(
            "\\bar{O}",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\u014c</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToYenForTagMo()
    {
        Assert.Equal(
            "\\yen",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mo>\u00a5</mo></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToForTagMo8()
    {
        Assert.Equal(
            "^{(}",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mo>\u207d</mo></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToForTagMo9()
    {
        Assert.Equal(
            "^{)}",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mo>\u207e</mo></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToForTagMo10()
    {
        Assert.Equal(
            "\\(|",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mo>\u2987</mo></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToForTagMo11()
    {
        Assert.Equal(
            "|\\)",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mo>\u2988</mo></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToEmptysetForTagMo()
    {
        Assert.Equal(
            "\\emptyset",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mo>\u2205</mo></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToTextcircled1ForTagMi()
    {
        Assert.Equal(
            "\\textcircled{1}",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\u2460</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToTextcircled2ForTagMi()
    {
        Assert.Equal(
            "\\textcircled{2}",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\u2461</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToTextcircled3ForTagMi()
    {
        Assert.Equal(
            "\\textcircled{3}",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\u2462</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToTextcircled4ForTagMi()
    {
        Assert.Equal(
            "\\textcircled{4}",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\u2463</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToTextcircled5ForTagMi()
    {
        Assert.Equal(
            "\\textcircled{5}",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\u2464</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToTextcircled6ForTagMi()
    {
        Assert.Equal(
            "\\textcircled{6}",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\u2465</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToTextcircled7ForTagMi()
    {
        Assert.Equal(
            "\\textcircled{7}",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\u2466</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToTextcircled8ForTagMi()
    {
        Assert.Equal(
            "\\textcircled{8}",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\u2467</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToTextcircled9ForTagMi()
    {
        Assert.Equal(
            "\\textcircled{9}",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\u2468</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToTextcircled10ForTagMi()
    {
        Assert.Equal(
            "\\textcircled{10}",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\u2469</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToTextcircled11ForTagMi()
    {
        Assert.Equal(
            "\\textcircled{11}",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\u246a</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToTextcircled12ForTagMi()
    {
        Assert.Equal(
            "\\textcircled{12}",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\u246b</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToTextcircled13ForTagMi()
    {
        Assert.Equal(
            "\\textcircled{13}",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\u246c</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToTextcircled14ForTagMi()
    {
        Assert.Equal(
            "\\textcircled{14}",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\u246d</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToTextcircled15ForTagMi()
    {
        Assert.Equal(
            "\\textcircled{15}",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\u246e</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToTextcircled16ForTagMi()
    {
        Assert.Equal(
            "\\textcircled{16}",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\u246f</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToTextcircled17ForTagMi()
    {
        Assert.Equal(
            "\\textcircled{17}",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\u2470</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToTextcircled18ForTagMi()
    {
        Assert.Equal(
            "\\textcircled{18}",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\u2471</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToTextcircled19ForTagMi()
    {
        Assert.Equal(
            "\\textcircled{19}",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\u2472</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToTextcircled20ForTagMi()
    {
        Assert.Equal(
            "\\textcircled{20}",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\u2473</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToTextcircled0ForTagMi()
    {
        Assert.Equal(
            "\\textcircled{0}",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\u24ea</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToMathitNForTagMi()
    {
        Assert.Equal(
            "\\mathit{N}",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\ud835\udc41</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToAcuteUForTagMi()
    {
        Assert.Equal(
            "\\acute{U}",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\u00da</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToVForTagMi2()
    {
        Assert.Equal(
            "v",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\ud835\ude9f</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToVarphiForTagMi3()
    {
        Assert.Equal(
            "\\varphi",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\ud835\udedf</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToSsForTagMi()
    {
        Assert.Equal(
            "\\ss",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\u00df</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToForTagMo12()
    {
        Assert.Equal(
            "+",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mo>\u5341</mo></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToPmForTagMo()
    {
        Assert.Equal(
            "\\pm",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mo>\u571f</mo></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToUpsilonForTagMi()
    {
        Assert.Equal(
            "\\upsilon",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\u028b</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToEllForTagMi()
    {
        Assert.Equal(
            "\\ell",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\u026d</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToLambdaForTagMi()
    {
        Assert.Equal(
            "\\lambda",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\u03bb</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToGammaForTagMi2()
    {
        Assert.Equal(
            "\\Gamma",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\u04f6</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToMidForTagMo4()
    {
        Assert.Equal(
            "\\mid",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mo>\u23a5</mo></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToRhoForTagMi()
    {
        Assert.Equal(
            "\\rho",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\u03c1</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToMathbbPForTagMi()
    {
        Assert.Equal(
            "\\mathbb{P}",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\u2119</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToForTagMo13()
    {
        Assert.Equal(
            ":",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mo>\u0589</mo></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToHbarForTagMi3()
    {
        Assert.Equal(
            "\\hbar",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\u040b</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToAForTagMi2()
    {
        Assert.Equal(
            "a",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\u0430</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToPForTagMi2()
    {
        Assert.Equal(
            "p",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\u0440</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToXForTagMi4()
    {
        Assert.Equal(
            "x",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\ud835\udccd</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToYForTagMi3()
    {
        Assert.Equal(
            "y",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\ud835\udcce</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToZForTagMi2()
    {
        Assert.Equal(
            "z",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\ud835\udccf</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToMathcalAForTagMi()
    {
        Assert.Equal(
            "\\mathcal{A}",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\ud835\udcd0</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToOminusForTagMo()
    {
        Assert.Equal(
            "\\ominus",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mo>\u29b5</mo></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToMeasuredangleForTagMo6()
    {
        Assert.Equal(
            "\\measuredangle",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mo>\u29ac</mo></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToMeasuredangleForTagMo7()
    {
        Assert.Equal(
            "\\measuredangle",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mo>\u29ae</mo></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToDdotOForTagMi()
    {
        Assert.Equal(
            "\\ddot{o}",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\u00f6</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToTriangleForTagMo()
    {
        Assert.Equal(
            "\\triangle",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mo>\u22bf</mo></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToDaggerForTagMo()
    {
        Assert.Equal(
            "\\dagger",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mo>\u2020</mo></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToMathitHForTagMi()
    {
        Assert.Equal(
            "\\mathit{H}",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\ud835\udc3b</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToWForTagMi2()
    {
        Assert.Equal(
            "w",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\ud835\udc64</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToMathitOForTagMi()
    {
        Assert.Equal(
            "\\mathit{O}",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\ud835\udc42</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToMathitUForTagMi()
    {
        Assert.Equal(
            "\\mathit{U}",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\ud835\udc48</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToPrimeForTagMo()
    {
        Assert.Equal(
            "\\prime",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mo>\u0e40</mo></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToDdotUForTagMi()
    {
        Assert.Equal(
            "\\ddot{u}",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\u00fc</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToLambdaForTagMi2()
    {
        Assert.Equal(
            "\\lambda",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\ud835\udf06</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToLlForTagMo()
    {
        Assert.Equal(
            "\\ll",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mo>\u00ab</mo></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToGammaForTagMi3()
    {
        Assert.Equal(
            "\\gamma",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\u03b3</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToMathsfAForTagMi()
    {
        Assert.Equal(
            "\\mathsf{A}",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\u0391</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToNForTagMo()
    {
        Assert.Equal(
            "^{n}",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mo>\u207f</mo></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToCircForTagMo()
    {
        Assert.Equal(
            "\\circ",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mo>\u2218</mo></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToRhoForTagMi2()
    {
        Assert.Equal(
            "\\rho",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\u2374</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToCdotForTagMo3()
    {
        Assert.Equal(
            "\\cdot",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mo>\u2981</mo></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToCheckmarkForTagMo2()
    {
        Assert.Equal(
            "\\checkmark",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mo>\u2714</mo></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToTimesForTagMo2()
    {
        Assert.Equal(
            "\\times",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mo>\u2717</mo></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToForTagMo14()
    {
        Assert.Equal(
            "\\&",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mo>&</mo></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToForTagMi3()
    {
        Assert.Equal(
            "\\&",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>&</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToParallelForTagMo2()
    {
        Assert.Equal(
            "\\parallel",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mo>\u2016</mo></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToParallelForTagMi()
    {
        Assert.Equal(
            "\\parallel",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\u2016</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToMidForTagMo5()
    {
        Assert.Equal(
            "\\mid",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mo>\u2502</mo></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToMidForTagMi()
    {
        Assert.Equal(
            "\\mid",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\u2502</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToForTagMo15()
    {
        Assert.Equal(
            "\\%",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mo>%</mo></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToForTagMi4()
    {
        Assert.Equal(
            "\\%",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>%</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToTextForTagMo()
    {
        Assert.Equal(
            "\\text{``}",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mo>\u201c</mo></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToTextForTagMi()
    {
        Assert.Equal(
            "\\text{``}",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\u201c</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToForTagMo16()
    {
        Assert.Equal(
            "\\\"",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mo>\u201d</mo></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToForTagMi5()
    {
        Assert.Equal(
            "\\\"",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\u201d</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToTildeNForTagMi()
    {
        Assert.Equal(
            "\\tilde{n}",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\u00f1</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToLangleForTagMi()
    {
        Assert.Equal(
            "\\langle",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\u2329</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToRangleForTagMo2()
    {
        Assert.Equal(
            "\\rangle",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mo>\u232a</mo></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToRangleForTagMi()
    {
        Assert.Equal(
            "\\rangle",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\u232a</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToForTagMo17()
    {
        Assert.Equal(
            "\\$",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mo>$</mo></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToForTagMi6()
    {
        Assert.Equal(
            "\\$",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>$</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToForTagMo18()
    {
        Assert.Equal(
            "\\#",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mo>#</mo></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToForTagMi7()
    {
        Assert.Equal(
            "\\#",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>#</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToTextTextdegreeCForTagMo()
    {
        Assert.Equal(
            "\\text{\\textdegree C}",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mo>\u2103</mo></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToTextTextdegreeFForTagMo()
    {
        Assert.Equal(
            "\\text{\\textdegree F}",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mo>\u2109</mo></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToTextTextdegreeCForTagMi()
    {
        Assert.Equal(
            "\\text{\\textdegree C}",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\u2103</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToTextTextdegreeFForTagMi()
    {
        Assert.Equal(
            "\\text{\\textdegree F}",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\u2109</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToTildeVForTagMi()
    {
        Assert.Equal(
            "\\tilde{v}",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\u1e7d</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertTo0ForTagMo()
    {
        Assert.Equal(
            "^{0}",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mo>\u2070</mo></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertTo4ForTagMn2()
    {
        Assert.Equal(
            "^{4}",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mn>\u2074</mn></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertTo6ForTagMn2()
    {
        Assert.Equal(
            "^{6}",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mn>\u2076</mn></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToRfloorForTagMo()
    {
        Assert.Equal(
            "\\rfloor",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mo>\u230b</mo></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToBlacksquareForTagMo3()
    {
        Assert.Equal(
            "\\blacksquare",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mo>\u2588</mo></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToHatJForTagMi()
    {
        Assert.Equal(
            "\\hat{j}",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\u0135</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToDfrac34ForTagMo()
    {
        Assert.Equal(
            "\\dfrac{3}{4}",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mo>\u00be</mo></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToMathcalLForTagMi2()
    {
        Assert.Equal(
            "\\mathcal{L}",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\ud835\udcdb</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToCircleForTagMi()
    {
        Assert.Equal(
            "\\circle",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\u25cf</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToSquareForTagMi()
    {
        Assert.Equal(
            "\\square",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\u25ab</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToMhoForTagMo()
    {
        Assert.Equal(
            "\\mho",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mo>\u2127</mo></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToMhoForTagMi()
    {
        Assert.Equal(
            "\\mho",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\u2127</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToMathsfJForTagMi()
    {
        Assert.Equal(
            "\\mathsf{J}",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\u0237</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToRceilForTagMi()
    {
        Assert.Equal(
            "\\rceil",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\u2309</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToVarepsilonForTagMi2()
    {
        Assert.Equal(
            "\\varepsilon",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\u2107</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToMathbb1ForTagMi()
    {
        Assert.Equal(
            "\\mathbb{1}",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\ud835\udfd9</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToHatZForTagMi()
    {
        Assert.Equal(
            "\\hat{z}",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\u1e91</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToTextEForTagMi()
    {
        Assert.Equal(
            "\\text{e}",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\u2147</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToMathsfKForTagMi()
    {
        Assert.Equal(
            "\\mathsf{K}",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\u039a</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToRForTagMi2()
    {
        Assert.Equal(
            "r",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\u027c</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToNrightarrowForTagMo()
    {
        Assert.Equal(
            "\\nrightarrow",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mo>\u219b</mo></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToNrightarrowForTagMi()
    {
        Assert.Equal(
            "\\nrightarrow",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\u219b</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToMidForTagMi2()
    {
        Assert.Equal(
            "\\mid",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\u2223</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToHatForTagMi()
    {
        Assert.Equal(
            "\\hat{}",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\u02c6</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToRightarrowForTagMi()
    {
        Assert.Equal(
            "\\rightarrow",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\u2192</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToDdaggerForTagMo()
    {
        Assert.Equal(
            "\\ddagger",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mo>\u2021</mo></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToDdaggerForTagMi()
    {
        Assert.Equal(
            "\\ddagger",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\u2021</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToCdotForTagMi()
    {
        Assert.Equal(
            "\\cdot",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\u30fb</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToSquareForTagMi2()
    {
        Assert.Equal(
            "\\square",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\u25b1</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToDeltaForTagMo()
    {
        Assert.Equal(
            "\\Delta",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mo>\u2206</mo></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToDeltaForTagMi3()
    {
        Assert.Equal(
            "\\Delta",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\u2206</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToIForTagMi3()
    {
        Assert.Equal(
            "i",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\u1f31</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToMeasuredangleForTagMo8()
    {
        Assert.Equal(
            "\\measuredangle",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mo>\u2221</mo></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToUpsilonForTagMi2()
    {
        Assert.Equal(
            "\\Upsilon",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\u03d2</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToDownarrowForTagMi()
    {
        Assert.Equal(
            "\\downarrow",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\u2193</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToUparrowForTagMi()
    {
        Assert.Equal(
            "\\uparrow",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\u2191</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToTopForTagMi()
    {
        Assert.Equal(
            "\\top",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\u22a4</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToForTagMi8()
    {
        Assert.Equal(
            "/",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\u29f8</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToDeltaForTagMi4()
    {
        Assert.Equal(
            "\\delta",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\ud835\udeff</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToCdotForTagMo4()
    {
        Assert.Equal(
            "\\cdot",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mo>\u02f3</mo></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToCdotForTagMi2()
    {
        Assert.Equal(
            "\\cdot",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\u02f3</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToNForTagMn()
    {
        Assert.Equal(
            "_{n}",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mn>\u2099</mn></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToNForTagMi2()
    {
        Assert.Equal(
            "_{n}",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\u2099</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToNForTagMo2()
    {
        Assert.Equal(
            "_{n}",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mo>\u2099</mo></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToBetaForTagMo()
    {
        Assert.Equal(
            "\\beta",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mo>\u03b2</mo></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToForTagMi9()
    {
        Assert.Equal(
            ":",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\u0589</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToMeasuredangleForTagMi()
    {
        Assert.Equal(
            "\\measuredangle",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\u29aa</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToMeasuredangleForTagMi2()
    {
        Assert.Equal(
            "\\measuredangle",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\u29a9</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToMeasuredangleForTagMi3()
    {
        Assert.Equal(
            "\\measuredangle",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\u29ab</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToCdotForTagMi3()
    {
        Assert.Equal(
            "\\cdot",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\u2981</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToThetaForTagMi6()
    {
        Assert.Equal(
            "\\theta",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\u0473</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToThetaForTagMo()
    {
        Assert.Equal(
            "\\theta",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mo>\u0473</mo></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToMeasuredangleForTagMo9()
    {
        Assert.Equal(
            "\\measuredangle",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mo>\u29a2</mo></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToMeasuredangleForTagMi4()
    {
        Assert.Equal(
            "\\measuredangle",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\u29a2</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToForTagMi10()
    {
        Assert.Equal(
            ",",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\u00b8</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToPhiForTagMi5()
    {
        Assert.Equal(
            "\\phi",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\ud835\udf19</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToPhiForTagMo()
    {
        Assert.Equal(
            "\\phi",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mo>\ud835\udf19</mo></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToProdForTagMi()
    {
        Assert.Equal(
            "\\prod",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\u041f</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToProdForTagMo2()
    {
        Assert.Equal(
            "\\prod",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mo>\u041f</mo></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToAlphaForTagMo()
    {
        Assert.Equal(
            "\\alpha",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mo>\u03b1</mo></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertTo6ForTagMi()
    {
        Assert.Equal(
            "_{6}",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\u2086</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertTo6ForTagMo()
    {
        Assert.Equal(
            "_{6}",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mo>\u2086</mo></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToOForTagMi4()
    {
        Assert.Equal(
            "o",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\u043e</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToOForTagMo()
    {
        Assert.Equal(
            "o",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mo>\u043e</mo></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToApproxForTagMi()
    {
        Assert.Equal(
            "\\approx",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\u2248</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToLeqForTagMi()
    {
        Assert.Equal(
            "\\leq",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\u2264</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToHbarForTagMi4()
    {
        Assert.Equal(
            "\\hbar",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\u0452</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToHbarForTagMo2()
    {
        Assert.Equal(
            "\\hbar",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mo>\u0452</mo></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToLambdaForTagMi3()
    {
        Assert.Equal(
            "\\Lambda",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\u0245</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToLambdaForTagMo()
    {
        Assert.Equal(
            "\\Lambda",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mo>\u0245</mo></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToPmForTagMi()
    {
        Assert.Equal(
            "\\pm",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\u571f</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToForTagMi11()
    {
        Assert.Equal(
            "-",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\u23bc</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToForTagMi12()
    {
        Assert.Equal(
            "+",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\u5341</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToGammaForTagMo()
    {
        Assert.Equal(
            "\\gamma",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mo>\u03b3</mo></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToNeqForTagMi()
    {
        Assert.Equal(
            "\\neq",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\u2260</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToLeftarrowForTagMo5()
    {
        Assert.Equal(
            "\\leftarrow",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mo>\u2190</mo></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToLeftarrowForTagMi()
    {
        Assert.Equal(
            "\\leftarrow",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\u2190</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToMidForTagMo6()
    {
        Assert.Equal(
            "\\mid",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mo>\u0964</mo></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToMidForTagMi3()
    {
        Assert.Equal(
            "\\mid",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\u0964</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToEuroForTagMo()
    {
        Assert.Equal(
            "\\euro",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mo>\u20ac</mo></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToEuroForTagMi()
    {
        Assert.Equal(
            "\\euro",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\u20ac</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToForTagMo19()
    {
        Assert.Equal(
            "",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mo>\u02d8</mo></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToForTagMi13()
    {
        Assert.Equal(
            "",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\u02d8</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToRhoForTagMo()
    {
        Assert.Equal(
            "\\rho",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mo>\u03c1</mo></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToBarUForTagMi()
    {
        Assert.Equal(
            "\\bar{u}",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\u1fe1</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToBarUForTagMo()
    {
        Assert.Equal(
            "\\bar{u}",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mo>\u1fe1</mo></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToParallelForTagMi2()
    {
        Assert.Equal(
            "\\parallel",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\u2225</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToLeftrightarrowForTagMo2()
    {
        Assert.Equal(
            "\\leftrightarrow",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mo>\u2194</mo></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToLeftrightarrowForTagMi()
    {
        Assert.Equal(
            "\\leftrightarrow",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\u2194</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToSqrtForTagMi()
    {
        Assert.Equal(
            "\\sqrt{}",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\u221a</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToVarphiForTagMo()
    {
        Assert.Equal(
            "\\varphi",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mo>\u03c6</mo></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToCForTagMi2()
    {
        Assert.Equal(
            "c",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\u023c</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToCForTagMo()
    {
        Assert.Equal(
            "c",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mo>\u023c</mo></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToEpsilonForTagMi5()
    {
        Assert.Equal(
            "\\epsilon",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\ud835\udfae</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToEpsilonForTagMo()
    {
        Assert.Equal(
            "\\epsilon",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mo>\ud835\udfae</mo></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToDeltaForTagMo2()
    {
        Assert.Equal(
            "\\Delta",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mo>\u0394</mo></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToCdotForTagMo5()
    {
        Assert.Equal(
            "\\cdot",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mo>\u00b7</mo></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToCdotForTagMi4()
    {
        Assert.Equal(
            "\\cdot",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\u00b7</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToEmptysetForTagMi2()
    {
        Assert.Equal(
            "\\emptyset",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\u2205</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToMeasuredangleForTagMi5()
    {
        Assert.Equal(
            "\\measuredangle",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\u29ac</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToMeasuredangleForTagMi6()
    {
        Assert.Equal(
            "\\measuredangle",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\u29ae</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToMeasuredangleForTagMo10()
    {
        Assert.Equal(
            "\\measuredangle",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mo>\u29ad</mo></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToMeasuredangleForTagMi7()
    {
        Assert.Equal(
            "\\measuredangle",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\u29ad</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToLlForTagMi()
    {
        Assert.Equal(
            "\\ll",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\u00ab</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertTo8ForTagMi()
    {
        Assert.Equal(
            "_{8}",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\u2088</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertTo8ForTagMo()
    {
        Assert.Equal(
            "_{8}",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mo>\u2088</mo></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToDotAForTagMi()
    {
        Assert.Equal(
            "\\dot{A}",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\u0226</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToDotAForTagMo()
    {
        Assert.Equal(
            "\\dot{A}",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mo>\u0226</mo></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToLambdaForTagMo2()
    {
        Assert.Equal(
            "\\lambda",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mo>\u03bb</mo></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToMathsfXForTagMi()
    {
        Assert.Equal(
            "\\mathsf{X}",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>\u03a7</mi></math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertToMathsfXForTagMo()
    {
        Assert.Equal(
            "\\mathsf{X}",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mo>\u03a7</mo></math>"
            )
        );
    }

    [Fact]
    public void ShouldRemoveMsWordPrefixesAndConvertTagsAsExpected()
    {
        Assert.Equal(
            "V_{i} \\frac{\\Delta C_{A , i}^{t}}{\\Delta t} = \\sum_{j = k}^{N} G_{i , j}^{D} \\left(C_{A , j} - C_{A , i}\\right)",
            DefuddleMathMlToLatex.Convert(
                "<mml:math xmlns:mml=\"http://www.w3.org/1998/Math/MathML\" xmlns:m=\"http://schemas.openxmlformats.org/officeDocument/2006/math\"><mml:msub><mml:mrow><mml:mi>V</mml:mi></mml:mrow><mml:mrow><mml:mi>i</mml:mi></mml:mrow></mml:msub><mml:mfrac><mml:mrow><mml:mi mathvariant=\"normal\">\u0394</mml:mi><mml:msubsup><mml:mrow><mml:mi>C</mml:mi></mml:mrow><mml:mrow><mml:mi>A</mml:mi><mml:mo>,</mml:mo><mml:mi>i</mml:mi></mml:mrow><mml:mrow><mml:mi>t</mml:mi></mml:mrow></mml:msubsup></mml:mrow><mml:mrow><mml:mi mathvariant=\"normal\">\u0394</mml:mi><mml:mi>t</mml:mi></mml:mrow></mml:mfrac><mml:mo>=</mml:mo><mml:mrow><mml:munderover><mml:mo stretchy=\"false\">\u2211</mml:mo><mml:mrow><mml:mi>j</mml:mi><mml:mo>=</mml:mo><mml:mi>k</mml:mi></mml:mrow><mml:mrow><mml:mi>N</mml:mi></mml:mrow></mml:munderover><mml:mrow><mml:msubsup><mml:mrow><mml:mi>G</mml:mi></mml:mrow><mml:mrow><mml:mi>i</mml:mi><mml:mo>,</mml:mo><mml:mi>j</mml:mi></mml:mrow><mml:mrow><mml:mi>D</mml:mi></mml:mrow></mml:msubsup><mml:mfenced separators=\"|\"><mml:mrow><mml:msub><mml:mrow><mml:mi>C</mml:mi></mml:mrow><mml:mrow><mml:mi>A</mml:mi><mml:mo>,</mml:mo><mml:mi>j</mml:mi></mml:mrow></mml:msub><mml:mo>-</mml:mo><mml:msub><mml:mrow><mml:mi>C</mml:mi></mml:mrow><mml:mrow><mml:mi>A</mml:mi><mml:mo>,</mml:mo><mml:mi>i</mml:mi></mml:mrow></mml:msub></mml:mrow></mml:mfenced></mml:mrow></mml:mrow></mml:math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertMathMLWithoutUnnecessaryDelimitersAndHandleMtextSpacingCorrectly()
    {
        Assert.Equal(
            "\\text{Required Value}_{\\text{other}} \\geq \\frac{21 f t^{3}}{A C H} \\cdot \\left(\\frac{I_{o}}{1000 B_{\\text{Btu} / \\text{h}}}\\right)",
            DefuddleMathMlToLatex.Convert(
                "\n    <math xmlns=\"http://www.w3.org/1998/Math/MathML\" display=\"block\">\n      <semantics>\n        <mrow>\n          <msub>\n            <mtext>Required Value</mtext>\n            <mtext>other</mtext>\n          </msub>\n          <mo>\u2265</mo>\n          <mfrac>\n            <mrow>\n              <mn>21</mn>\n              <mi>f</mi>\n              <msup>\n                <mi>t</mi>\n                <mn>3</mn>\n              </msup>\n            </mrow>\n            <mrow>\n              <mi>A</mi>\n              <mi>C</mi>\n              <mi>H</mi>\n            </mrow>\n          </mfrac>\n          <mo>\u22c5</mo>\n          <mo fence=\"true\">(</mo>\n          <mfrac>\n            <msub>\n              <mi>I</mi>\n              <mi>o</mi>\n            </msub>\n            <mrow>\n              <mn>1000</mn>\n              <msub>\n                <mi>B</mi>\n                <mrow>\n                  <mtext>Btu</mtext>\n                  <mi mathvariant=\"normal\">/</mi>\n                  <mtext>h</mtext>\n                </mrow>\n              </msub>\n            </mrow>\n          </mfrac>\n          <mo fence=\"true\">)</mo>\n        </mrow>\n      </semantics>\n    </math>\n    "
            )
        );
    }

    [Fact]
    public void ShouldDropFunctionApplicationU2061InsteadOfLeakingTheRawCharacter()
    {
        Assert.Equal(
            "sin x",
            DefuddleMathMlToLatex.Convert("<math><mi>sin</mi><mo>&#x2061;</mo><mi>x</mi></math>")
        );
    }

    [Fact]
    public void ShouldDropFunctionApplicationBeforeFencesInsteadOfLeakingTheRawCharacter()
    {
        Assert.Equal(
            "f \\left(x\\right)",
            DefuddleMathMlToLatex.Convert(
                "<math><mi>f</mi><mo>&#x2061;</mo><mo>(</mo><mi>x</mi><mo>)</mo></math>"
            )
        );
    }

    [Fact]
    public void ShouldDropInvisibleTimesU2062InsteadOfLeakingTheRawCharacter()
    {
        Assert.Equal(
            "2 x",
            DefuddleMathMlToLatex.Convert("<math><mn>2</mn><mo>&#x2062;</mo><mi>x</mi></math>")
        );
    }

    [Fact]
    public void ShouldDropInvisibleSeparatorU2063InsteadOfLeakingTheRawCharacter()
    {
        Assert.Equal(
            "1 2",
            DefuddleMathMlToLatex.Convert("<math><mn>1</mn><mo>&#x2063;</mo><mn>2</mn></math>")
        );
    }

    [Fact]
    public void ShouldDropInvisiblePlusU2064InsteadOfLeakingTheRawCharacter()
    {
        Assert.Equal(
            "1 2",
            DefuddleMathMlToLatex.Convert("<math><mn>1</mn><mo>&#x2064;</mo><mn>2</mn></math>")
        );
    }

    [Fact]
    public void ShouldDropInvisibleOperatorInsideMtextInsteadOfLeakingTheRawCharacter()
    {
        Assert.Equal(
            "\\text{f}\\text{x}",
            DefuddleMathMlToLatex.Convert("<math><mtext>f&#x2061;x</mtext></math>")
        );
    }

    [Fact]
    public void ShouldCorrectlyConvertMmultiscriptsWithEmptyMprescripts()
    {
        Assert.Equal(
            "{}_{238}U",
            DefuddleMathMlToLatex.Convert(
                "\n      <math xmlns=\"http://www.w3.org/1998/Math/MathML\">\n        <mmultiscripts>\n          <mi mathvariant=\"normal\">U</mi>\n          <mprescripts></mprescripts>\n          <mn>238</mn>\n        </mmultiscripts>\n      </math>\n    "
            )
        );
    }
}
