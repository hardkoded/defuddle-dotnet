// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

using Defuddle.MathMlToLatex;

namespace Defuddle.Tests.Mspace;

/// <summary>
/// Maps to <c>data/usecases/mathml-to-latex-convertion/converters/mspace.test.ts</c>, <c>describe('MSpace')</c> in <c>mathml-to-latex@1.8.0</c>.
/// </summary>
public sealed class MSpaceTests
{
    private static MathMlElement Mspace(Dictionary<string, string>? attributes = null) =>
        new("mspace", "", [], attributes ?? []);

    [Fact]
    public void EmitsALaTeXLineBreakForLinebreakNewline()
    {
        Assert.Equal(
            " \\\\ ",
            new MSpace(
                Mspace(new Dictionary<string, string> { ["linebreak"] = "newline" })
            ).Convert()
        );
    }

    [Fact]
    public void EmitsASingleSpaceOtherwise()
    {
        Assert.Equal(" ", new MSpace(Mspace()).Convert());
    }
}
