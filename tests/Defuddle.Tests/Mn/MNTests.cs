// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

using Defuddle.MathMlToLatex;

namespace Defuddle.Tests.Mn;

/// <summary>
/// Maps to <c>data/usecases/mathml-to-latex-convertion/converters/mn.test.ts</c>, <c>describe('MN')</c> in <c>mathml-to-latex@1.8.0</c>.
/// </summary>
public sealed class MNTests
{
    private static MathMlElement Mn(string value) => new("mn", value, [], []);

    [Fact]
    public void ReturnsAPlainNumberAsIs()
    {
        Assert.Equal("42", new MN(Mn("42")).Convert());
    }

    [Fact]
    public void TrimsSurroundingWhitespace()
    {
        Assert.Equal("7", new MN(Mn("  7  ")).Convert());
    }
}
