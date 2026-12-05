// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

namespace Defuddle.MathMlToLatex;

/// <summary>
/// Resolves a single identifier value to its LaTeX command via symbol lookup tables, falling back to UTF-8 conversion.
/// Maps to <c>Character</c> of <c>converters/mi/character.ts</c>.
/// </summary>
internal sealed class Character
{
    private readonly string _value;

    public Character(string value)
    {
        _value = value;
    }

    /// <summary>Resolves <paramref name="value"/> to its LaTeX command. Maps to <c>Character.apply</c>.</summary>
    public static string Apply(string value) => new Character(value).ApplyInternal();

    // Entries mapped to an empty string (for example the invisible operators U+2061-U+2064) are valid results, not
    // lookup misses: upstream uses `??` instead of `||`.
    private string ApplyInternal() =>
        FindByCharacter()
        ?? FindByGlyph()
        ?? FindByNumber()
        ?? new HashUtf8ToLtXConverter().Convert(_value);

    private string? FindByCharacter() =>
        DefuddleMathMlToLatexTables.SymbolsByChar.TryGetValue(_value, out var found) ? found : null;

    private string? FindByGlyph() =>
        DefuddleMathMlToLatexTables.SymbolsByGlyph.TryGetValue(_value, out var found)
            ? found
            : null;

    private string? FindByNumber() =>
        DefuddleMathMlToLatexTables.NumbersByGlyph.TryGetValue(_value, out var found)
            ? found
            : null;
}
