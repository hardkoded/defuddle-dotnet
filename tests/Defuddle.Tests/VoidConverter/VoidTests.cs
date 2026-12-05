// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

using Defuddle.MathMlToLatex;
using VoidConverterUnderTest = Defuddle.MathMlToLatex.VoidConverter;

namespace Defuddle.Tests.VoidConverter;

/// <summary>
/// Maps to <c>data/usecases/mathml-to-latex-convertion/converters/void.test.ts</c>, <c>describe('Void')</c> in <c>mathml-to-latex@1.8.0</c>.
/// </summary>
public sealed class VoidTests
{
    [Fact]
    public void AlwaysConvertsToAnEmptyString()
    {
        var element = new MathMlElement("void");
        Assert.Equal("", new VoidConverterUnderTest(element).Convert());
    }
}
