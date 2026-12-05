// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

namespace Defuddle.MathMlToLatex;

/// <summary>
/// Converts a MathML <c>&lt;mrow&gt;</c> grouping element into LaTeX. Maps to <c>MRow</c> of
/// <c>converters/mrow/mrow.ts</c>.
/// </summary>
/// <remarks>
/// By default it converts every child and joins the results with spaces. As a special case, when the row matches the
/// linear-system pattern (an opening <c>{</c> operator and an <c>&lt;mtable&gt;</c>, optionally followed by an empty
/// closing operator) it is rendered as a LaTeX <c>cases</c> environment.
/// </remarks>
/// <example>
/// <c>&lt;mrow&gt;&lt;mi&gt;a&lt;/mi&gt;&lt;mo&gt;+&lt;/mo&gt;&lt;mi&gt;b&lt;/mi&gt;&lt;/mrow&gt;</c> becomes <c>a + b</c>;
/// <c>&lt;mrow&gt;&lt;mo&gt;{&lt;/mo&gt;&lt;mtable&gt;...&lt;/mtable&gt;&lt;mo&gt;&lt;/mo&gt;&lt;/mrow&gt;</c> becomes
/// <c>\begin{cases} ... \end{cases}</c>.
/// </example>
internal sealed class MRow : IToLatexConverter
{
    private readonly MathMlElement _mathmlElement;

    /// <summary>Creates a converter for the given <c>mrow</c> element.</summary>
    public MRow(MathMlElement mathElement) => _mathmlElement = mathElement;

    /// <summary>Returns the LaTeX representation of this element.</summary>
    public string Convert()
    {
        // Linear system pattern: { + mtable, optionally closed by an empty operator
        if (LinearSystemPattern.Matches(_mathmlElement))
        {
            return ConvertAsLinearSystem();
        }

        return string.Join(
            " ",
            _mathmlElement
                .Children.Select(child => MathMlElementToLatexConverter.For(child))
                .Select(converter => converter.Convert())
        );
    }

    /// <summary>Renders the inner <c>&lt;mtable&gt;</c> rows as a LaTeX <c>cases</c> environment.</summary>
    private string ConvertAsLinearSystem()
    {
        var mtableChild = _mathmlElement.Children[1];
        var tableContent = string.Join(
            " \\\\ ",
            mtableChild
                .Children.Select(child => MathMlElementToLatexConverter.For(child))
                .Select(converter => converter.Convert())
        );

        return $"\\begin{{cases}} {tableContent} \\end{{cases}}";
    }
}
