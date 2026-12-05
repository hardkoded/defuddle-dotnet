// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

using Defuddle.MathMlToLatex;

namespace Defuddle.Tests.Mroot;

/// <summary>
/// Maps to <c>data/usecases/mathml-to-latex-convertion/converters/mroot.test.ts</c>, <c>describe('MRoot')</c> in <c>mathml-to-latex@1.8.0</c>.
/// </summary>
public sealed class MRootTests
{
    private static MathMlElement Node(string name, string value) => new(name, value);

    private static MathMlElement Mroot(List<MathMlElement> children) => new("mroot", "", children);

    [Fact]
    public void WrapsTheRadicandAndUsesTheIndexAsTheRoot()
    {
        Assert.Equal(
            "\\sqrt[3]{x}",
            new MRoot(Mroot([Node("mi", "x"), Node("mn", "3")])).Convert()
        );
    }

    [Fact]
    public void ThrowsWhenItDoesNotHaveExactlyTwoChildren()
    {
        Assert.Throws<InvalidNumberOfChildrenException>(() =>
            new MRoot(Mroot([Node("mi", "x")])).Convert()
        );
    }
}
