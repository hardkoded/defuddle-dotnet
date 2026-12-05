// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

namespace Defuddle.Tests.MphantomIntegration;

/// <summary>
/// Maps to <c>data/usecases/mathml-to-latex-convertion/converters/mphantom.integration.test.ts</c>, <c>describe('mphantom (integration)')</c> in <c>mathml-to-latex@1.8.0</c>.
/// </summary>
public sealed class MphantomIntegrationTests
{
    [Fact]
    public void ReplacesEveryCharacterInsideTagByNormalizedEmptySpace()
    {
        Assert.Equal(
            "x + z",
            DefuddleMathMlToLatex.Convert(
                "\n<root>\n<math>\n  <mrow>\n    <mi> x </mi>\n    <mo> + </mo>\n    <mphantom>\n      <mi> y </mi>\n      <mo> + </mo>\n    </mphantom>\n    <mi> z </mi>\n  </mrow>\n</math>\n</root>\n"
            )
        );
    }
}
