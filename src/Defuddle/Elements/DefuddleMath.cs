// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

using AngleSharp.Dom;

namespace Defuddle;

/// <summary>
/// Entry point for math functionality. Maps to <c>defuddle/src/elements/math.ts</c>, which exports the full build in the
/// Node.js build (<c>math.full.ts</c>). MathML converts to LaTeX with <see cref="DefuddleMathMlToLatex"/>. The port has no
/// LaTeX-to-MathML converter (upstream uses <c>temml</c>), so LaTeX-only math is kept as text, as in <c>math.core.ts</c>.
/// </summary>
internal static class DefuddleMath
{
    /// <summary>The math standardization rules. Maps to <c>mathRules</c>.</summary>
    public static readonly IReadOnlyList<ElementStandardizationRule> MathRules =
        DefuddleMathBase.CreateMathRules(GetLatexFromElement);

    /// <summary>Gets the LaTeX of an element, converting its MathML when it has no LaTeX. Maps to <c>getLatexFromElement</c>.</summary>
    public static string? GetLatexFromElement(IElement el)
    {
        // First try basic LaTeX extraction
        var basicLatex = DefuddleMathBase.GetBasicLatexFromElement(el);
        if (!string.IsNullOrEmpty(basicLatex))
        {
            return basicLatex;
        }

        // If no LaTeX found but we have MathML, convert it
        var mathData = DefuddleMathBase.GetMathMLFromElement(el);
        if (!string.IsNullOrEmpty(mathData?.Mathml))
        {
            try
            {
                return DefuddleMathMlToLatex.Convert(mathData!.Mathml);
            }
            catch (Exception exception) when (exception is not OutOfMemoryException)
            {
                // The MathML cannot be converted.
            }
        }

        return null;
    }

    /// <summary>Creates the clean math element. Maps to <c>createCleanMathEl</c>.</summary>
    public static IElement CreateCleanMathEl(
        MathData? mathData,
        string? latex,
        bool isBlock,
        IDocument doc
    ) => DefuddleMathBase.CreateMathElement(mathData, latex, isBlock, doc);
}
