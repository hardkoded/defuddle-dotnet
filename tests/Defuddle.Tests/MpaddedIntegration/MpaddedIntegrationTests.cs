// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

namespace Defuddle.Tests.MpaddedIntegration;

/// <summary>
/// Maps to <c>data/usecases/mathml-to-latex-convertion/converters/mpadded.integration.test.ts</c>, <c>describe('mpadded (integration)')</c> in <c>mathml-to-latex@1.8.0</c>.
/// </summary>
public sealed class MpaddedIntegrationTests
{
    [Fact]
    public void JustWrapsItsContent()
    {
        Assert.Equal(
            "2 + 2",
            DefuddleMathMlToLatex.Convert(
                "\n<root>\n<math>\n  <mpadded>\n    <mn>2</mn>\n    <mo>+</mo>\n    <mn>2</mn>\n  </mpadded>\n</math>\n</root>\n"
            )
        );
    }
}
