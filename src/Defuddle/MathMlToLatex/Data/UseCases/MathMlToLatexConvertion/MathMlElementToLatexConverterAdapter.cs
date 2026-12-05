// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

namespace Defuddle.MathMlToLatex;

/// <summary>
/// Maps a <see cref="MathMlElement"/> to the concrete <see cref="IToLatexConverter"/> that renders it, by tag name. An
/// unknown tag falls back to <see cref="GenericSpacingWrapper"/>. Maps to <c>MathMLElementToLatexConverterAdapter</c>.
/// </summary>
internal sealed class MathMlElementToLatexConverterAdapter
{
    // Registry mapping each supported MathML tag name to its converter.
    private static readonly Dictionary<string, Func<MathMlElement, IToLatexConverter>> s_fromMathMlElementToLatexConverter =
        new(StringComparer.Ordinal)
        {
            ["math"] = element => new MathConverter(element),
            ["mi"] = element => new MI(element),
            ["mo"] = element => new MO(element),
            ["mn"] = element => new MN(element),
            ["msqrt"] = element => new MSqrt(element),
            ["mfenced"] = element => new MFenced(element),
            ["mfrac"] = element => new MFrac(element),
            ["mroot"] = element => new MRoot(element),
            ["maction"] = element => new MAction(element),
            ["menclose"] = element => new MEnclose(element),
            ["merror"] = element => new MError(element),
            ["mphantom"] = element => new MPhantom(element),
            ["msup"] = element => new MSup(element),
            ["msub"] = element => new MSub(element),
            ["msubsup"] = element => new MSubsup(element),
            ["mmultiscripts"] = element => new MMultiscripts(element),
            ["mtext"] = element => new MText(element),
            ["munderover"] = element => new MUnderover(element),
            ["mtable"] = element => new MTable(element),
            ["mtr"] = element => new MTr(element),
            ["mover"] = element => new GenericUnderOver(element),
            ["munder"] = element => new GenericUnderOver(element),
            ["mrow"] = element => new MRow(element),
            ["mspace"] = element => new MSpace(element),
            ["mpadded"] = element => new GenericSpacingWrapper(element),
            ["void"] = element => new VoidConverter(element),
        };

    private readonly MathMlElement _mathMlElement;

    /// <summary>Wraps an element. A <see langword="null"/> element becomes a <see cref="VoidMathMlElement"/>.</summary>
    public MathMlElementToLatexConverterAdapter(MathMlElement? mathMlElement) =>
        _mathMlElement = mathMlElement ?? new VoidMathMlElement();

    /// <summary>Returns a converter instance bound to the wrapped element.</summary>
    public IToLatexConverter ToLatexConverter() =>
        s_fromMathMlElementToLatexConverter.TryGetValue(_mathMlElement.Name, out var create)
            ? create(_mathMlElement)
            : new GenericSpacingWrapper(_mathMlElement);
}
