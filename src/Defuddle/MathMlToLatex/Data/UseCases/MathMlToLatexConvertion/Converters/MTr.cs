// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

namespace Defuddle.MathMlToLatex;

/// <summary>
/// Converts a MathML <c>&lt;mtr&gt;</c> (table row) element into LaTeX. Maps to <c>MTr</c> of
/// <c>converters/mtr.ts</c>.
/// </summary>
/// <remarks>
/// Each cell child is converted and the results are joined with the <c>&amp;</c> column separator used inside LaTeX
/// matrix environments. When the row carries the <c>bareRow</c> flag (set by the tree pre-pass for rows with no
/// <c>&lt;mtable&gt;</c> ancestor) it wraps itself in a <c>matrix</c> environment, so the <c>&amp;</c> separators never end
/// up outside an environment.
/// </remarks>
/// <example>
/// <c>&lt;mtr&gt;&lt;mtd&gt;&lt;mn&gt;1&lt;/mn&gt;&lt;/mtd&gt;&lt;mtd&gt;&lt;mn&gt;2&lt;/mn&gt;&lt;/mtd&gt;&lt;/mtr&gt;</c>
/// becomes <c>1 &amp; 2</c>.
/// </example>
internal sealed class MTr : IToLatexConverter
{
    private readonly MathMlElement _mathmlElement;

    /// <summary>Creates a converter for the given <c>mtr</c> element.</summary>
    public MTr(MathMlElement mathElement) => _mathmlElement = mathElement;

    /// <summary>Returns the LaTeX representation of this element.</summary>
    public string Convert()
    {
        var row = string.Join(
            " & ",
            _mathmlElement
                .Children.Select(child => MathMlElementToLatexConverter.For(child))
                .Select(converter => converter.Convert())
        );

        // The `bareRow` flag is set by the iterative pre-pass in tree-to-latex.
        return
            _mathmlElement.Attributes.TryGetValue("bareRow", out var bareRow) && bareRow.Length > 0
            ? $"\\begin{{matrix}}{row}\\end{{matrix}}"
            : row;
    }
}
