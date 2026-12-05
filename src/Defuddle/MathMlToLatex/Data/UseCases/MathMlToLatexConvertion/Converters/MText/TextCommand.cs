// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

namespace Defuddle.MathMlToLatex;

/// <summary>
/// Wraps a text value in the LaTeX text/font command(s) matching the given <c>mathvariant</c>. Maps to
/// <c>TextCommand</c> of <c>converters/mtext/text-command.ts</c>.
/// </summary>
internal sealed class TextCommand
{
    private readonly string _mathvariant;

    public TextCommand(string? mathvariant)
    {
        _mathvariant = string.IsNullOrEmpty(mathvariant) ? "normal" : mathvariant;
    }

    private string[] Commands =>
        _mathvariant switch
        {
            "bold" => ["\\textbf"],
            "italic" => ["\\textit"],
            "bold-italic" => ["\\textit", "\\textbf"],
            "double-struck" => ["\\mathbb"],
            "monospace" => ["\\mathtt"],
            "bold-fraktur" or "fraktur" => ["\\mathfrak"],
            _ => ["\\text"],
        };

    /// <summary>Wraps <paramref name="value"/> in the commands of the <c>mathvariant</c>. Maps to <c>apply</c>.</summary>
    public string Apply(string value)
    {
        var acc = "";
        var commands = Commands;
        for (var index = 0; index < commands.Length; index++)
        {
            acc = index == 0 ? $"{commands[index]}{{{value}}}" : $"{commands[index]}{{{acc}}}";
        }

        return acc;
    }
}
