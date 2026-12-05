// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

namespace Defuddle.MathMlToLatex;

/// <summary>Maps to <c>latex-accents.ts</c>.</summary>
internal static class LatexAccents
{
    /// <summary>
    /// LaTeX accent commands that wrap their argument directly (for example <c>\hat{x}</c>). Maps to <c>latexAccents</c>.
    /// </summary>
    public static readonly string[] Accents = ["\\hat", "\\bar", "\\underbrace", "\\overbrace"];
}
