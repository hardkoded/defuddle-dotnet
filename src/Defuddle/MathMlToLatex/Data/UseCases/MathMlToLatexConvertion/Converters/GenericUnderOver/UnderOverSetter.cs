// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

namespace Defuddle.MathMlToLatex;

/// <summary>
/// Applies the accent to the content as a LaTeX accent command, or wraps it with <c>\underset</c>/<c>\overset</c>. Maps to
/// <c>UnderOverSetter</c>.
/// </summary>
internal sealed class UnderOverSetter
{
    private readonly TagTypes _type;

    /// <summary>Creates a setter for an under or over element. Maps to the <c>UnderOverSetter</c> constructor.</summary>
    public UnderOverSetter(TagTypes type)
    {
        _type = type;
    }

    private string DefaultCommand => _type == TagTypes.Under ? "\\underset" : "\\overset";

    /// <summary>Applies <paramref name="accent"/> to <paramref name="content"/>.</summary>
    public string Apply(string content, string accent) =>
        Array.IndexOf(LatexAccents.Accents, accent) >= 0
            ? $"{accent}{{{content}}}"
            : $"{DefaultCommand}{{{accent}}}{{{content}}}";
}

/// <summary>Whether an under/over element sets its accent below or above the content. Maps to <c>TagTypes</c>.</summary>
internal enum TagTypes
{
    /// <summary>The accent goes below the content.</summary>
    Under,

    /// <summary>The accent goes above the content.</summary>
    Over,
}
