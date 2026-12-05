// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

using System.Text;

namespace Defuddle.MathMlToLatex;

/// <summary>
/// Converts a MathML <c>&lt;mtext&gt;</c> element into LaTeX.
/// </summary>
/// <remarks>
/// Splits the text into runs of alphanumeric/space characters and standalone symbols: alphanumeric runs are wrapped by
/// the <c>mathvariant</c> text command while each symbol is delegated to the <c>&lt;mi&gt;</c> converter. For example
/// <c>&lt;mtext mathvariant="bold"&gt;hi&lt;/mtext&gt;</c> becomes <c>\textbf{hi}</c>. Maps to <c>MText</c> of
/// <c>converters/mtext/mtext.ts</c>.
/// </remarks>
internal sealed class MText : IToLatexConverter
{
    private readonly MathMlElement _mathmlElement;

    public MText(MathMlElement mathElement)
    {
        _mathmlElement = mathElement;
    }

    /// <returns>The LaTeX representation of this element.</returns>
    public string Convert()
    {
        var attributes = _mathmlElement.Attributes;
        var value = _mathmlElement.Value;

        var chars = new List<Char>();
        var index = 0;
        while (index < value.Length)
        {
            // upstream spreads the string, so it walks code points
            var length =
                char.IsHighSurrogate(value[index])
                && index + 1 < value.Length
                && char.IsLowSurrogate(value[index + 1])
                    ? 2
                    : 1;
            var character = value.Substring(index, length);
            index += length;

            // if is a letter, number or space, return it
            var isAlphanumeric = IsAsciiAlphanumeric(character) || character == " ";

            // merge consecutive alphanumeric characters
            if (isAlphanumeric && chars.Count > 0 && chars[chars.Count - 1].IsAlphanumeric)
            {
                chars[chars.Count - 1].Value += character;
                continue;
            }

            // if is a symbol, set it to mi parser
            chars.Add(new Char(character, isAlphanumeric));
        }

        attributes.TryGetValue("mathvariant", out var mathvariant);
        var result = new StringBuilder();
        foreach (var character in chars)
        {
            if (!character.IsAlphanumeric)
            {
                result.Append(
                    new MI(
                        new MathMlElement(
                            "mi",
                            character.Value,
                            [],
                            new Dictionary<string, string>(StringComparer.Ordinal)
                        )
                    ).Convert()
                );
                continue;
            }

            result.Append(new TextCommand(mathvariant).Apply(character.Value));
        }

        return result.ToString();
    }

    private static bool IsAsciiAlphanumeric(string character) =>
        character.Length == 1
        && character[0] is (>= 'a' and <= 'z') or (>= 'A' and <= 'Z') or (>= '0' and <= '9');

    private sealed class Char(string value, bool isAlphanumeric)
    {
        public string Value { get; set; } = value;

        public bool IsAlphanumeric { get; } = isAlphanumeric;
    }
}
