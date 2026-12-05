// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

using Defuddle.MathMlToLatex;
using LinearSystemPatternUnderTest = Defuddle.MathMlToLatex.LinearSystemPattern;

namespace Defuddle.Tests.LinearSystemPattern;

/// <summary>
/// Maps to <c>data/usecases/mathml-to-latex-convertion/converters/mrow/linear-system-pattern.test.ts</c>, <c>describe('LinearSystemPattern.matches')</c> in <c>mathml-to-latex@1.8.0</c>.
/// </summary>
public sealed class LinearSystemPatternMatchesTests
{
    private static MathMlElement Element(
        string name,
        string value = "",
        List<MathMlElement>? children = null
    ) => new(name, value, children ?? []);

    private static MathMlElement OpeningBrace() => Element("mo", "{");

    private static MathMlElement EmptyMo() => Element("mo", "");

    private static MathMlElement Mtable() => Element("mtable");

    private static MathMlElement Mrow(params MathMlElement[] children) =>
        Element("mrow", "", [.. children]);

    [Fact]
    public void MatchesThe3ChildShapeBraceTableAndEmptyClosingOperator()
    {
        Assert.True(
            LinearSystemPatternUnderTest.Matches(Mrow(OpeningBrace(), Mtable(), EmptyMo()))
        );
    }

    [Fact]
    public void MatchesThe2ChildMathJaxShapeBraceAndTableWithoutClosingOperator()
    {
        Assert.True(LinearSystemPatternUnderTest.Matches(Mrow(OpeningBrace(), Mtable())));
    }

    [Fact]
    public void MatchesWhenTheBraceValueCarriesSurroundingWhitespace()
    {
        Assert.True(
            LinearSystemPatternUnderTest.Matches(
                Mrow(Element("mo", " { "), Mtable(), Element("mo", "  "))
            )
        );
    }

    [Fact]
    public void RejectsElementsOtherThanMrow()
    {
        Assert.False(
            LinearSystemPatternUnderTest.Matches(Element("mfenced", "", [OpeningBrace(), Mtable()]))
        );
    }

    [Fact]
    public void RejectsARowWhoseFirstChildIsNotAnOpeningBrace()
    {
        Assert.False(LinearSystemPatternUnderTest.Matches(Mrow(Element("mo", "("), Mtable())));
        Assert.False(LinearSystemPatternUnderTest.Matches(Mrow(Element("mi", "{"), Mtable())));
    }

    [Fact]
    public void RejectsARowWhoseSecondChildIsNotATable()
    {
        Assert.False(
            LinearSystemPatternUnderTest.Matches(Mrow(OpeningBrace(), Element("mi", "x")))
        );
    }

    [Fact]
    public void RejectsARowWhoseThirdChildIsANonEmptyOperator()
    {
        Assert.False(
            LinearSystemPatternUnderTest.Matches(Mrow(OpeningBrace(), Mtable(), Element("mo", "}")))
        );
    }

    [Fact]
    public void RejectsARowWhoseThirdChildIsNotAnOperator()
    {
        Assert.False(
            LinearSystemPatternUnderTest.Matches(Mrow(OpeningBrace(), Mtable(), Element("mi", "")))
        );
    }

    [Fact]
    public void RejectsRowsWithTooFewOrTooManyChildren()
    {
        Assert.False(LinearSystemPatternUnderTest.Matches(Mrow(OpeningBrace())));
        Assert.False(
            LinearSystemPatternUnderTest.Matches(
                Mrow(OpeningBrace(), Mtable(), EmptyMo(), Element("mi", "x"))
            )
        );
    }
}
