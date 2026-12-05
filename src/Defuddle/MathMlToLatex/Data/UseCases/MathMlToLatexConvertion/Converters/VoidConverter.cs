// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

namespace Defuddle.MathMlToLatex;

/// <summary>Converts <c>void</c> to nothing. Maps to <c>Void</c>; renamed because <c>Void</c> is a keyword type.</summary>
internal sealed class VoidConverter(MathMlElement mathMlElement) : IToLatexConverter
{
    /// <inheritdoc />
    public string Convert() => string.Empty;
}
