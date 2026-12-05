// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

using Defuddle.MathMlToLatex;

namespace Defuddle.Tests.Msubsup;

/// <summary>
/// Maps to <c>data/usecases/mathml-to-latex-convertion/converters/msubsup.test.ts</c>, <c>describe('MSubsup')</c> in <c>mathml-to-latex@1.8.0</c>.
/// </summary>
public sealed class MSubsupTests
{
    private static MathMlElement Node(string name, string value) => new(name, value);

    private static MathMlElement Msubsup(params MathMlElement[] children) =>
        new("msubsup", string.Empty, [.. children]);

    [Fact]
    public void RendersBaseSubscriptAndSuperscript()
    {
        Assert.Equal(
            "x_{1}^{2}",
            new MSubsup(Msubsup(Node("mi", "x"), Node("mn", "1"), Node("mn", "2"))).Convert()
        );
    }

    [Fact]
    public void ThrowsWhenItDoesNotHaveExactlyThreeChildren()
    {
        Assert.Throws<InvalidNumberOfChildrenException>(() =>
            new MSubsup(Msubsup(Node("mi", "x"), Node("mn", "1"))).Convert()
        );
    }
}
