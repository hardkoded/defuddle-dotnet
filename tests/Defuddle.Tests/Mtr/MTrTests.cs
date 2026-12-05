// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

using Defuddle.MathMlToLatex;

namespace Defuddle.Tests.Mtr;

/// <summary>
/// Maps to <c>data/usecases/mathml-to-latex-convertion/converters/mtr.test.ts</c>, <c>describe('MTr')</c> in <c>mathml-to-latex@1.8.0</c>.
/// </summary>
public sealed class MTrTests
{
    private static MathMlElement Mn(string v) => new("mn", v);

    private static MathMlElement Mtd(MathMlElement c) => new("mtd", "", [c]);

    [Fact]
    public void JoinsItsCellsWithAmpersands()
    {
        var mtr = new MathMlElement("mtr", "", [Mtd(Mn("1")), Mtd(Mn("2"))]);
        Assert.Equal("1 & 2", new MTr(mtr).Convert());
    }

    [Fact]
    public void WrapsItselfInAMatrixEnvironmentWhenFlaggedAsABareRow()
    {
        var mtr = new MathMlElement(
            "mtr",
            "",
            [Mtd(Mn("1")), Mtd(Mn("2"))],
            new Dictionary<string, string> { ["bareRow"] = "bareRow" }
        );
        Assert.Equal("\\begin{matrix}1 & 2\\end{matrix}", new MTr(mtr).Convert());
    }
}
