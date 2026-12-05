// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

namespace Defuddle.Tests.MunderoverIntegration;

/// <summary>
/// Maps to <c>data/usecases/mathml-to-latex-convertion/converters/munderover.integration.test.ts</c>, <c>describe('munderover (integration)')</c> in <c>mathml-to-latex@1.8.0</c>.
/// </summary>
public sealed class MunderoverIntegrationTests
{
    [Fact]
    public void HandlesItAsItWereASubsupTag()
    {
        Assert.Equal(
            "\\int_{0}^{1}",
            DefuddleMathMlToLatex.Convert(
                "\n<root>\n<math>\n  <munderover>\n    <mo> &#x222B;</mo>\n    <mn> 0 </mn>\n    <mn> 1 </mn>\n  </munderover>\n</math>\n</root>\n"
            )
        );
    }

    [Fact]
    public void HandlesItAsItWereASubsupTagAndConvertSpecialOperator()
    {
        Assert.Equal(
            "\\int_{0}^{\\infty}",
            DefuddleMathMlToLatex.Convert(
                "\n<root>\n<math>\n  <munderover>\n    <mo> &#x222B;</mo>\n    <mn> 0 </mn>\n    <mi> &#x221E; </mi>\n  </munderover>\n</math>\n</root>\n"
            )
        );
    }

    [Fact]
    public void ThrowsInvalidNumberOfChildErrors()
    {
        var ex = Assert.Throws<Defuddle.MathMlToLatex.InvalidNumberOfChildrenException>(() =>
            DefuddleMathMlToLatex.Convert(
                "\n<root>\n<math>\n  <munderover>\n    <mo> &#x222B;</mo>\n    <mn> 0 </mn>\n    <mi> &#x221E; </mi>\n    <mi> 1 </mi>\n  </munderover>\n</math>\n</root>\n"
            )
        );
        Assert.Equal("munderover tag must have exactly 3 children. It's actually 4", ex.Message);
    }
}
