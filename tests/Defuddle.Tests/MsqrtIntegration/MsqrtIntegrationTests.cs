// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

namespace Defuddle.Tests.MsqrtIntegration;

/// <summary>
/// Maps to <c>data/usecases/mathml-to-latex-convertion/converters/msqrt.integration.test.ts</c>, <c>describe('msqrt (integration)')</c> in <c>mathml-to-latex@1.8.0</c>.
/// </summary>
public sealed class MsqrtIntegrationTests
{
    [Fact]
    public void ConvertsASingleChildIntoASqrtCommand()
    {
        Assert.Equal(
            "\\sqrt{2}",
            DefuddleMathMlToLatex.Convert(
                "\n<root>\n<math>\n  <msqrt>\n    <mn>2</mn>\n  </msqrt>\n</math>\n</root>\n"
            )
        );
    }

    [Fact]
    public void ConvertsMultipleChildrenIntoASqrtCommand()
    {
        Assert.Equal(
            "\\sqrt{2 + 2}",
            DefuddleMathMlToLatex.Convert(
                "\n<root>\n<math>\n  <msqrt>\n    <mn>2</mn>\n    <mo>+</mo>\n    <mn>2</mn>\n  </msqrt>\n</math>\n</root>\n"
            )
        );
    }

    [Fact]
    public void ConvertsASingleMrowChildIntoASqrtCommand()
    {
        Assert.Equal(
            "\\sqrt{2 + 2}",
            DefuddleMathMlToLatex.Convert(
                "\n<root>\n<math>\n  <msqrt>\n    <mrow>\n      <mn>2</mn>\n      <mo>+</mo>\n      <mn>2</mn>\n    </mrow>\n  </msqrt>\n</math>\n</root>\n"
            )
        );
    }

    [Fact]
    public void ConvertsNoContentIntoASqrtCommand()
    {
        Assert.Equal(
            "\\sqrt{}",
            DefuddleMathMlToLatex.Convert(
                "\n<root>\n<math>\n  <msqrt>\n  </msqrt>\n</math>\n</root>\n"
            )
        );
    }
}
