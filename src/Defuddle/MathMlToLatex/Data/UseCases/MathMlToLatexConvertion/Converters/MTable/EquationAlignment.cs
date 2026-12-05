// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

using System.Text.RegularExpressions;

namespace Defuddle.MathMlToLatex;

/// <summary>
/// Detects whether a <c>&lt;mtable&gt;</c> declares multiline equation alignment, the shape LaTeX-to-MathML emitters
/// (MathJax, LaTeXML) produce for <c>align</c>: a <c>columnalign</c> declaration, on the table or spread over its
/// rows/cells, mixing <c>right</c> and <c>left</c> columns. Maps to <c>EquationAlignment</c> of
/// <c>converters/mtable/equation-alignment.ts</c>.
/// </summary>
/// <remarks>
/// The decision deliberately reads formatting metadata only, never cell content: per the MathML spec a table without
/// <c>columnalign</c> defaults to centered columns, so inferring alignment from what the cells contain would contradict
/// the declared presentation. Used by the <c>&lt;mtable&gt;</c> converter to pick <c>aligned</c> over <c>matrix</c> when
/// it has to wrap a bare table in an environment.
/// </remarks>
internal sealed class EquationAlignment
{
    private static readonly Regex s_whitespaceRun = new(
        @"\s+",
        RegexOptions.None,
        TimeSpan.FromSeconds(2)
    );

    private readonly MathMlElement _table;

    /// <summary>Creates a detector for the given table.</summary>
    public EquationAlignment(MathMlElement table) => _table = table;

    /// <summary>Returns <see langword="true"/> when the table declares mixed right/left column alignment.</summary>
    public static bool Matches(MathMlElement table) => new EquationAlignment(table).MatchesCore();

    private bool MatchesCore()
    {
        var tokens = new HashSet<string>(ColumnAlignTokens(), StringComparer.Ordinal);
        return tokens.Contains("right") && tokens.Contains("left");
    }

    private List<string> ColumnAlignTokens()
    {
        var rows = Rows();
        var cells = rows.SelectMany(Cells);

        return new[] { _table }
            .Concat(rows)
            .Concat(cells)
            .Select(element =>
                element.Attributes.TryGetValue("columnalign", out var value) ? value : null
            )
            .Where(value => !string.IsNullOrEmpty(value))
            .SelectMany(value => s_whitespaceRun.Split(value!.TrimJs()))
            .ToList();
    }

    private List<MathMlElement> Rows() =>
        _table.Children.Where(child => child.Name == "mtr").ToList();

    private static IEnumerable<MathMlElement> Cells(MathMlElement row) =>
        row.Children.Where(child => child.Name == "mtd");
}
