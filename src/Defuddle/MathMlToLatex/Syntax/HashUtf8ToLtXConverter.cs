// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

using System.Text.RegularExpressions;

namespace Defuddle.MathMlToLatex;

/// <summary>
/// This class is used to convert some accents and special characters from utf-8 to latex math commands. Maps to
/// <c>HashUTF8ToLtXConverter</c> of <c>syntax/utf8-converter.ts</c>; its tables (<c>vowelsWithAccents</c>,
/// <c>accentToLTXCmd</c>, <c>specialFontChars</c>) live in <see cref="DefuddleMathMlToLatexTables"/>.
/// </summary>
internal sealed class HashUtf8ToLtXConverter : IUtf8Converter
{
    // Upstream /[a-z0-9]/i, unanchored; ASCII only, as in JavaScript without the u flag.
    private static readonly Regex s_alphanumeric = new(
        "[a-zA-Z0-9]",
        RegexOptions.None,
        TimeSpan.FromSeconds(2)
    );

    /// <inheritdoc />
    public string Convert(string character)
    {
        var isAlphanumeric = s_alphanumeric.IsMatch(character);
        if (isAlphanumeric)
        {
            return character;
        }

        if (
            DefuddleMathMlToLatexTables.VowelsWithAccents.TryGetValue(character, out var accentChar)
        )
        {
            var lxtCmd = ConvertAccentCharToLtX(accentChar);
            if (lxtCmd is not null)
            {
                return lxtCmd;
            }

            return character;
        }

        var specialChar = ConvertSpecialCharToLtX(character);
        if (specialChar is not null)
        {
            return specialChar;
        }

        return character;
    }

    private static string? ConvertAccentCharToLtX((string Letter, string Accent) character)
    {
        var (vowel, accent) = character;
        if (!DefuddleMathMlToLatexTables.AccentCommands.TryGetValue(accent, out var cmd))
        {
            return null;
        }

        return $"\\{cmd}{{{vowel}}}";
    }

    private static string? ConvertSpecialCharToLtX(string character)
    {
        if (
            !DefuddleMathMlToLatexTables.SpecialFontChars.TryGetValue(
                character,
                out var specialFontChar
            )
        )
        {
            return null;
        }

        var (letter, fontCmd) = specialFontChar;
        return $"\\{fontCmd}{{{letter}}}";
    }
}
