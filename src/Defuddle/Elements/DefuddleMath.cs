// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

using AngleSharp.Dom;
using Temml;

namespace Defuddle;

/// <summary>
/// Entry point for math functionality. Maps to <c>defuddle/src/elements/math.ts</c>, which exports the full build in the
/// Node.js build (<c>math.full.ts</c>). MathML converts to LaTeX with <see cref="DefuddleMathMlToLatex"/>. LaTeX converts to MathML with
/// the <c>Temml</c> package, a port of <c>temml</c>, which upstream uses in the same place. When the conversion throws or
/// yields no <c>math</c> element, the LaTeX is kept as text.
/// </summary>
internal static class DefuddleMath
{
    /// <summary>The math standardization rules. Maps to <c>mathRules</c>.</summary>
    public static readonly IReadOnlyList<ElementStandardizationRule> MathRules = CreateMathRules(
        RenderToString
    );

    /// <summary>Renders LaTeX to markup. Maps to <c>temml.renderToString</c>.</summary>
    internal delegate string RenderToStringDelegate(string latex, TemmlOptions options);

    /// <summary>Creates the math rules over a renderer. Maps to <c>mathRules</c>. A test seam for upstream's mock of <c>temml</c>.</summary>
    internal static IReadOnlyList<ElementStandardizationRule> CreateMathRules(
        RenderToStringDelegate renderToString
    ) => DefuddleMathBase.CreateMathRules(GetLatexFromElement, CreateLatexToMathML(renderToString));

    /// <summary>Converts LaTeX to a MathML element, or returns null. Maps to <c>latexToMathML</c>.</summary>
    internal static LatexToMathML CreateLatexToMathML(RenderToStringDelegate renderToString) =>
        (latex, isBlock, doc) =>
        {
            try
            {
                var mathml = renderToString(
                    latex,
                    new TemmlOptions { DisplayMode = isBlock, ThrowOnError = false }
                );
                return DefuddleDom.ParseHtml(doc, mathml).QuerySelector("math");
            }
            catch (Exception exception) when (exception is not OutOfMemoryException)
            {
                // Temml throws ParseError, and InvalidOperationException for some malformed input.
                return null;
            }
        };

    private static string RenderToString(string latex, TemmlOptions options) =>
        TemmlRenderer.RenderToString(latex, options);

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
    ) =>
        DefuddleMathBase.CreateMathElement(
            mathData,
            latex,
            isBlock,
            doc,
            CreateLatexToMathML(RenderToString)
        );
}
