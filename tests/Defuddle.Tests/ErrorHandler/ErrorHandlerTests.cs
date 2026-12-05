// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

using Defuddle.MathMlToLatex;

namespace Defuddle.Tests.ErrorHandler;

/// <summary>
/// Covers <c>ErrorHandler</c> of <c>mathml-to-latex@1.8.0</c>. Upstream's <c>error-handler.test.ts</c> was not readable
/// from this repository's references, so these cases follow the behavior of the published source and are not a port of its
/// <c>it</c> blocks.
/// </summary>
public sealed class ErrorHandlerTests
{
    [Fact]
    public void FixErrorReturnsXmlUnchangedForOtherErrors()
    {
        var sut = new Defuddle.MathMlToLatex.ErrorHandler();
        const string Xml = "<math><mi>a</mi></math>";

        Assert.Equal(Xml, sut.FixError(Xml, "unclosed tag"));
        Assert.False(sut.IsThereAnyErrors());
    }

    [Fact]
    public void FixErrorRemovesNamedAttributeWithoutValue()
    {
        var sut = new Defuddle.MathMlToLatex.ErrorHandler();

        var result = sut.FixError(
            "<mfenced open='{' close=><mi>a</mi></mfenced>",
            "attribute \"close\" missed value"
        );

        Assert.Equal("<mfenced open='{' ><mi>a</mi></mfenced>", result);
        Assert.True(sut.IsThereAnyErrors());
    }

    [Fact]
    public void FixErrorRemovesGenericAttributeWithoutValue()
    {
        var sut = new Defuddle.MathMlToLatex.ErrorHandler();

        var result = sut.FixError(
            "<mfenced open='{' close= ><mi>a</mi></mfenced>",
            "AttValue: ' or \" expected"
        );

        Assert.Equal("<mfenced open='{'  ><mi>a</mi></mfenced>", result);
    }

    [Fact]
    public void CleanErrorsForgetsRecordedErrors()
    {
        var sut = new Defuddle.MathMlToLatex.ErrorHandler();
        sut.FixError("<mo a=>", "attribute value missed");

        sut.CleanErrors();

        Assert.False(sut.IsThereAnyErrors());
    }
}
