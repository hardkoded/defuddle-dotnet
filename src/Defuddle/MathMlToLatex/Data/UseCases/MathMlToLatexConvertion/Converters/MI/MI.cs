// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

namespace Defuddle.MathMlToLatex;

/// <summary>
/// Converts a MathML <c>&lt;mi&gt;</c> (identifier) element into LaTeX.
/// </summary>
/// <remarks>
/// Maps known math symbols/glyphs to their LaTeX commands (falling back to UTF-8 conversion), then wraps the result
/// according to the <c>mathvariant</c> attribute. For example <c>&lt;mi mathvariant="bold"&gt;x&lt;/mi&gt;</c> becomes
/// <c>\mathbf{x}</c>. Maps to <c>MI</c> of <c>converters/mi/mi.ts</c>.
/// </remarks>
internal sealed class MI : IToLatexConverter
{
    private readonly MathMlElement _mathmlElement;

    private readonly IUtf8Converter _utf8Converter = new HashUtf8ToLtXConverter();

    public MI(MathMlElement mathElement)
    {
        _mathmlElement = mathElement;
    }

    /// <returns>The LaTeX representation of this element.</returns>
    public string Convert()
    {
        var normalizedValue = NormalizeWhitespace.NormalizeWhiteSpaces(_mathmlElement.Value);
        if (normalizedValue == " ")
        {
            return Character.Apply(normalizedValue);
        }

        var trimmedValue = normalizedValue.TrimJs();
        var convertedChar = Character.Apply(trimmedValue);

        var parsedChar = _utf8Converter.Convert(convertedChar);
        if (parsedChar != convertedChar)
        {
            return parsedChar;
        }

        return WrapInMathVariant(convertedChar, GetMathVariant(_mathmlElement.Attributes));
    }

    /// <summary>Extracts the <c>mathvariant</c> attribute value, or <see langword="null"/> when absent.</summary>
    private static string? GetMathVariant(Dictionary<string, string>? attributes)
    {
        if (
            attributes is null
            || !attributes.TryGetValue("mathvariant", out var mathVariant)
            || mathVariant.Length == 0
        )
        {
            return null;
        }

        return mathVariant;
    }

    /// <summary>Wraps the value in the LaTeX font command matching the given <c>mathvariant</c>.</summary>
    private static string WrapInMathVariant(string value, string? mathVariant) =>
        mathVariant switch
        {
            "bold" => $"\\mathbf{{{value}}}",
            "italic" => $"\\mathit{{{value}}}",
            "bold-italic" => $"\\mathbf{{\\mathit{{{value}}}}}",
            "double-struck" => $"\\mathbb{{{value}}}",
            "bold-fraktur" => $"\\mathbf{{\\mathfrak{{{value}}}}}",
            "script" => $"\\mathcal{{{value}}}",
            "bold-script" => $"\\mathbf{{\\mathcal{{{value}}}}}",
            "fraktur" => $"\\mathfrak{{{value}}}",
            "sans-serif" => $"\\mathsf{{{value}}}",
            "bold-sans-serif" => $"\\mathbf{{\\mathsf{{{value}}}}}",
            "sans-serif-italic" => $"\\mathsf{{\\mathit{{{value}}}}}",
            "sans-serif-bold-italic" => $"\\mathbf{{\\mathsf{{\\mathit{{{value}}}}}}}",
            "monospace" => $"\\mathtt{{{value}}}",
            _ => value,
        };
}
