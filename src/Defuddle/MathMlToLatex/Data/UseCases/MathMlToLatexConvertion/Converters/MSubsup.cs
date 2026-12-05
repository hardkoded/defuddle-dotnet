// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

namespace Defuddle.MathMlToLatex;

/// <summary>
/// Converts a MathML <c>&lt;msubsup&gt;</c> element into a combined LaTeX subscript and superscript.
/// </summary>
/// <remarks>
/// Produces <c>base_{subscript}^{superscript}</c>. The base is parenthesized when it has more than one child (and is
/// longer than one character); both the subscript and superscript are always wrapped in braces. Maps to
/// <c>MSubsup</c>.
/// </remarks>
/// <example>
/// <c>&lt;msubsup&gt;&lt;mi&gt;x&lt;/mi&gt;&lt;mn&gt;1&lt;/mn&gt;&lt;mn&gt;2&lt;/mn&gt;&lt;/msubsup&gt;</c> becomes <c>x_{1}^{2}</c>.
/// </example>
internal sealed class MSubsup : IToLatexConverter
{
    private readonly MathMlElement _mathmlElement;

    /// <summary>Creates the converter of a <c>msubsup</c> element. Maps to the <c>MSubsup</c> constructor.</summary>
    public MSubsup(MathMlElement mathElement)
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

        var baseChild = children[0];
        var subscriptChild = children[1];
        var superscriptChild = children[2];

        return $"{HandleBaseChild(baseChild)}_{HandleSubscriptChild(subscriptChild)}^{HandleSuperscriptChild(superscriptChild)}";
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

    /// <summary>Converts the subscript and wraps it in braces.</summary>
    private static string HandleSubscriptChild(MathMlElement subscript)
    {
        var subscriptStr = MathMlElementToLatexConverter.For(subscript).Convert();

        return new BracketWrapper().Wrap(subscriptStr);
    }

    /// <summary>Converts the superscript and wraps it in braces.</summary>
    private static string HandleSuperscriptChild(MathMlElement superscript)
    {
        var superscriptStr = MathMlElementToLatexConverter.For(superscript).Convert();

        return new BracketWrapper().Wrap(superscriptStr);
    }
}
