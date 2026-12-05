// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

namespace Defuddle.Tests.MactionIntegration;

/// <summary>
/// Maps to <c>data/usecases/mathml-to-latex-convertion/converters/maction.integration.test.ts</c>, <c>describe('maction (integration)')</c> in <c>mathml-to-latex@1.8.0</c>.
/// </summary>
public sealed class MactionIntegrationTests
{
    [Fact]
    public void ConvertsMactionJustJoiningItsContentSeparatingThemBy()
    {
        Assert.Equal(
            "a + 2 \\Longrightarrow b - 3",
            DefuddleMathMlToLatex.Convert(
                "\n<root>\n<math>\n  <maction>\n    <mrow>\n      <mi>a</mi>\n      <mo>+</mo>\n      <mi>2</mi>\n    </mrow>\n    <mrow>\n      <mi>b</mi>\n      <mo>-</mo>\n      <mi>3</mi>\n    </mrow>\n  </maction>\n</math>\n</root>\n"
            )
        );
        Assert.Equal(
            "a + 2 \\Longrightarrow b - 3 \\Longrightarrow a + b",
            DefuddleMathMlToLatex.Convert(
                "\n<root>\n<math>\n  <maction>\n    <mrow>\n      <mi>a</mi>\n      <mo>+</mo>\n      <mi>2</mi>\n    </mrow>\n    <mrow>\n      <mi>b</mi>\n      <mo>-</mo>\n      <mi>3</mi>\n    </mrow>\n    <mrow>\n      <mi>a</mi>\n      <mo>+</mo>\n      <mi>b</mi>\n    </mrow>\n  </maction>\n</math>\n</root>\n"
            )
        );
        Assert.Equal(
            "a + 2 \\Longrightarrow b - 3 \\Longrightarrow a + b",
            DefuddleMathMlToLatex.Convert(
                "\n<root>\n<math>\n  <maction actiontype=\"toggle\">\n    <mrow>\n      <mi>a</mi>\n      <mo>+</mo>\n      <mi>2</mi>\n    </mrow>\n    <mrow>\n      <mi>b</mi>\n      <mo>-</mo>\n      <mi>3</mi>\n    </mrow>\n    <mrow>\n      <mi>a</mi>\n      <mo>+</mo>\n      <mi>b</mi>\n    </mrow>\n  </maction>\n</math>\n</root>\n"
            )
        );
    }

    [Fact]
    public void ConvertsMactionJustTakingTheFirstChild()
    {
        Assert.Equal(
            "a + 2",
            DefuddleMathMlToLatex.Convert(
                "\n<root>\n<math>\n  <maction actiontype=\"statusline\">\n    <mrow>\n      <mi>a</mi>\n      <mo>+</mo>\n      <mi>2</mi>\n    </mrow>\n    <mrow>\n      <mi>b</mi>\n      <mo>-</mo>\n      <mi>3</mi>\n    </mrow>\n    <mrow>\n      <mi>a</mi>\n      <mo>+</mo>\n      <mi>b</mi>\n    </mrow>\n  </maction>\n</math>\n</root>\n"
            )
        );
        Assert.Equal(
            "a + 2",
            DefuddleMathMlToLatex.Convert(
                "\n<root>\n<math>\n  <maction actiontype=\"tooltip\">\n    <mrow>\n      <mi>a</mi>\n      <mo>+</mo>\n      <mi>2</mi>\n    </mrow>\n    <mrow>\n      <mi>b</mi>\n      <mo>-</mo>\n      <mi>3</mi>\n    </mrow>\n    <mrow>\n      <mi>a</mi>\n      <mo>+</mo>\n      <mi>b</mi>\n    </mrow>\n  </maction>\n</math>\n</root>\n"
            )
        );
    }
}
