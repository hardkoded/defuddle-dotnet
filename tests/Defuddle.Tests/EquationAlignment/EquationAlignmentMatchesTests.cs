// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

using Defuddle.MathMlToLatex;
using EquationAlignmentUnderTest = Defuddle.MathMlToLatex.EquationAlignment;

namespace Defuddle.Tests.EquationAlignment;

/// <summary>
/// Maps to <c>data/usecases/mathml-to-latex-convertion/converters/mtable/equation-alignment.test.ts</c>, <c>describe('EquationAlignment.matches')</c> in <c>mathml-to-latex@1.8.0</c>.
/// </summary>
public sealed class EquationAlignmentMatchesTests
{
    private static MathMlElement Element(
        string name,
        List<MathMlElement>? children = null,
        Dictionary<string, string>? attributes = null,
        string value = ""
    ) => new(name, value, children ?? [], attributes ?? []);

    private static MathMlElement Mo(string value) => Element("mo", [], [], value);

    private static MathMlElement Mn(string value) => Element("mn", [], [], value);

    private static MathMlElement Mtd(
        List<MathMlElement> children,
        Dictionary<string, string>? attributes = null
    ) => Element("mtd", children, attributes);

    private static MathMlElement Mtr(params MathMlElement[] cells) => Element("mtr", [.. cells]);

    private static MathMlElement Mtable(
        List<MathMlElement> rows,
        Dictionary<string, string>? attributes = null
    ) => Element("mtable", rows, attributes);

    private static Dictionary<string, string> ColumnAlign(string value) =>
        new() { ["columnalign"] = value };

    [Fact]
    public void MatchesATableDeclaringMixedRightLeftColumnalign()
    {
        var table = Mtable([Mtr(Mtd([Mn("1")]), Mtd([Mn("2")]))], ColumnAlign("right left"));
        Assert.True(EquationAlignmentUnderTest.Matches(table));
    }

    [Fact]
    public void MatchesWhenTheMixedColumnalignDeclarationLivesOnTheCells()
    {
        var table = Mtable([
            Mtr(Mtd([Mn("1")], ColumnAlign("right")), Mtd([Mn("2")], ColumnAlign("left"))),
        ]);
        Assert.True(EquationAlignmentUnderTest.Matches(table));
    }

    [Fact]
    public void RejectsASingleAlignmentColumnalignDeclaration()
    {
        var table = Mtable([Mtr(Mtd([Mn("1")]), Mtd([Mn("2")]))], ColumnAlign("center center"));
        Assert.False(EquationAlignmentUnderTest.Matches(table));
    }

    [Fact]
    public void RejectsATableWithoutColumnalignEvenWhenEveryRowStartsWithARelation()
    {
        // Cell content must never decide alignment: without columnalign the spec
        // default is centered columns, so this renders as a matrix.
        var table = Mtable([
            Mtr(Mtd([Mn("1")]), Mtd([Mo("="), Mn("2")])),
            Mtr(Mtd([Mn("3")]), Mtd([Mo("≤"), Mn("4")])),
        ]);
        Assert.False(EquationAlignmentUnderTest.Matches(table));
    }

    [Fact]
    public void RejectsATableWithNoColumnalignDeclarationAnywhere()
    {
        Assert.False(EquationAlignmentUnderTest.Matches(Mtable([Mtr(Mtd([Mn("1")]))])));
        Assert.False(EquationAlignmentUnderTest.Matches(Mtable([])));
    }
}
