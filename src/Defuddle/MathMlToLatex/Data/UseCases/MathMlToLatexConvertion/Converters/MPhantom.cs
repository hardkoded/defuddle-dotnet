// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

namespace Defuddle.MathMlToLatex;

/// <summary>
/// Converts a MathML <c>&lt;mphantom&gt;</c> element into LaTeX.
/// </summary>
/// <remarks>
/// The element reserves layout space without rendering content, so it produces an empty string. Maps to
/// <c>MPhantom</c> in <c>mphantom.ts</c>.
/// </remarks>
internal sealed class MPhantom : IToLatexConverter
{
    /// <summary>Creates a converter for <paramref name="mathElement"/>.</summary>
    public MPhantom(MathMlElement mathElement)
    {
        // The element has no content to render, so nothing is read from it.
        _ = mathElement;
    }

    /// <summary>Returns the LaTeX representation of this element.</summary>
    public string Convert() => string.Empty;
}
