// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

namespace Defuddle.Tests.MerrorIntegration;

/// <summary>
/// Maps to <c>data/usecases/mathml-to-latex-convertion/converters/merror.integration.test.ts</c>, <c>describe('merror (integration)')</c> in <c>mathml-to-latex@1.8.0</c>.
/// </summary>
public sealed class MerrorIntegrationTests
{
    [Fact]
    public void ConvertsMerrorPlacingItsContentInsideColorRed()
    {
        Assert.Equal(
            "\\color{red}{2 + 2}",
            DefuddleMathMlToLatex.Convert(
                "\n<root>\n<math>\n  <merror>\n    <mi>2</mi>\n    <mo>+</mo>\n    <mi>2</mi>\n  </merror>\n</math>\n</root>\n"
            )
        );
    }
}
