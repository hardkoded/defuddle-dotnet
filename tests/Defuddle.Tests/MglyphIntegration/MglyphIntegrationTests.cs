// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

namespace Defuddle.Tests.MglyphIntegration;

/// <summary>
/// Maps to <c>data/usecases/mathml-to-latex-convertion/converters/mglyph.integration.test.ts</c>, <c>describe('mglyph (integration)')</c> in <c>mathml-to-latex@1.8.0</c>.
/// </summary>
public sealed class MglyphIntegrationTests
{
    [Fact]
    public void IgnoresIt()
    {
        Assert.Equal(
            "",
            DefuddleMathMlToLatex.Convert(
                "\n<root>\n<math>\n  <mi><mglyph src=\"my-glyph.png\" alt=\"my glyph\"/></mi>\n</math>\n</root>\n"
            )
        );
    }
}
