// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

using Defuddle.MathMlToLatex;

namespace Defuddle.Tests.Mtable;

/// <summary>
/// Maps to <c>data/usecases/mathml-to-latex-convertion/converters/mtable/mtable.test.ts</c>, <c>describe('MTable')</c> in <c>mathml-to-latex@1.8.0</c>.
/// </summary>
public sealed class MTableTests
{
    private static MathMlElement Mn(string v) => new("mn", v);

    private static MathMlElement Mtd(MathMlElement c) => new("mtd", "", [c]);

    private static MathMlElement Mtr(params MathMlElement[] cells) => new("mtr", "", [.. cells]);

    [Fact]
    public void JoinsCellsWithAmpersandsAndRowsWithLineBreaks()
    {
        var mtable = new MathMlElement(
            "mtable",
            "",
            [Mtr(Mtd(Mn("1")), Mtd(Mn("2"))), Mtr(Mtd(Mn("3")), Mtd(Mn("4")))]
        );
        Assert.Equal("1 & 2 \\\\\n3 & 4", new MTable(mtable).Convert());
    }

    [Fact]
    public void WrapsItselfInAMatrixEnvironmentWhenFlaggedAsAnInnerTable()
    {
        var mtable = new MathMlElement(
            "mtable",
            "",
            [Mtr(Mtd(Mn("1")))],
            new Dictionary<string, string> { ["innerTable"] = "innerTable" }
        );
        Assert.Equal("\\begin{matrix}1\\end{matrix}", new MTable(mtable).Convert());
    }
}
