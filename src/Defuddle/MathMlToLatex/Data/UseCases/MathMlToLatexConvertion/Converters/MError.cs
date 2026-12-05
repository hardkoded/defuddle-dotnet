// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

namespace Defuddle.MathMlToLatex;

/// <summary>
/// Converts a MathML <c>&lt;merror&gt;</c> element into LaTeX.
/// </summary>
/// <remarks>
/// Converts its children, joins them with spaces, and wraps the result in a red <c>\color</c> group;
/// <c>&lt;merror&gt;&lt;mi&gt;x&lt;/mi&gt;&lt;/merror&gt;</c> gives <c>\color{red}{x}</c>. Maps to <c>MError</c> in
/// <c>merror.ts</c>.
/// </remarks>
internal sealed class MError : IToLatexConverter
{
    private readonly MathMlElement _mathmlElement;

    /// <summary>Creates a converter for <paramref name="mathElement"/>.</summary>
    public MError(MathMlElement mathElement) => _mathmlElement = mathElement;

    /// <summary>Returns the LaTeX representation of this element.</summary>
    public string Convert()
    {
        var latexJoinedChildren = string.Join(
            " ",
            _mathmlElement
                .Children.Select(child => MathMlElementToLatexConverter.For(child))
                .Select(converter => converter.Convert())
        );

        return "\\color{red}{" + latexJoinedChildren + "}";
    }
}
