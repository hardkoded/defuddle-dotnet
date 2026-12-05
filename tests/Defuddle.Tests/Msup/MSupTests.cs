// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

using Defuddle.MathMlToLatex;

namespace Defuddle.Tests.Msup;

/// <summary>
/// Maps to <c>data/usecases/mathml-to-latex-convertion/converters/msup.test.ts</c>, <c>describe('MSup')</c> in <c>mathml-to-latex@1.8.0</c>.
/// </summary>
public sealed class MSupTests
{
    private static MathMlElement Node(string name, string value) => new(name, value);

    private static MathMlElement Msup(params MathMlElement[] children) =>
        new("msup", string.Empty, [.. children]);

    [Fact]
    public void RendersBaseAndSuperscript()
    {
        Assert.Equal("x^{2}", new MSup(Msup(Node("mi", "x"), Node("mn", "2"))).Convert());
    }

    [Fact]
    public void ThrowsWhenItDoesNotHaveExactlyTwoChildren()
    {
        Assert.Throws<InvalidNumberOfChildrenException>(() =>
            new MSup(Msup(Node("mi", "x"))).Convert()
        );
    }
}
