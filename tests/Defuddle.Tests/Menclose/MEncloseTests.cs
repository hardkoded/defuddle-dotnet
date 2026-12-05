// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

using Defuddle.MathMlToLatex;

namespace Defuddle.Tests.Menclose;

/// <summary>
/// Maps to <c>data/usecases/mathml-to-latex-convertion/converters/menclose.test.ts</c>, <c>describe('MEnclose')</c> in <c>mathml-to-latex@1.8.0</c>.
/// </summary>
public sealed class MEncloseTests
{
    private static MathMlElement Mi(string v) => new("mi", v);

    private static MathMlElement Menclose(string? notation) =>
        new(
            "menclose",
            "",
            [Mi("a")],
            !string.IsNullOrEmpty(notation)
                ? new Dictionary<string, string> { ["notation"] = notation! }
                : []
        );

    [Theory]
    [InlineData("box", "\\boxed{a}")]
    [InlineData("roundedbox", "\\boxed{a}")]
    [InlineData("circle", "\\boxed{a}")]
    [InlineData("top", "\\overline{a}")]
    [InlineData("bottom", "\\underline{a}")]
    [InlineData("left", "\\left|a")]
    [InlineData("right", "a\\right|")]
    [InlineData("updiagonalstrike", "\\cancel{a}")]
    [InlineData("downdiagonalstrike", "\\bcancel{a}")]
    [InlineData("horizontalstrike", "\\hcancel{a}")]
    public void WrapsTheContentAccordingToTheNotation(string notation, string expected)
    {
        Assert.Equal(expected, new MEnclose(Menclose(notation)).Convert());
    }
}
