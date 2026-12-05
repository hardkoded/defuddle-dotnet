// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

namespace Defuddle.MathMlToLatex;

/// <summary>
/// Converts a MathML <c>&lt;mroot&gt;</c> element into a LaTeX n-th root.
/// </summary>
/// <remarks>
/// Converts the first child as the radicand and the second child as the index, producing
/// <c>\sqrt[index]{content}</c>; <c>&lt;mroot&gt;&lt;mn&gt;8&lt;/mn&gt;&lt;mn&gt;3&lt;/mn&gt;&lt;/mroot&gt;</c> gives
/// <c>\sqrt[3]{8}</c>. Maps to <c>MRoot</c> in <c>mroot.ts</c>.
/// </remarks>
internal sealed class MRoot : IToLatexConverter
{
    private readonly MathMlElement _mathmlElement;

    /// <summary>Creates a converter for <paramref name="mathElement"/>.</summary>
    public MRoot(MathMlElement mathElement) => _mathmlElement = mathElement;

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
        var rootIndex = MathMlElementToLatexConverter.For(children[1]).Convert();

        return "\\sqrt[" + rootIndex + "]{" + content + "}";
    }
}
