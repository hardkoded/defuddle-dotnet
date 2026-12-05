// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

namespace Defuddle.Tests.MoverIntegration;

/// <summary>
/// Maps to <c>data/usecases/mathml-to-latex-convertion/converters/generic-under-over/mover.integration.test.ts</c>, <c>describe('mover (integration)')</c> in <c>mathml-to-latex@1.8.0</c>.
/// </summary>
public sealed class MoverIntegrationTests
{
    [Fact]
    public void WrapItContentInsideOverbraceCommand()
    {
        Assert.Equal(
            "\\overbrace{x + y + z}",
            DefuddleMathMlToLatex.Convert(
                "\n<root>\n<math>\n  <mover accent=\"true\">\n    <mrow>\n      <mi> x </mi>\n      <mo> + </mo>\n      <mi> y </mi>\n      <mo> + </mo>\n      <mi> z </mi>\n    </mrow>\n    <mo>\u23de</mo>\n  </mover>\n</math>\n</root>\n"
            )
        );
    }

    [Fact]
    public void WrapItContentInsideHatCommand()
    {
        Assert.Equal(
            "\\hat{x + y + z}",
            DefuddleMathMlToLatex.Convert(
                "\n<root>\n<math>\n  <mover accent=\"true\">\n    <mrow>\n      <mi> x </mi>\n      <mo> + </mo>\n      <mi> y </mi>\n      <mo> + </mo>\n      <mi> z </mi>\n    </mrow>\n    <mo>^</mo>\n  </mover>\n</math>\n</root>\n"
            )
        );
        Assert.Equal(
            "\\hat{x + y + z}",
            DefuddleMathMlToLatex.Convert(
                "\n<root>\n<math>\n  <mover accent=\"true\">\n    <mrow>\n      <mi> x </mi>\n      <mo> + </mo>\n      <mi> y </mi>\n      <mo> + </mo>\n      <mi> z </mi>\n    </mrow>\n    <mo>&#x2C6;</mo>\n  </mover>\n</math>\n</root>\n"
            )
        );
    }

    [Fact]
    public void WrapItContentInsideOversetMakingGenericCharOnTop()
    {
        Assert.Equal(
            "\\overset{a + b}{x + y + z}",
            DefuddleMathMlToLatex.Convert(
                "\n<root>\n<math>\n  <mover accent=\"true\">\n    <mrow>\n      <mi> x </mi>\n      <mo> + </mo>\n      <mi> y </mi>\n      <mo> + </mo>\n      <mi> z </mi>\n    </mrow>\n    <mrow>\n      <mi> a </mi>\n      <mo> + </mo>\n      <mi> b </mi>\n    </mrow>\n  </mover>\n</math>\n</root>\n"
            )
        );
    }

    [Fact]
    public void ThrowsInvalidNumberOfChildrenError()
    {
        var ex = Assert.Throws<Defuddle.MathMlToLatex.InvalidNumberOfChildrenException>(() =>
            DefuddleMathMlToLatex.Convert(
                "\n<root>\n<math>\n  <mover accent=\"true\">\n    <mrow>\n      <mi> x </mi>\n      <mo> + </mo>\n      <mi> y </mi>\n      <mo> + </mo>\n      <mi> z </mi>\n    </mrow>\n    <mo> + </mo>\n    <mi> z </mi>\n  </mover>\n</math>\n</root>\n"
            )
        );
        Assert.Equal("mover tag must have exactly 2 children. It's actually 3", ex.Message);
    }
}
