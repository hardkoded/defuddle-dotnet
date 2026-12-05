// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

using Defuddle.MathMlToLatex;
using AdapterUnderTest = Defuddle.MathMlToLatex.MathMlElementToLatexConverterAdapter;

namespace Defuddle.Tests.MathMlElementToLatexConverterAdapter;

/// <summary>
/// Maps to <c>data/usecases/mathml-to-latex-convertion/mathml-element-to-latex-converter-adapter.test.ts</c>, <c>describe('MathMLElementToLatexConverterAdapter')</c> in <c>mathml-to-latex@1.8.0</c>.
/// </summary>
public sealed class MathMlElementToLatexConverterAdapterTests
{
    public static TheoryData<string, Type> MapsToItsConverterData =>
        new()
        {
            { "math", typeof(Defuddle.MathMlToLatex.MathConverter) },
            { "mfrac", typeof(MFrac) },
            { "mi", typeof(MI) },
            { "mtable", typeof(MTable) },
            { "mover", typeof(Defuddle.MathMlToLatex.GenericUnderOver) },
            { "void", typeof(Defuddle.MathMlToLatex.VoidConverter) },
        };

    private static MathMlElement Element(string name) => new(name);

    private static IToLatexConverter ConverterFor(MathMlElement? el) =>
        new AdapterUnderTest(el).ToLatexConverter();

    [Theory]
    [MemberData(nameof(MapsToItsConverterData))]
    public void MapsToItsConverter(string name, Type converterClass)
    {
        Assert.IsType(converterClass, ConverterFor(Element(name)));
    }

    [Fact]
    public void FallsBackToTheGenericSpacingWrapperForAnUnknownTag()
    {
        Assert.IsType<Defuddle.MathMlToLatex.GenericSpacingWrapper>(
            ConverterFor(Element("munknown"))
        );
    }

    [Fact]
    public void TreatsANullElementAsAVoidElement()
    {
        Assert.IsType<Defuddle.MathMlToLatex.VoidConverter>(ConverterFor(null));
    }
}
