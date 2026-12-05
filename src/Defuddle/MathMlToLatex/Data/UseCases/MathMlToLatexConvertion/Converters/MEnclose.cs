// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

namespace Defuddle.MathMlToLatex;

/// <summary>
/// Converts a MathML <c>&lt;menclose&gt;</c> element into LaTeX.
/// </summary>
/// <remarks>
/// Converts its children and wraps them in the LaTeX construct that matches the <c>notation</c> attribute (for example
/// radical, box, strike), defaulting to a long-division style overline when <c>notation</c> is absent or unrecognized.
/// <c>&lt;menclose notation="radical"&gt;&lt;mi&gt;x&lt;/mi&gt;&lt;/menclose&gt;</c> gives <c>\sqrt{x}</c>. Maps to
/// <c>MEnclose</c> in <c>menclose.ts</c>.
/// </remarks>
internal sealed class MEnclose : IToLatexConverter
{
    private readonly MathMlElement _mathmlElement;

    /// <summary>Creates a converter for <paramref name="mathElement"/>.</summary>
    public MEnclose(MathMlElement mathElement) => _mathmlElement = mathElement;

    /// <summary>Returns the <c>notation</c> attribute, defaulting to 'longdiv'.</summary>
    private string Notation =>
        _mathmlElement.Attributes.TryGetValue("notation", out var notation) && notation.Length > 0
            ? notation
            : "longdiv";

    /// <summary>Returns the LaTeX representation of this element.</summary>
    public string Convert()
    {
        var latexJoinedChildren = string.Join(
            " ",
            _mathmlElement
                .Children.Select(child => MathMlElementToLatexConverter.For(child))
                .Select(converter => converter.Convert())
        );

        var notation = Notation;
        if (notation == "actuarial")
        {
            return "\\overline{\\left." + latexJoinedChildren + "\\right|}";
        }

        if (notation == "radical")
        {
            return "\\sqrt{" + latexJoinedChildren + "}";
        }

        if (notation is "box" or "roundedbox" or "circle")
        {
            return "\\boxed{" + latexJoinedChildren + "}";
        }

        if (notation == "left")
        {
            return "\\left|" + latexJoinedChildren;
        }

        if (notation == "right")
        {
            return latexJoinedChildren + "\\right|";
        }

        if (notation == "top")
        {
            return "\\overline{" + latexJoinedChildren + "}";
        }

        if (notation == "bottom")
        {
            return "\\underline{" + latexJoinedChildren + "}";
        }

        if (notation == "updiagonalstrike")
        {
            return "\\cancel{" + latexJoinedChildren + "}";
        }

        if (notation == "downdiagonalstrike")
        {
            return "\\bcancel{" + latexJoinedChildren + "}";
        }

        if (notation == "updiagonalarrow")
        {
            return "\\cancelto{}{" + latexJoinedChildren + "}";
        }

        if (notation is "verticalstrike" or "horizontalstrike")
        {
            return "\\hcancel{" + latexJoinedChildren + "}";
        }

        if (notation == "madruwb")
        {
            return "\\underline{" + latexJoinedChildren + "\\right|}";
        }

        if (notation == "phasorangle")
        {
            return "{\\angle \\underline{" + latexJoinedChildren + "}}";
        }

        return "\\overline{\\left.\\right)" + latexJoinedChildren + "}";
    }
}
