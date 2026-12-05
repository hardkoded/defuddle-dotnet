// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

namespace Defuddle.Tests.MspaceIntegration;

/// <summary>
/// Maps to <c>data/usecases/mathml-to-latex-convertion/converters/mspace.integration.test.ts</c>, <c>describe('mspace (integration)')</c> in <c>mathml-to-latex@1.8.0</c>.
/// </summary>
public sealed class MspaceIntegrationTests
{
    [Fact]
    public void ShouldConvertMspaceWithLinebreakNewlineToLaTeXLineBreak()
    {
        Assert.Equal(
            "\\frac{1}{2} \\\\ \\sqrt{10}",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\">\n      <mfrac><mn>1</mn><mn>2</mn></mfrac>\n      <mspace linebreak=\"newline\"/>\n      <msqrt><mn>10</mn></msqrt>\n    </math>"
            )
        );
    }

    [Fact]
    public void ShouldConvertMspaceWithoutLinebreakAttributeToRegularSpace()
    {
        Assert.Equal(
            "a b",
            DefuddleMathMlToLatex.Convert(
                "<math xmlns=\"http://www.w3.org/1998/Math/MathML\">\n      <mi>a</mi>\n      <mspace/>\n      <mi>b</mi>\n    </math>"
            )
        );
    }
}
