// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

namespace Defuddle.MathMlToLatex;

/// <summary>Wraps a string in braces. Maps to <c>BracketWrapper</c>.</summary>
internal sealed class BracketWrapper
{
    /// <summary>Surrounds <paramref name="str"/> with braces.</summary>
    public string Wrap(string str) => new Wrapper("{", "}").Wrap(str);
}
