// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

namespace Defuddle.MathMlToLatex;

/// <summary>
/// Converts a MathML <c>&lt;msup&gt;</c> element into a LaTeX superscript.
/// </summary>
/// <remarks>
/// Produces <c>base^{exponent}</c>. The base is parenthesized when it has more than one child (and is longer than one
/// character); the exponent is always wrapped in braces. Maps to <c>MSup</c>.
/// </remarks>
/// <example>
/// <c>&lt;msup&gt;&lt;mi&gt;x&lt;/mi&gt;&lt;mn&gt;2&lt;/mn&gt;&lt;/msup&gt;</c> becomes <c>x^{2}</c>.
/// </example>
internal sealed class MSup : IToLatexConverter
{
    private readonly MathMlElement _mathmlElement;

    /// <summary>Creates the converter of a <c>msup</c> element. Maps to the <c>MSup</c> constructor.</summary>
    public MSup(MathMlElement mathElement)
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

        var baseChild = children[0];
        var exponentChild = children[1];

        return $"{HandleBaseChild(baseChild)}^{HandleExponentChild(exponentChild)}";
    }

    /// <summary>Converts the base, parenthesizing it when it groups more than one child.</summary>
    private static string HandleBaseChild(MathMlElement @base)
    {
        var baseChildren = @base.Children;
        var baseStr = MathMlElementToLatexConverter.For(@base).Convert();

        if (baseChildren.Count <= 1)
        {
            return baseStr;
        }

        return new ParenthesisWrapper().WrapIfMoreThanOneChar(baseStr);
    }

    /// <summary>Converts the exponent and wraps it in braces.</summary>
    private static string HandleExponentChild(MathMlElement exponent)
    {
        var exponentStr = MathMlElementToLatexConverter.For(exponent).Convert();

        return new BracketWrapper().Wrap(exponentStr);
    }
}
