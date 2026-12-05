// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

namespace Defuddle.MathMlToLatex;

/// <summary>
/// Converts a MathML <c>&lt;mover&gt;</c> or <c>&lt;munder&gt;</c> element into LaTeX.
/// </summary>
/// <remarks>
/// Converts the base and the accent, then either applies the accent as a LaTeX accent command (when it is a known
/// accent) or wraps it with <c>\overset</c>/<c>\underset</c> depending on whether the element name contains
/// <c>under</c>. Maps to <c>GenericUnderOver</c>.
/// </remarks>
/// <example>
/// <c>&lt;munder&gt;&lt;mi&gt;x&lt;/mi&gt;&lt;mo&gt;+&lt;/mo&gt;&lt;/munder&gt;</c> becomes <c>\underset{+}{x}</c>.
/// </example>
internal sealed class GenericUnderOver : IToLatexConverter
{
    private readonly MathMlElement _mathmlElement;

    /// <summary>Creates the converter of a <c>mover</c> or <c>munder</c> element. Maps to the <c>GenericUnderOver</c> constructor.</summary>
    public GenericUnderOver(MathMlElement mathElement)
    {
        _mathmlElement = mathElement;
    }

    /// <summary>Returns the LaTeX representation of this element.</summary>
    /// <exception cref="InvalidNumberOfChildrenException">The element does not have exactly 2 children.</exception>
    public string Convert()
    {
        var name = _mathmlElement.Name;
        var children = _mathmlElement.Children;
        var childrenLength = children.Count;

        if (childrenLength != 2)
        {
            throw new InvalidNumberOfChildrenException(name, 2, childrenLength);
        }

        var content = MathMlElementToLatexConverter.For(children[0]).Convert();
        var accent = MathMlElementToLatexConverter.For(children[1]).Convert();

        return ApplyCommand(content, accent);
    }

    /// <summary>Chooses the under/over command based on the element name and applies it to the content and accent.</summary>
    private string ApplyCommand(string content, string accent)
    {
        var type = _mathmlElement.Name.Contains("under", StringComparison.Ordinal)
            ? TagTypes.Under
            : TagTypes.Over;
        return new UnderOverSetter(type).Apply(content, accent);
    }
}
