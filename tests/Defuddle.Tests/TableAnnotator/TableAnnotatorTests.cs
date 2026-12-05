// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

using Defuddle.MathMlToLatex;
using TableAnnotatorUnderTest = Defuddle.MathMlToLatex.TableAnnotator;

namespace Defuddle.Tests.TableAnnotator;

/// <summary>
/// Maps to <c>data/usecases/mathml-to-latex-convertion/table-annotator.test.ts</c>, <c>describe('TableAnnotator')</c> in <c>mathml-to-latex@1.8.0</c>.
/// </summary>
public sealed class TableAnnotatorTests
{
    private static MathMlElement Element(
        string name,
        List<MathMlElement>? children = null,
        string value = ""
    ) => new(name, value, children ?? []);

    private static MathMlElement Mtable(params MathMlElement[] children) =>
        Element("mtable", [.. children]);

    private static MathMlElement Mtr(params MathMlElement[] children) =>
        Element("mtr", [.. children]);

    private static MathMlElement Mtd(params MathMlElement[] children) =>
        Element("mtd", [.. children]);

    private static MathMlElement Math(params MathMlElement[] children) =>
        Element("math", [.. children]);

    private static string? Attr(MathMlElement element, string key) =>
        element.Attributes.TryGetValue(key, out var value) ? value : null;

    [Fact]
    public void FlagsATableWithNoWrappingPathAsABareTable()
    {
        var table = Mtable(Mtr(Mtd(Element("mn", [], "1"))));
        var root = Math(table);

        new TableAnnotatorUnderTest(root).Normalize();

        Assert.Equal("bareTable", Attr(table, "bareTable"));
        Assert.Null(Attr(table, "innerTable"));
    }

    [Fact]
    public void FlagsATableNestedInAnotherTableAsInnerAndOnlyTheOuterOneAsBare()
    {
        var inner = Mtable(Mtr(Mtd(Element("mn", [], "1"))));
        var outer = Mtable(Mtr(Mtd(inner)));
        var root = Math(outer);

        new TableAnnotatorUnderTest(root).Normalize();

        Assert.Equal("innerTable", Attr(inner, "innerTable"));
        Assert.Null(Attr(inner, "bareTable"));
        Assert.Equal("bareTable", Attr(outer, "bareTable"));
    }

    [Fact]
    public void DoesNotFlagATableWrappedByAnMfencedAncestor()
    {
        var table = Mtable(Mtr(Mtd(Element("mn", [], "1"))));
        var root = Math(Element("mfenced", [table]));

        new TableAnnotatorUnderTest(root).Normalize();

        Assert.Null(Attr(table, "bareTable"));
    }

    [Fact]
    public void DoesNotFlagTheTableOfALinearSystemRow()
    {
        var table = Mtable(Mtr(Mtd(Element("mi", [], "x"))));
        var root = Math(Element("mrow", [Element("mo", [], "{"), table]));

        new TableAnnotatorUnderTest(root).Normalize();

        Assert.Null(Attr(table, "bareTable"));
    }

    [Fact]
    public void FlagsARowWithNoMtableAncestorAsABareRow()
    {
        var orphanRow = Mtr(Mtd(Element("mi", [], "a")));
        var tableRow = Mtr(Mtd(Element("mi", [], "b")));
        var root = Math(Element("mrow", [orphanRow]), Mtable(tableRow));

        new TableAnnotatorUnderTest(root).Normalize();

        Assert.Equal("bareRow", Attr(orphanRow, "bareRow"));
        Assert.Null(Attr(tableRow, "bareRow"));
    }
}
