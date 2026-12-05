// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

namespace Defuddle.MathMlToLatex;

/// <summary>Wraps a string in auto-sizing delimiters. Maps to <c>GenericWrapper</c>.</summary>
internal sealed class GenericWrapper(string open, string close)
{
    private readonly string _open = "\\left" + ToLatexDelimiter(open);
    private readonly string _close = "\\right" + ToLatexDelimiter(close);

    /// <summary>Surrounds <paramref name="str"/> with the delimiters.</summary>
    public string Wrap(string str) => new Wrapper(_open, _close).Wrap(str);

    private static string ToLatexDelimiter(string delimiter) =>
        delimiter switch
        {
            "{" => "\\{",
            "}" => "\\}",
            _ => FenceGlyphs.DoubleBarFenceGlyphs.Contains(delimiter) ? "\\|" : delimiter,
        };
}
