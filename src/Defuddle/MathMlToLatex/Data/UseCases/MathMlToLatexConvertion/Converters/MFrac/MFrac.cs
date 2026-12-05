// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

namespace Defuddle.MathMlToLatex;

/// <summary>
/// Converts a MathML <c>&lt;mfrac&gt;</c> element into a LaTeX fraction.
/// </summary>
/// <remarks>
/// Produces <c>\frac{numerator}{denominator}</c> for a default-thickness bar, or the bevelled form
/// <c>numerator/denominator</c> (each side wrapped in parentheses when longer than one character) when the
/// <c>bevelled</c> attribute is set.
/// <para>
/// When <c>linethickness</c> requests a non-default bar, the <c>\genfrac</c> form is used so the thickness is
/// preserved: <c>\genfrac{}{}{thickness}{}{numerator}{denominator}</c>. A zero thickness renders without the bar (used,
/// for instance, inside binomial coefficients). The surrounding parentheses of a binomial coefficient are not added
/// here: in canonical MathML they come from sibling <c>&lt;mo&gt;</c>/<c>&lt;mfenced&gt;</c> elements and are
/// converted independently. Thickness parsing is delegated to <see cref="LineThickness"/>.
/// </para>
/// Examples: <c>&lt;mfrac&gt;&lt;mn&gt;1&lt;/mn&gt;&lt;mn&gt;2&lt;/mn&gt;&lt;/mfrac&gt;</c> gives <c>\frac{1}{2}</c>;
/// with <c>bevelled="true"</c> it gives <c>1/2</c>; with <c>linethickness="0"</c> and children <c>n</c>, <c>k</c> it
/// gives <c>\genfrac{}{}{0pt}{}{n}{k}</c>. Maps to <c>MFrac</c> in <c>mfrac/mfrac.ts</c>.
/// </remarks>
internal sealed class MFrac : IToLatexConverter
{
    private readonly MathMlElement _mathmlElement;

    /// <summary>Creates a converter for <paramref name="mathElement"/>.</summary>
    public MFrac(MathMlElement mathElement) => _mathmlElement = mathElement;

    /// <summary>Returns the LaTeX representation of this element.</summary>
    /// <exception cref="InvalidNumberOfChildrenException">The element does not have exactly 2 children.</exception>
    public string Convert()
    {
        var children = _mathmlElement.Children;
        var name = _mathmlElement.Name;
        var childrenLength = children.Count;

        if (childrenLength != 2)
        {
            throw new InvalidNumberOfChildrenException(name, 2, childrenLength);
        }

        var num = MathMlElementToLatexConverter.For(children[0]).Convert();
        var den = MathMlElementToLatexConverter.For(children[1]).Convert();

        if (IsBevelled())
        {
            return WrapIfMoreThanOneChar(num) + "/" + WrapIfMoreThanOneChar(den);
        }

        _mathmlElement.Attributes.TryGetValue("linethickness", out var linethickness);
        var thickness = new LineThickness(linethickness).ToLatex();
        if (thickness is not null)
        {
            return "\\genfrac{}{}{" + thickness + "}{}{" + num + "}{" + den + "}";
        }

        return "\\frac{" + num + "}{" + den + "}";
    }

    /// <summary>Wraps the bevelled-fraction side in parentheses when it is longer than one character.</summary>
    private static string WrapIfMoreThanOneChar(string str) =>
        new ParenthesisWrapper().WrapIfMoreThanOneChar(str);

    /// <summary>Whether the <c>bevelled</c> attribute requests the inline <c>a/b</c> form.</summary>
    private bool IsBevelled() =>
        _mathmlElement.Attributes.TryGetValue("bevelled", out var bevelled) && bevelled.Length > 0;
}
