// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

namespace Defuddle.MathMlToLatex;

/// <summary>
/// Converts a MathML <c>&lt;maction&gt;</c> element into LaTeX.
/// </summary>
/// <remarks>
/// For toggle actions (or when <c>actiontype</c> is absent) it joins all child conversions with
/// <c>\Longrightarrow</c>; otherwise it converts only the first child.
/// <c>&lt;maction actiontype="toggle"&gt;&lt;mi&gt;a&lt;/mi&gt;&lt;mi&gt;b&lt;/mi&gt;&lt;/maction&gt;</c> gives
/// <c>a \Longrightarrow b</c>. Maps to <c>MAction</c> in <c>maction.ts</c>.
/// </remarks>
internal sealed class MAction : IToLatexConverter
{
    private readonly MathMlElement _mathmlElement;

    /// <summary>Creates a converter for <paramref name="mathElement"/>.</summary>
    public MAction(MathMlElement mathElement) => _mathmlElement = mathElement;

    /// <summary>Returns the LaTeX representation of this element.</summary>
    public string Convert()
    {
        var children = _mathmlElement.Children;

        if (IsToggle())
        {
            return string.Join(
                " \\Longrightarrow ",
                children
                    .Select(child => MathMlElementToLatexConverter.For(child))
                    .Select(converter => converter.Convert())
            );
        }

        return MathMlElementToLatexConverter.For(children[0]).Convert();
    }

    /// <summary>True when the action is a toggle, i.e. <c>actiontype</c> is 'toggle' or unset.</summary>
    private bool IsToggle()
    {
        _mathmlElement.Attributes.TryGetValue("actiontype", out var actiontype);
        return actiontype == "toggle" || string.IsNullOrEmpty(actiontype);
    }
}
