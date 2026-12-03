// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

using System.Text;
using System.Text.RegularExpressions;

namespace Defuddle;

/// <summary>
/// Builds a .NET regex that matches like the JavaScript regex it was ported from: <c>\d</c>, <c>\w</c> and <c>\b</c> are
/// ASCII, and <c>\s</c> is the JavaScript whitespace set. Use <c>\z</c> for a JavaScript <c>$</c> without the m flag.
/// </summary>
internal static class DefuddleJsRegex
{
    // The members of the JavaScript \s class, as the body of a character class. .NET's ECMAScript \s only holds
    // the ASCII ones.
    private static readonly string s_whitespace =
        @"\t\n\v\f\r "
        + Chars(0xA0, 0x1680)
        + Chars(0x2000)
        + "-"
        + Chars(0x200A, 0x2028, 0x2029, 0x202F, 0x205F, 0x3000, 0xFEFF);

    public static Regex Create(string pattern, RegexOptions options = RegexOptions.None) =>
        new(
            Translate(pattern),
            options | RegexOptions.ECMAScript | RegexOptions.CultureInvariant,
            TimeSpan.FromSeconds(2)
        );

    private static string Chars(params int[] codes) =>
        new(codes.Select(code => (char)code).ToArray());

    private static string Translate(string pattern)
    {
        var result = new StringBuilder(pattern.Length);
        var inClass = false;
        for (var i = 0; i < pattern.Length; i++)
        {
            var c = pattern[i];
            if (c == '\\' && i + 1 < pattern.Length)
            {
                var next = pattern[++i];
                if (next == 's')
                {
                    result.Append(inClass ? s_whitespace : "[" + s_whitespace + "]");
                }
                else if (next == 'S' && !inClass)
                {
                    result.Append("[^" + s_whitespace + "]");
                }
                else
                {
                    result.Append(c).Append(next);
                }

                continue;
            }

            if (c == '[')
            {
                inClass = true;
            }
            else if (c == ']')
            {
                inClass = false;
            }

            result.Append(c);
        }

        return result.ToString();
    }
}
