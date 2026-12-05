// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

using Defuddle.MathMlToLatex;

namespace Defuddle.Tests.Mphantom;

/// <summary>
/// Maps to <c>data/usecases/mathml-to-latex-convertion/converters/mphantom.test.ts</c>, <c>describe('MPhantom')</c> in <c>mathml-to-latex@1.8.0</c>.
/// </summary>
public sealed class MPhantomTests
{
    [Fact]
    public void RendersNothingReservingNoVisibleOutput()
    {
        var mphantom = new MathMlElement("mphantom", "", [new MathMlElement("mi", "a")]);
        Assert.Equal(string.Empty, new MPhantom(mphantom).Convert());
    }
}
