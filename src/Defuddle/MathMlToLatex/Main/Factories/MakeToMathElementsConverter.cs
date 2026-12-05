// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

namespace Defuddle.MathMlToLatex;

/// <summary>Maps to <c>make-to-math-elements-converter.ts</c>.</summary>
internal static class MakeToMathElementsConverter
{
    /// <summary>Builds the parser of a MathML string. Maps to <c>makeToMathElementsConverter</c>.</summary>
    public static XmlToMathMlAdapter Make() => new(new ElementsToMathMlAdapter());
}
