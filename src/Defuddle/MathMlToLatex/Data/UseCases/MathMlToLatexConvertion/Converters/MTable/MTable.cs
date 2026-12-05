// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

namespace Defuddle.MathMlToLatex;

/// <summary>
/// Converts a MathML <c>&lt;mtable&gt;</c> element into LaTeX matrix rows. Maps to <c>MTable</c> of
/// <c>converters/mtable/mtable.ts</c>.
/// </summary>
/// <remarks>
/// Each row child is converted and the results are joined with <c>\\</c> row separators. Flags set by the tree pre-pass
/// control the wrapper: <c>innerTable</c> (table nested in another table) wraps the rows in a <c>matrix</c> environment,
/// and <c>bareTable</c> (table that no other converter wraps) wraps them in <c>matrix</c>, or in <c>aligned</c> when
/// <see cref="EquationAlignment"/> recognizes the input tree as multiline equation alignment, so <c>&amp;</c>/<c>\\</c>
/// never end up outside an environment.
/// </remarks>
/// <example>
/// <c>&lt;mtable&gt;&lt;mtr&gt;&lt;mtd&gt;&lt;mn&gt;1&lt;/mn&gt;&lt;/mtd&gt;&lt;/mtr&gt;&lt;/mtable&gt;</c> becomes
/// <c>\begin{matrix}1\end{matrix}</c>.
/// </example>
internal sealed class MTable : IToLatexConverter
{
    private readonly MathMlElement _mathmlElement;

    /// <summary>Creates a converter for the given <c>mtable</c> element.</summary>
    public MTable(MathMlElement mathElement) => _mathmlElement = mathElement;

    /// <summary>Returns the LaTeX representation of this element.</summary>
    public string Convert()
    {
        var tableContent = string.Join(
            " \\\\\n",
            _mathmlElement
                .Children.Select(child => MathMlElementToLatexConverter.For(child))
                .Select(converter => converter.Convert())
        );

        // Both flags are set by the iterative pre-pass in tree-to-latex.
        if (HasFlag("innerTable"))
        {
            return Wrap(tableContent, "matrix");
        }

        if (HasFlag("bareTable"))
        {
            return Wrap(
                tableContent,
                EquationAlignment.Matches(_mathmlElement) ? "aligned" : "matrix"
            );
        }

        return tableContent;
    }

    /// <summary>Wraps the rows in the given LaTeX environment.</summary>
    private static string Wrap(string latex, string environment) =>
        $"\\begin{{{environment}}}{latex}\\end{{{environment}}}";

    /// <summary>Checks whether the given flag attribute is present and truthy.</summary>
    private bool HasFlag(string flag) =>
        _mathmlElement.Attributes.TryGetValue(flag, out var value) && value.Length > 0;
}
