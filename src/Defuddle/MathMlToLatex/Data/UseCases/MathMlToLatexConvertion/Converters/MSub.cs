// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

namespace Defuddle.MathMlToLatex;

/// <summary>
/// Converts a MathML <c>&lt;msub&gt;</c> element into a LaTeX subscript.
/// </summary>
/// <remarks>
/// Produces <c>base_{subscript}</c>. The base is parenthesized when it has more than one child (and is longer than one
/// character); the subscript is always wrapped in braces. Maps to <c>MSub</c>.
/// </remarks>
/// <example>
/// <c>&lt;msub&gt;&lt;mi&gt;x&lt;/mi&gt;&lt;mn&gt;1&lt;/mn&gt;&lt;/msub&gt;</c> becomes <c>x_{1}</c>.
/// </example>
internal sealed class MSub : IToLatexConverter
{
    private readonly MathMlElement _mathmlElement;

    /// <summary>Creates the converter of a <c>msub</c> element. Maps to the <c>MSub</c> constructor.</summary>
    public MSub(MathMlElement mathElement)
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
        var subscriptChild = children[1];

        return $"{HandleBaseChild(baseChild)}_{HandleSubscriptChild(subscriptChild)}";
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
}
