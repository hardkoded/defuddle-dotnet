// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

using Defuddle.MathMlToLatex;
using GenericSpacingWrapperUnderTest = Defuddle.MathMlToLatex.GenericSpacingWrapper;

namespace Defuddle.Tests.GenericSpacingWrapper;

/// <summary>
/// Maps to <c>data/usecases/mathml-to-latex-convertion/converters/generic-spacing-wrapper.test.ts</c>, <c>describe('GenericSpacingWrapper')</c> in <c>mathml-to-latex@1.8.0</c>.
/// </summary>
public sealed class GenericSpacingWrapperTests
{
    private static MathMlElement Node(string name, string value) => new(name, value);

    [Fact]
    public void JoinsItsChildrenWithSpaces()
    {
        var element = new MathMlElement(
            "mpadded",
            "",
            [Node("mn", "2"), Node("mo", "+"), Node("mn", "2")]
        );
        Assert.Equal("2 + 2", new GenericSpacingWrapperUnderTest(element).Convert());
    }
}
