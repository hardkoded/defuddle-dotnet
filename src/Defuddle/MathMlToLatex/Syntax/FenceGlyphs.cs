// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

namespace Defuddle.MathMlToLatex;

/// <summary>Maps to <c>fence-glyphs.ts</c>.</summary>
internal static class FenceGlyphs
{
    /// <summary>
    /// The glyphs MathML uses for double-bar (norm) fences: the ascii digraph and the unicode characters <c>‖</c> (U+2016)
    /// and <c>∥</c> (U+2225). Maps to <c>doubleBarFenceGlyphs</c>.
    /// </summary>
    public static readonly HashSet<string> DoubleBarFenceGlyphs = new(
        ["||", "‖", "∥"],
        StringComparer.Ordinal
    );
}
