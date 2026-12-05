// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

using Defuddle.MathMlToLatex;
using MathConverterUnderTest = Defuddle.MathMlToLatex.MathConverter;

namespace Defuddle.Tests.MathConverter;

/// <summary>
/// Maps to <c>data/usecases/mathml-to-latex-convertion/converters/math.test.ts</c>, <c>describe('Math')</c> in <c>mathml-to-latex@1.8.0</c>.
/// </summary>
public sealed class MathTests
{
    private static MathMlElement Child(string name, string value) => new(name, value);

    private static MathMlElement Math(List<MathMlElement> children) => new("math", "", children);

    [Fact]
    public void JoinsItsChildrenWithSpaces()
    {
        Assert.Equal(
            "2 + 2",
            new MathConverterUnderTest(
                Math([Child("mn", "2"), Child("mo", "+"), Child("mn", "2")])
            ).Convert()
        );
    }

    [Fact]
    public void NormalizesWhitespaceInTheResult()
    {
        Assert.Equal("1", new MathConverterUnderTest(Math([Child("mn", "1")])).Convert());
    }
}
