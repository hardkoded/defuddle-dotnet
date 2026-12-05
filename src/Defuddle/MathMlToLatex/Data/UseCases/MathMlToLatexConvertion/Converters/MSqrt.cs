// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

namespace Defuddle.MathMlToLatex;

/// <summary>
/// Converts a MathML <c>&lt;msqrt&gt;</c> element into a LaTeX square root.
/// </summary>
/// <remarks>
/// Converts every child, joins the results with spaces and wraps them in <c>\sqrt{...}</c>;
/// <c>&lt;msqrt&gt;&lt;mn&gt;2&lt;/mn&gt;&lt;/msqrt&gt;</c> gives <c>\sqrt{2}</c>. Maps to <c>MSqrt</c> in
/// <c>msqrt.ts</c>.
/// </remarks>
internal sealed class MSqrt : IToLatexConverter
{
    private readonly MathMlElement _mathmlElement;

    /// <summary>Creates a converter for <paramref name="mathElement"/>.</summary>
    public MSqrt(MathMlElement mathElement) => _mathmlElement = mathElement;

    /// <summary>Returns the LaTeX representation of this element.</summary>
    public string Convert()
    {
        var latexJoinedChildren = string.Join(
            " ",
            _mathmlElement
                .Children.Select(child => MathMlElementToLatexConverter.For(child))
                .Select(converter => converter.Convert())
        );

        return "\\sqrt{" + latexJoinedChildren + "}";
    }
}
