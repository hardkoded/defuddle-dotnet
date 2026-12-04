// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

using AngleSharp.Dom;

namespace Defuddle.Tests.MathVariants;

internal static class MathVariantsHelpers
{
    public const string MathmlNamespace = "http://www.w3.org/1998/Math/MathML";

    public const string DataMathml =
        """<div><span class="MathJax_Preview">x</span><span class="MathJax" id="target" data-mathml="&lt;math xmlns=&quot;http://www.w3.org/1998/Math/MathML&quot;&gt;&lt;mi&gt;x&lt;/mi&gt;&lt;/math&gt;"></span><script type="math/tex">x</script><p>keep</p></div>""";

    public const string MathWithoutAnnotation =
        """<div><math id="target"><mi>x</mi><mo>+</mo><mn>1</mn></math></div>""";

    public const string BlockAlttext =
        """<div><math id="target" display="block" alttext="x+1"><mi>x</mi><mo>+</mo><mn>1</mn></math></div>""";

    public const string Katex =
        """<p><span class="katex" id="target"><span class="katex-mathml"><math><semantics><mrow><mi>y</mi></mrow><annotation encoding="application/x-tex">y</annotation></semantics></math></span><span class="katex-html">y</span></span></p>""";

    private static readonly IReadOnlyList<ElementStandardizationRule> s_coreRules =
        DefuddleMathBase.CreateMathRules(DefuddleMathBase.GetBasicLatexFromElement);

    public static IReadOnlyList<ElementStandardizationRule> Rules(string variant) =>
        variant == "core" ? s_coreRules : DefuddleMath.MathRules;

    public static (IElement Result, IElement Parent) Transform(string variant, string html) =>
        Transform(Rules(variant), html);

    public static (IElement Result, IElement Parent) Transform(
        IReadOnlyList<ElementStandardizationRule> rules,
        string html
    )
    {
        var document = TestHelpers.ParseDocument($"<html><body>{html}</body></html>");
        var element = document.QuerySelector("#target")!;
        var parent = element.ParentElement!;
        var result = rules[0].Transform(element, document);
        return (result, parent);
    }
}
