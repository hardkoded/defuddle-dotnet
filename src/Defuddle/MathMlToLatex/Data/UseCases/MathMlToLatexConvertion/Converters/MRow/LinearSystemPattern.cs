// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

namespace Defuddle.MathMlToLatex;

/// <summary>
/// Detects the linear-system/piecewise shape emitted by editors and MathJax: an <c>&lt;mrow&gt;</c> holding an opening
/// <c>{</c> operator and an <c>&lt;mtable&gt;</c>, optionally followed by an empty closing <c>&lt;mo&gt;</c>. The
/// <c>&lt;mrow&gt;</c> converter renders this shape as a LaTeX <c>cases</c> environment, so the inner table must not
/// receive another environment wrapper of its own. Maps to <c>LinearSystemPattern</c> of
/// <c>converters/mrow/linear-system-pattern.ts</c>.
/// </summary>
internal sealed class LinearSystemPattern
{
    private readonly MathMlElement _element;

    /// <summary>Creates a detector for the given element.</summary>
    public LinearSystemPattern(MathMlElement element) => _element = element;

    /// <summary>Returns <see langword="true"/> when the element matches the pattern.</summary>
    public static bool Matches(MathMlElement element) =>
        new LinearSystemPattern(element).MatchesCore();

    private bool MatchesCore()
    {
        if (_element.Name != "mrow")
        {
            return false;
        }

        var children = _element.Children;
        if (children.Count != 2 && children.Count != 3)
        {
            return false;
        }

        return IsOpeningBrace(children[0])
            && IsTable(children[1])
            && IsEmptyClosing(children.Count > 2 ? children[2] : null);
    }

    private static bool IsOpeningBrace(MathMlElement child) =>
        child.Name == "mo" && child.Value.TrimJs() == "{";

    private static bool IsTable(MathMlElement child) => child.Name == "mtable";

    private static bool IsEmptyClosing(MathMlElement? child) =>
        child is null || (child.Name == "mo" && child.Value.TrimJs() == "");
}
