// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

using Defuddle.MathMlToLatex;

namespace Defuddle.Tests.Mfrac;

/// <summary>
/// Maps to <c>data/usecases/mathml-to-latex-convertion/converters/mfrac/mfrac.test.ts</c>, <c>describe('MFrac')</c> in <c>mathml-to-latex@1.8.0</c>.
/// </summary>
public sealed class MFracTests
{
    private static MathMlElement Mn(string value) => new("mn", value);

    private static MathMlElement Mfrac(
        List<MathMlElement> children,
        Dictionary<string, string>? attributes = null
    ) => new("mfrac", "", children, attributes ?? []);

    [Fact]
    public void FormatsItsTwoChildrenAsAFraction()
    {
        Assert.Equal("\\frac{1}{2}", new MFrac(Mfrac([Mn("1"), Mn("2")])).Convert());
    }

    [Fact]
    public void UsesTheInlineSlashFormWhenBevelled()
    {
        Assert.Equal(
            "1/2",
            new MFrac(
                Mfrac([Mn("1"), Mn("2")], new Dictionary<string, string> { ["bevelled"] = "true" })
            ).Convert()
        );
    }

    [Fact]
    public void KeepsFracWhenLinethicknessMapsToTheDefaultBar()
    {
        Assert.Equal(
            "\\frac{1}{2}",
            new MFrac(
                Mfrac(
                    [Mn("1"), Mn("2")],
                    new Dictionary<string, string> { ["linethickness"] = "medium" }
                )
            ).Convert()
        );
    }

    [Fact]
    public void OmitsTheBarWithGenfracWhenLinethicknessIsZero()
    {
        Assert.Equal(
            "\\genfrac{}{}{0pt}{}{n}{k}",
            new MFrac(
                Mfrac(
                    [Mn("n"), Mn("k")],
                    new Dictionary<string, string> { ["linethickness"] = "0pt" }
                )
            ).Convert()
        );
    }

    [Fact]
    public void KeepsTheBarThicknessWithGenfracWhenLinethicknessIsNonDefault()
    {
        Assert.Equal(
            "\\genfrac{}{}{2pt}{}{1}{2}",
            new MFrac(
                Mfrac(
                    [Mn("1"), Mn("2")],
                    new Dictionary<string, string> { ["linethickness"] = "2pt" }
                )
            ).Convert()
        );
    }

    [Fact]
    public void ThrowsWhenItDoesNotHaveExactlyTwoChildren()
    {
        var exception = Assert.Throws<InvalidNumberOfChildrenException>(() =>
            new MFrac(Mfrac([Mn("1"), Mn("2"), Mn("3")])).Convert()
        );
        Assert.Equal(
            new InvalidNumberOfChildrenException("mfrac", 2, 3).Message,
            exception.Message
        );
    }
}
