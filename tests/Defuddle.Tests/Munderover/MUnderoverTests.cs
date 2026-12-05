// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

using Defuddle.MathMlToLatex;

namespace Defuddle.Tests.Munderover;

/// <summary>
/// Maps to <c>data/usecases/mathml-to-latex-convertion/converters/munderover.test.ts</c>, <c>describe('MUnderover')</c> in <c>mathml-to-latex@1.8.0</c>.
/// </summary>
public sealed class MUnderoverTests
{
    private static MathMlElement Node(string name, string value) => new(name, value);

    private static MathMlElement Munderover(params MathMlElement[] children) =>
        new("munderover", string.Empty, [.. children]);

    [Fact]
    public void RendersBaseWithAnUnderAndAnOverScript()
    {
        Assert.Equal(
            "x_{1}^{2}",
            new MUnderover(Munderover(Node("mi", "x"), Node("mn", "1"), Node("mn", "2"))).Convert()
        );
    }

    [Fact]
    public void ThrowsWhenItDoesNotHaveExactlyThreeChildren()
    {
        Assert.Throws<InvalidNumberOfChildrenException>(() =>
            new MUnderover(Munderover(Node("mi", "x"), Node("mn", "1"))).Convert()
        );
    }
}
