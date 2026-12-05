// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

using System.Text;

namespace Defuddle.MathMlToLatex;

/// <summary>
/// Converts a MathML <c>&lt;mmultiscripts&gt;</c> element into LaTeX.
/// </summary>
/// <remarks>
/// Parses the structure the spec defines, <c>base (sub sup)* [mprescripts (presub presup)*]</c>, accepting the
/// <c>&lt;mprescripts/&gt;</c> marker at any position: every prescript pair is emitted as <c>{}_{sub}^{sup}</c> before the
/// base and every postscript pair after it, with <c>{}</c> atoms separating consecutive pairs so multiple pairs never
/// produce a LaTeX double-subscript error. <c>&lt;none/&gt;</c> placeholders and missing trailing scripts are omitted
/// instead of emitting empty <c>_{}</c>/<c>^{}</c>. Maps to <c>MMultiscripts</c>.
/// </remarks>
/// <example>
/// <c>&lt;mmultiscripts&gt;&lt;mi&gt;X&lt;/mi&gt;&lt;mprescripts/&gt;&lt;mn&gt;1&lt;/mn&gt;&lt;mn&gt;2&lt;/mn&gt;&lt;/mmultiscripts&gt;</c> becomes <c>{}_{1}^{2}X</c>.
/// </example>
/// <example>
/// <c>&lt;mmultiscripts&gt;&lt;mi&gt;F&lt;/mi&gt;&lt;mn&gt;1&lt;/mn&gt;&lt;mn&gt;2&lt;/mn&gt;&lt;mn&gt;3&lt;/mn&gt;&lt;mn&gt;4&lt;/mn&gt;&lt;/mmultiscripts&gt;</c> becomes <c>F_{1}^{2}{}_{3}^{4}</c>.
/// </example>
internal sealed class MMultiscripts : IToLatexConverter
{
    private readonly MathMlElement _mathmlElement;

    /// <summary>Creates the converter of a <c>mmultiscripts</c> element. Maps to the <c>MMultiscripts</c> constructor.</summary>
    public MMultiscripts(MathMlElement mathElement)
    {
        _mathmlElement = mathElement;
    }

    /// <summary>Returns the LaTeX representation of this element.</summary>
    /// <exception cref="InvalidNumberOfChildrenException">The base child is missing.</exception>
    public string Convert()
    {
        var name = _mathmlElement.Name;
        var children = _mathmlElement.Children;
        if (children.Count == 0)
        {
            throw new InvalidNumberOfChildrenException(name, 1, 0, "at least");
        }

        var @base = BaseLatex(children[0]);
        var (prescripts, postscripts) = SplitScripts(children.GetRange(1, children.Count - 1));

        return PairsLatex(prescripts, true) + @base + PairsLatex(postscripts, false);
    }

    /// <summary>
    /// Converts the base, grouping a multi-token result with braces so the scripts attach to all of it (and never collide
    /// with the base's own scripts, e.g. a <c>msub</c> base). An empty base becomes an empty atom so the surrounding
    /// scripts still have something valid to attach to.
    /// </summary>
    private static string BaseLatex(MathMlElement @base)
    {
        var latex = MathMlElementToLatexConverter.For(@base).Convert();
        if (latex.Length == 0)
        {
            return "{}";
        }

        return latex.Length == 1 ? latex : $"{{{latex}}}";
    }

    /// <summary>Splits the script children at the <c>&lt;mprescripts/&gt;</c> marker, wherever it is.</summary>
    private static (List<ScriptPair> Prescripts, List<ScriptPair> Postscripts) SplitScripts(
        List<MathMlElement> scripts
    )
    {
        var markerIndex = scripts.FindIndex(child => child.Name == "mprescripts");
        var postscripts = markerIndex == -1 ? scripts : scripts.GetRange(0, markerIndex);
        var prescripts =
            markerIndex == -1
                ? []
                : scripts.GetRange(markerIndex + 1, scripts.Count - markerIndex - 1);

        return (ToPairs(prescripts), ToPairs(postscripts));
    }

    private static List<ScriptPair> ToPairs(List<MathMlElement> elements)
    {
        var pairs = new List<ScriptPair>();
        for (var i = 0; i < elements.Count; i += 2)
        {
            pairs.Add(
                new ScriptPair(
                    ScriptLatex(elements[i]),
                    ScriptLatex(i + 1 < elements.Count ? elements[i + 1] : null)
                )
            );
        }

        return pairs;
    }

    /// <summary><c>&lt;none/&gt;</c> placeholders and missing trailing scripts become empty scripts.</summary>
    private static string ScriptLatex(MathMlElement? element)
    {
        if (element is null || element.Name == "none")
        {
            return string.Empty;
        }

        return MathMlElementToLatexConverter.For(element).Convert();
    }

    /// <summary>
    /// Renders the pairs. Prescript pairs always hang off their own empty <c>{}</c> atom; the first postscript pair
    /// attaches straight to the base and every following pair gets a <c>{}</c> atom, which is what prevents
    /// double-subscript errors. Fully empty pairs have no LaTeX representation and are skipped.
    /// </summary>
    private static string PairsLatex(List<ScriptPair> pairs, bool isPrescript)
    {
        var latex = new StringBuilder();
        var attachesToBase = !isPrescript;

        foreach (var pair in pairs)
        {
            var scripts =
                (pair.Sub.Length != 0 ? $"_{{{pair.Sub}}}" : string.Empty)
                + (pair.Sup.Length != 0 ? $"^{{{pair.Sup}}}" : string.Empty);
            if (scripts.Length == 0)
            {
                continue;
            }

            latex.Append(attachesToBase ? string.Empty : "{}").Append(scripts);
            attachesToBase = false;
        }

        return latex.ToString();
    }

    /// <summary>One (subscript, superscript) column of the scripts list, already converted. Maps to <c>ScriptPair</c>.</summary>
    private sealed record ScriptPair(string Sub, string Sup);
}
