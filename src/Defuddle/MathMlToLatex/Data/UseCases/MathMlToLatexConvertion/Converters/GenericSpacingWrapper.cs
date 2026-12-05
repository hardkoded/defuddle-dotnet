// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

namespace Defuddle.MathMlToLatex;

/// <summary>Joins the LaTeX of the children with spaces. Maps to <c>GenericSpacingWrapper</c>.</summary>
internal sealed class GenericSpacingWrapper(MathMlElement mathElement) : IToLatexConverter
{
    /// <inheritdoc />
    public string Convert() =>
        string.Join(
            " ",
            mathElement.Children.Select(child => MathMlElementToLatexConverter.For(child).Convert())
        );
}
