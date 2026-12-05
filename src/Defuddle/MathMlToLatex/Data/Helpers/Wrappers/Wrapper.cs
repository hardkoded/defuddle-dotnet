// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

namespace Defuddle.MathMlToLatex;

/// <summary>Maps to <c>Wrapper</c>.</summary>
internal class Wrapper(string open, string close)
{
    /// <summary>Surrounds <paramref name="str"/> with the opening and closing strings.</summary>
    public string Wrap(string str) => open + str + close;
}
