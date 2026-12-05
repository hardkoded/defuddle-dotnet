// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

namespace Defuddle.MathMlToLatex;

/// <summary>
/// Converts a MathML <c>&lt;mn&gt;</c> (number) element into LaTeX.
/// </summary>
/// <remarks>
/// Normalizes/trims the value and maps it through the number-by-glyph table, returning the raw normalized value when no
/// mapping exists. For example <c>&lt;mn&gt;42&lt;/mn&gt;</c> becomes <c>42</c>. Maps to <c>MN</c> of
/// <c>converters/mn.ts</c>.
/// </remarks>
internal sealed class MN : IToLatexConverter
{
    private readonly MathMlElement _mathmlElement;

    public MN(MathMlElement mathElement)
    {
        _mathmlElement = mathElement;
    }

    /// <returns>The LaTeX representation of this element.</returns>
    public string Convert()
    {
        var normalizedValue = NormalizeWhitespace
            .NormalizeWhiteSpaces(_mathmlElement.Value)
            .TrimJs();
        DefuddleMathMlToLatexTables.NumbersByGlyph.TryGetValue(
            normalizedValue,
            out var convertedValue
        );

        // Upstream `convertedValue || normalizedValue`: an empty mapping falls back too.
        return string.IsNullOrEmpty(convertedValue) ? normalizedValue : convertedValue;
    }
}
