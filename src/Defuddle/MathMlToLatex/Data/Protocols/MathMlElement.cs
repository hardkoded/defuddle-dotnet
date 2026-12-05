// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

namespace Defuddle.MathMlToLatex;

/// <summary>
/// Internal, parser-agnostic representation of a MathML node. The whole conversion works on this tree rather than on DOM
/// nodes. Maps to <c>MathMLElement</c> of <c>mathml-to-latex</c> 1.8.0.
/// </summary>
internal class MathMlElement(
    string name,
    string value = "",
    List<MathMlElement>? children = null,
    Dictionary<string, string>? attributes = null
)
{
    /// <summary>Tag name of the element (for example <c>mrow</c>, <c>mfrac</c>, <c>mi</c>).</summary>
    public string Name { get; } = name;

    /// <summary>Text content of a leaf element; empty for elements that have children.</summary>
    public string Value { get; } = value;

    /// <summary>Child elements, in document order.</summary>
    public List<MathMlElement> Children { get; } = children ?? [];

    /// <summary>Element attributes. Mutable so the pipeline can flag nodes.</summary>
    public Dictionary<string, string> Attributes { get; set; } =
        attributes ?? new Dictionary<string, string>(StringComparer.Ordinal);
}

/// <summary>
/// Null-object <see cref="MathMlElement"/> used as a safe fallback when no element is available, so converters never have
/// to guard against <see langword="null"/>. Maps to <c>VoidMathMLElement</c>.
/// </summary>
internal sealed class VoidMathMlElement() : MathMlElement("void");
