// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

namespace Defuddle.MathMlToLatex;

/// <summary>
/// Classifies a pair of open/close fences and wraps content in them. Maps to <c>Separators</c> in
/// <c>mfenced/separators.ts</c>.
/// </summary>
internal sealed class Separators(string open, string close)
{
    /// <summary>Surrounds <paramref name="str"/> with the fences.</summary>
    public string Wrap(string str) => new GenericWrapper(open, close).Wrap(str);

    /// <summary>Whether the fences are <c>(</c> and <c>)</c>.</summary>
    public bool AreParentheses() => Compare("(", ")");

    /// <summary>Whether the fences are <c>[</c> and <c>]</c>.</summary>
    public bool AreSquareBrackets() => Compare("[", "]");

    /// <summary>Whether the fences are <c>{</c> and <c>}</c>.</summary>
    public bool AreBrackets() => Compare("{", "}");

    /// <summary>Whether the fences are <c>|</c> and <c>|</c>.</summary>
    public bool AreDivides() => Compare("|", "|");

    /// <summary>Whether both fences are the same double-bar glyph.</summary>
    public bool AreParallels() => open == close && FenceGlyphs.DoubleBarFenceGlyphs.Contains(open);

    /// <summary>Whether the open and close fences differ.</summary>
    public bool AreNotEqual() => open != close;

    private bool Compare(string openToCompare, string closeToCompare) =>
        open == openToCompare && close == closeToCompare;
}
