// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

using Defuddle.MathMlToLatex;

namespace Defuddle.Tests.Mfenced;

/// <summary>
/// Maps to <c>data/usecases/mathml-to-latex-convertion/converters/mfenced/mfenced.test.ts</c>, <c>describe('MFenced')</c> in <c>mathml-to-latex@1.8.0</c>.
/// </summary>
public sealed class MFencedTests
{
    private static MathMlElement Mn(string v) => new("mn", v);

    private static MathMlElement Mtd(MathMlElement c) => new("mtd", "", [c]);

    private static MathMlElement Mtr(params MathMlElement[] cells) => new("mtr", "", [.. cells]);

    private static MathMlElement Mfenced(
        List<MathMlElement> children,
        Dictionary<string, string>? attributes = null
    ) => new("mfenced", "", children, attributes ?? []);

    [Fact]
    public void RendersAVectorWrappedInParenthesesJoinedByCommasByDefault()
    {
        Assert.Equal(
            "\\left(3,2,1\\right)",
            new MFenced(Mfenced([Mn("3"), Mn("2"), Mn("1")])).Convert()
        );
    }

    [Fact]
    public void RendersAContainedMtableAsTheMatrixEnvironmentMatchingItsFences()
    {
        var table = new MathMlElement("mtable", "", [Mtr(Mtd(Mn("1")), Mtd(Mn("2")))]);
        Assert.Equal(
            "\\begin{bmatrix}\n1 & 2\n\\end{bmatrix}",
            new MFenced(
                Mfenced([table], new Dictionary<string, string> { ["open"] = "[", ["close"] = "]" })
            ).Convert()
        );
    }
}
