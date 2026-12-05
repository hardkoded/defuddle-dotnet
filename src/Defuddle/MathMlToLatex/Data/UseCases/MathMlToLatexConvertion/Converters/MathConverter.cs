// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

namespace Defuddle.MathMlToLatex;

/// <summary>Converts <c>math</c>. Maps to <c>Math</c>; renamed because it would hide <see cref="System.Math"/>.</summary>
internal sealed class MathConverter(MathMlElement mathElement) : IToLatexConverter
{
    /// <inheritdoc />
    public string Convert() =>
        NormalizeWhitespace.NormalizeWhiteSpaces(
            string.Join(
                " ",
                mathElement.Children.Select(child =>
                    MathMlElementToLatexConverter.For(child).Convert()
                )
            )
        );
}
