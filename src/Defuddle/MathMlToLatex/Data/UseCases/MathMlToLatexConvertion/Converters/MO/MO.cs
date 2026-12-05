// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

namespace Defuddle.MathMlToLatex;

/// <summary>
/// Converts a MathML <c>&lt;mo&gt;</c> (operator) element into LaTeX.
/// </summary>
/// <remarks>
/// Normalizes/trims the value and resolves it to a LaTeX command through the operator lookup tables, falling back to
/// UTF-8 conversion. For example <c>&lt;mo&gt;&amp;#x2211;&lt;/mo&gt;</c> becomes <c>\sum</c>. Maps to <c>MO</c> of
/// <c>converters/mo/mo.ts</c>.
/// </remarks>
internal sealed class MO : IToLatexConverter
{
    private readonly MathMlElement _mathmlElement;

    public MO(MathMlElement mathElement)
    {
        _mathmlElement = mathElement;
    }

    /// <returns>The LaTeX representation of this element.</returns>
    public string Convert()
    {
        var normalizedValue = NormalizeWhitespace.NormalizeWhiteSpaces(_mathmlElement.Value);
        var trimmedValue = normalizedValue.TrimJs();

        return Operator.Operate(trimmedValue);
    }
}
