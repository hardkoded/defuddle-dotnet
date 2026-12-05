// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

namespace Defuddle.MathMlToLatex;

/// <summary>
/// Converts a MathML <c>&lt;mspace&gt;</c> element into LaTeX.
/// </summary>
/// <remarks>
/// Emits a LaTeX line break when <c>linebreak="newline"</c>, otherwise a single space. Maps to <c>MSpace</c> of
/// <c>converters/mspace.ts</c>.
/// </remarks>
internal sealed class MSpace : IToLatexConverter
{
    private readonly MathMlElement _mathmlElement;

    public MSpace(MathMlElement mathElement)
    {
        _mathmlElement = mathElement;
    }

    /// <returns>The LaTeX representation of this element.</returns>
    public string Convert()
    {
        if (
            _mathmlElement.Attributes.TryGetValue("linebreak", out var linebreak)
            && linebreak == "newline"
        )
        {
            return " \\\\ ";
        }

        return " ";
    }
}
