// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

namespace Defuddle.MathMlToLatex;

/// <summary>
/// Common contract implemented by every element converter: turn the wrapped MathML element into a LaTeX string. Maps to
/// <c>ToLaTeXConverter</c>.
/// </summary>
internal interface IToLatexConverter
{
    /// <summary>Returns the LaTeX representation of the wrapped element.</summary>
    string Convert();
}
