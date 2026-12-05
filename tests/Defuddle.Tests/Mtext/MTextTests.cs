// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

using Defuddle.MathMlToLatex;

namespace Defuddle.Tests.Mtext;

/// <summary>
/// Maps to <c>data/usecases/mathml-to-latex-convertion/converters/mtext/mtext.test.ts</c>, <c>describe('MText')</c> in <c>mathml-to-latex@1.8.0</c>.
/// </summary>
public sealed class MTextTests
{
    private static MathMlElement Mtext(
        string value,
        Dictionary<string, string>? attributes = null
    ) => new("mtext", value, [], attributes ?? []);

    [Fact]
    public void WrapsPlainTextInATextCommand()
    {
        Assert.Equal("\\text{hi}", new MText(Mtext("hi")).Convert());
    }

    [Fact]
    public void AppliesTheTextFontCommandOfTheMathvariant()
    {
        Assert.Equal(
            "\\textbf{hi}",
            new MText(
                Mtext("hi", new Dictionary<string, string> { ["mathvariant"] = "bold" })
            ).Convert()
        );
    }

    [Fact]
    public void DelegatesStandaloneSymbolsToTheMiConverter()
    {
        Assert.Equal("\\text{a}+\\text{b}", new MText(Mtext("a+b")).Convert());
    }
}
