// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

using System.Text.RegularExpressions;

namespace Defuddle.MathMlToLatex;

/// <summary>Maps to <c>normalizeWhiteSpaces</c> of <c>normalize-whitespace.ts</c>.</summary>
internal static class NormalizeWhitespace
{
    private static readonly Regex s_whitespaceRun = new(
        @"\s+",
        RegexOptions.None,
        TimeSpan.FromSeconds(2)
    );

    /// <summary>Replaces every run of whitespace with one space.</summary>
    public static string NormalizeWhiteSpaces(string str) => s_whitespaceRun.Replace(str, " ");
}
