// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

namespace Defuddle.MathMlToLatex;

/// <summary>
/// A pre-pass over the parsed element tree, run before conversion. Maps to <c>TreeNormalizer</c>.
/// </summary>
internal interface ITreeNormalizer
{
    /// <summary>Rewrites or annotates the tree in place.</summary>
    void Normalize();
}
