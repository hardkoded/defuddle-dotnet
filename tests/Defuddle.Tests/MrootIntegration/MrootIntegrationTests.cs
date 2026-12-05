// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

namespace Defuddle.Tests.MrootIntegration;

/// <summary>
/// Maps to <c>data/usecases/mathml-to-latex-convertion/converters/mroot.integration.test.ts</c>, <c>describe('mroot (integration)')</c> in <c>mathml-to-latex@1.8.0</c>.
/// </summary>
public sealed class MrootIntegrationTests
{
    [Fact]
    public void ConvertsToASqrtCommandWithARootIndex()
    {
        Assert.Equal(
            "\\sqrt[3]{x + 2}",
            DefuddleMathMlToLatex.Convert(
                "\n<root>\n<math>\n  <mroot>\n    <mrow>\n      <mi>x</mi>\n      <mo>+</mo>\n      <mi>2</mi>\n    </mrow>\n    <mn>3</mn>\n  </mroot>\n</math>\n</root>\n"
            )
        );
    }

    [Fact]
    public void ThrowsWhenItDoesNotHaveExactlyTwoChildren()
    {
        var ex = Assert.Throws<Defuddle.MathMlToLatex.InvalidNumberOfChildrenException>(() =>
            DefuddleMathMlToLatex.Convert(
                "\n<root>\n<math>\n  <mroot>\n    <mrow>\n      <mi>x</mi>\n      <mo>+</mo>\n      <mi>2</mi>\n    </mrow>\n    <mn>3</mn>\n    <mn>2</mn>\n  </mroot>\n</math>\n</root>\n"
            )
        );
        Assert.Equal("mroot tag must have exactly 2 children. It's actually 3", ex.Message);
    }
}
