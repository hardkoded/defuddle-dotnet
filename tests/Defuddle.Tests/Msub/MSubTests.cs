// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

using Defuddle.MathMlToLatex;

namespace Defuddle.Tests.Msub;

/// <summary>
/// Maps to <c>data/usecases/mathml-to-latex-convertion/converters/msub.test.ts</c>, <c>describe('MSub')</c> in <c>mathml-to-latex@1.8.0</c>.
/// </summary>
public sealed class MSubTests
{
    private static MathMlElement Node(string name, string value) => new(name, value);

    private static MathMlElement Msub(params MathMlElement[] children) =>
        new("msub", string.Empty, [.. children]);

    [Fact]
    public void RendersBaseAndSubscript()
    {
        Assert.Equal("x_{2}", new MSub(Msub(Node("mi", "x"), Node("mn", "2"))).Convert());
    }

    [Fact]
    public void ThrowsWhenItDoesNotHaveExactlyTwoChildren()
    {
        Assert.Throws<InvalidNumberOfChildrenException>(() =>
            new MSub(Msub(Node("mi", "x"))).Convert()
        );
    }
}
