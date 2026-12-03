// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

namespace Defuddle.Tests.MathVariants;

/// <summary>Maps to <c>describe('math rules core/full parity')</c> in <c>tests/math-variants.test.ts</c>.</summary>
public sealed class MathRulesCoreFullParityTests
{
    [Theory]
    [InlineData(MathVariantsHelpers.DataMathml)]
    [InlineData(MathVariantsHelpers.MathWithoutAnnotation)]
    [InlineData(MathVariantsHelpers.BlockAlttext)]
    [InlineData(MathVariantsHelpers.Katex)]
    public void ProducesIdenticalOutput(string html)
    {
        var core = MathVariantsHelpers.Transform("core", html);
        var full = MathVariantsHelpers.Transform("full", html);

        Assert.Equal(core.Result.OuterHtml, full.Result.OuterHtml);
        Assert.Equal(core.Parent.OuterHtml, full.Parent.OuterHtml);
    }
}
