// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

using Defuddle.MathMlToLatex;

namespace Defuddle;

/// <summary>
/// Converts MathML to LaTeX. Maps to <c>MathMLToLaTeX</c> of the <c>mathml-to-latex</c> package 1.8.0 (MIT, Copyright (c)
/// Alexandre Nunes), which upstream defuddle uses in its Node.js and full builds.
/// </summary>
internal static class DefuddleMathMlToLatex
{
    /// <summary>Converts the <c>math</c> elements of a MathML string. Maps to <c>MathMLToLaTeX.convert</c>.</summary>
    /// <exception cref="InvalidNumberOfChildrenException">An element does not have the number of children its tag requires.</exception>
    public static string Convert(string mathml)
    {
        var mathmlElements = MakeToMathElementsConverter.Make().Convert(mathml);
        return string.Concat(mathmlElements.Select(TreeToLatex.ConvertTreeToLatex)).TrimJs();
    }
}
