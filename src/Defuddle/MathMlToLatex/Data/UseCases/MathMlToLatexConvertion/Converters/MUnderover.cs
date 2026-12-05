// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

namespace Defuddle.MathMlToLatex;

/// <summary>
/// Converts a MathML <c>&lt;munderover&gt;</c> element into LaTeX under/over scripts.
/// </summary>
/// <remarks>
/// Converts the three children as base, under-content and over-content, producing <c>base_{under}^{over}</c>. Maps to
/// <c>MUnderover</c>.
/// </remarks>
/// <example>
/// <c>&lt;munderover&gt;&lt;mo&gt;∑&lt;/mo&gt;&lt;mi&gt;i&lt;/mi&gt;&lt;mi&gt;n&lt;/mi&gt;&lt;/munderover&gt;</c> becomes <c>\sum_{i}^{n}</c>.
/// </example>
internal sealed class MUnderover : IToLatexConverter
{
    private readonly MathMlElement _mathmlElement;

    /// <summary>Creates the converter of a <c>munderover</c> element. Maps to the <c>MUnderover</c> constructor.</summary>
    public MUnderover(MathMlElement mathElement)
    {
        _mathmlElement = mathElement;
    }

    /// <summary>Returns the LaTeX representation of this element.</summary>
    /// <exception cref="InvalidNumberOfChildrenException">The element does not have exactly 3 children.</exception>
    public string Convert()
    {
        var name = _mathmlElement.Name;
        var children = _mathmlElement.Children;
        var childrenLength = children.Count;

        if (childrenLength != 3)
        {
            throw new InvalidNumberOfChildrenException(name, 3, childrenLength);
        }

        var @base = MathMlElementToLatexConverter.For(children[0]).Convert();
        var underContent = MathMlElementToLatexConverter.For(children[1]).Convert();
        var overContent = MathMlElementToLatexConverter.For(children[2]).Convert();

        return $"{@base}_{{{underContent}}}^{{{overContent}}}";
    }
}
