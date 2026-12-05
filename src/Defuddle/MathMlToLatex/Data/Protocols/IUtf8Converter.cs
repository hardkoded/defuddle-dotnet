// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

namespace Defuddle.MathMlToLatex;

/// <summary>
/// Converts a character from UTF-8 to LaTeX math commands. Maps to <c>UTF8ToLtXConverter</c> of
/// <c>data/protocols/utf8-converter.ts</c>.
/// </summary>
internal interface IUtf8Converter
{
    /// <summary>Converts a character into its LaTeX form, or returns it unchanged.</summary>
    string Convert(string character);
}
