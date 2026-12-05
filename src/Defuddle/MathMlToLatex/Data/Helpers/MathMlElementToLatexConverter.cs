// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

namespace Defuddle.MathMlToLatex;

/// <summary>
/// Resolves the converter of an element. Maps to <c>mathMLElementToLaTeXConverter</c> and <c>setConversionMemo</c>.
/// </summary>
/// <remarks>
/// During an iterative conversion (see <see cref="TreeToLatex"/>) every child is converted before its parent and its
/// LaTeX is stored in a memo. While a memo is active, the helper returns the child's precomputed string instead of
/// building a converter that would recurse. Upstream keeps the memo in a module variable; the port keeps it per thread.
/// </remarks>
internal static class MathMlElementToLatexConverter
{
    [ThreadStatic]
    private static Dictionary<MathMlElement, string>? s_conversionMemo;

    /// <summary>
    /// Activates (or clears, with <see langword="null"/>) the memo consulted by <see cref="For"/>. Returns the previously
    /// active memo, so callers can restore it afterwards. Maps to <c>setConversionMemo</c>.
    /// </summary>
    public static Dictionary<MathMlElement, string>? SetConversionMemo(
        Dictionary<MathMlElement, string>? memo
    )
    {
        var previous = s_conversionMemo;
        s_conversionMemo = memo;
        return previous;
    }

    /// <summary>
    /// Resolves the <see cref="IToLatexConverter"/> for an element. Maps to <c>mathMLElementToLaTeXConverter</c>.
    /// </summary>
    public static IToLatexConverter For(MathMlElement mathMlElement) =>
        s_conversionMemo is not null
        && s_conversionMemo.TryGetValue(mathMlElement, out var precomputed)
            ? new PrecomputedConverter(precomputed)
            : new MathMlElementToLatexConverterAdapter(mathMlElement).ToLatexConverter();

    private sealed class PrecomputedConverter(string latex) : IToLatexConverter
    {
        public string Convert() => latex;
    }
}
