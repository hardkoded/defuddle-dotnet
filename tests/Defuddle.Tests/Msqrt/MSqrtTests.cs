// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

using Defuddle.MathMlToLatex;

namespace Defuddle.Tests.Msqrt;

/// <summary>
/// Maps to <c>data/usecases/mathml-to-latex-convertion/converters/msqrt.test.ts</c>, <c>describe('MSqrt')</c> in <c>mathml-to-latex@1.8.0</c>.
/// </summary>
public sealed class MSqrtTests
{
    private static MathMlElement Mn(string v) => new("mn", v);

    private static MathMlElement Msqrt(List<MathMlElement> children) => new("msqrt", "", children);

    [Fact]
    public void WrapsItsContentInASqrtCommand()
    {
        Assert.Equal("\\sqrt{2}", new MSqrt(Msqrt([Mn("2")])).Convert());
    }

    [Fact]
    public void ProducesAnEmptySqrtWhenThereIsNoContent()
    {
        Assert.Equal("\\sqrt{}", new MSqrt(Msqrt([])).Convert());
    }
}
