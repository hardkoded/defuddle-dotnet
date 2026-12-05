// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

using Defuddle.MathMlToLatex;

namespace Defuddle.Tests.Mmultiscripts;

/// <summary>
/// Maps to <c>data/usecases/mathml-to-latex-convertion/converters/mmultiscripts.test.ts</c>, <c>describe('MMultiscripts')</c> in <c>mathml-to-latex@1.8.0</c>.
/// </summary>
public sealed class MMultiscriptsTests
{
    private static MathMlElement Node(string name, string value) => new(name, value);

    private static MathMlElement Mmultiscripts(params MathMlElement[] children) =>
        new("mmultiscripts", string.Empty, [.. children]);

    [Fact]
    public void RendersTheBaseWithTrailingSubSuperscripts()
    {
        Assert.Equal(
            "x_{1}^{2}",
            new MMultiscripts(
                Mmultiscripts(Node("mi", "x"), Node("mn", "1"), Node("mn", "2"))
            ).Convert()
        );
    }

    [Fact]
    public void RendersALoneSubscriptWhenTheSuperscriptOfAPairIsMissing()
    {
        Assert.Equal(
            "x_{1}",
            new MMultiscripts(Mmultiscripts(Node("mi", "x"), Node("mn", "1"))).Convert()
        );
    }

    [Fact]
    public void OmitsNonePlaceholdersInsteadOfEmittingEmptyScripts()
    {
        Assert.Equal(
            "x^{2}",
            new MMultiscripts(
                Mmultiscripts(Node("mi", "x"), Node("none", ""), Node("mn", "2"))
            ).Convert()
        );
    }

    [Fact]
    public void ReturnsTheBaseAloneWhenThereAreNoScripts()
    {
        Assert.Equal("x", new MMultiscripts(Mmultiscripts(Node("mi", "x"))).Convert());
    }

    [Fact]
    public void ThrowsWhenTheBaseIsMissing()
    {
        Assert.Throws<InvalidNumberOfChildrenException>(() =>
            new MMultiscripts(Mmultiscripts()).Convert()
        );
    }
}
