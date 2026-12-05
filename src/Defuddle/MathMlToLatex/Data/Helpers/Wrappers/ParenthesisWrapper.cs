// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

namespace Defuddle.MathMlToLatex;

/// <summary>Wraps a string in auto-sizing parentheses. Maps to <c>ParenthesisWrapper</c>.</summary>
internal sealed class ParenthesisWrapper
{
    /// <summary>Surrounds <paramref name="str"/> with <c>\left(</c> and <c>\right)</c>.</summary>
    public string Wrap(string str) => new Wrapper("\\left(", "\\right)").Wrap(str);

    /// <summary>Wraps <paramref name="str"/> only when it is longer than one character.</summary>
    public string WrapIfMoreThanOneChar(string str) => str.Length <= 1 ? str : Wrap(str);
}
