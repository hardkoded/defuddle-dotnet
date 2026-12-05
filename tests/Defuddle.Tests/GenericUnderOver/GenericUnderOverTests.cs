// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

using Defuddle.MathMlToLatex;
using GenericUnderOverConverter = Defuddle.MathMlToLatex.GenericUnderOver;

namespace Defuddle.Tests.GenericUnderOver;

/// <summary>
/// Maps to <c>data/usecases/mathml-to-latex-convertion/converters/generic-under-over/generic-under-over.test.ts</c>, <c>describe('GenericUnderOver')</c> in <c>mathml-to-latex@1.8.0</c>.
/// </summary>
public sealed class GenericUnderOverTests
{
    private static MathMlElement Node(string name, string value) => new(name, value);

    private static MathMlElement Wrap(string name, params MathMlElement[] children) =>
        new(name, string.Empty, [.. children]);

    [Fact]
    public void UsesOversetForMover()
    {
        Assert.Equal(
            "\\overset{+}{x}",
            new GenericUnderOverConverter(Wrap("mover", Node("mi", "x"), Node("mo", "+"))).Convert()
        );
    }

    [Fact]
    public void UsesUndersetForMunder()
    {
        Assert.Equal(
            "\\underset{+}{x}",
            new GenericUnderOverConverter(
                Wrap("munder", Node("mi", "x"), Node("mo", "+"))
            ).Convert()
        );
    }

    [Fact]
    public void ThrowsWhenItDoesNotHaveExactlyTwoChildren()
    {
        Assert.Throws<InvalidNumberOfChildrenException>(() =>
            new GenericUnderOverConverter(Wrap("mover", Node("mi", "x"))).Convert()
        );
    }
}
