// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

namespace Defuddle.MathMlToLatex;

/// <summary>
/// Resolves a single operator value to its LaTeX command via operator lookup tables, falling back to UTF-8 conversion.
/// Maps to <c>Operator</c> of <c>converters/mo/operator.ts</c>.
/// </summary>
internal sealed class Operator
{
    private readonly string _value;

    public Operator(string value)
    {
        _value = value;
    }

    /// <summary>Resolves <paramref name="value"/> to its LaTeX command. Maps to <c>Operator.operate</c>.</summary>
    public static string Operate(string value) => new Operator(value).OperateInternal();

    // Entries mapped to an empty string (for example the invisible operators U+2061-U+2064) are valid results, not
    // lookup misses: upstream uses `??` instead of `||`.
    private string OperateInternal() =>
        FindByCharacter()
        ?? FindByGlyph()
        ?? FindByNumber()
        ?? new HashUtf8ToLtXConverter().Convert(_value);

    private string? FindByCharacter() =>
        DefuddleMathMlToLatexTables.OperatorsByChar.TryGetValue(_value, out var found)
            ? found
            : null;

    private string? FindByGlyph() =>
        DefuddleMathMlToLatexTables.OperatorsByGlyph.TryGetValue(_value, out var found)
            ? found
            : null;

    private string? FindByNumber() =>
        DefuddleMathMlToLatexTables.NumbersByGlyph.TryGetValue(_value, out var found)
            ? found
            : null;
}
