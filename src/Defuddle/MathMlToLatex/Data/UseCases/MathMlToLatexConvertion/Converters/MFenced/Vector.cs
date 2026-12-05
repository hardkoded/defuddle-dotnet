// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

namespace Defuddle.MathMlToLatex;

/// <summary>
/// Joins the converted children with the requested separators and wraps them in the open/close fences. Maps to
/// <c>Vector</c> in <c>mfenced/vector.ts</c>.
/// </summary>
internal sealed class Vector
{
    private readonly string _open;
    private readonly string _close;
    private readonly IReadOnlyList<string> _separators;
    private readonly string _defaultSeparator;

    /// <summary>Creates a vector renderer; an empty fence defaults to a parenthesis.</summary>
    public Vector(
        string open,
        string close,
        IReadOnlyList<string> separators,
        string defaultSeparator
    )
    {
        _open = open.Length == 0 ? "(" : open;
        _close = close.Length == 0 ? ")" : close;
        _separators = separators;
        _defaultSeparator = defaultSeparator;
    }

    /// <summary>Joins the converted children and wraps them in the fences.</summary>
    public string Apply(IReadOnlyList<string> latexContents)
    {
        var contentWithoutWrapper = JoinWithManySeparators.Join(
            latexContents,
            _separators,
            _defaultSeparator
        );
        return new GenericWrapper(_open, _close).Wrap(contentWithoutWrapper);
    }
}
