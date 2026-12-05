// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

using Defuddle.MathMlToLatex;

namespace Defuddle.Tests.Mi;

/// <summary>
/// Maps to <c>data/usecases/mathml-to-latex-convertion/converters/mi/mi.test.ts</c>, <c>describe('MI')</c> in <c>mathml-to-latex@1.8.0</c>.
/// </summary>
public sealed class MITests
{
    private static MathMlElement Mi(string value, Dictionary<string, string>? attributes = null) =>
        new("mi", value, [], attributes ?? []);

    [Fact]
    public void ReturnsAPlainIdentifierUnchanged()
    {
        Assert.Equal("x", new MI(Mi("x")).Convert());
    }

    [Fact]
    public void WrapsTheValueInTheFontCommandOfTheMathvariant()
    {
        Assert.Equal(
            "\\mathbf{x}",
            new MI(Mi("x", new Dictionary<string, string> { ["mathvariant"] = "bold" })).Convert()
        );
    }

    [Fact]
    public void IgnoresAnUnknownMathvariant()
    {
        Assert.Equal(
            "x",
            new MI(
                Mi("x", new Dictionary<string, string> { ["mathvariant"] = "nonsense" })
            ).Convert()
        );
    }
}
