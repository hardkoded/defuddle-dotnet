// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

using Defuddle.MathMlToLatex;

namespace Defuddle.Tests.Merror;

/// <summary>
/// Maps to <c>data/usecases/mathml-to-latex-convertion/converters/merror.test.ts</c>, <c>describe('MError')</c> in <c>mathml-to-latex@1.8.0</c>.
/// </summary>
public sealed class MErrorTests
{
    private static MathMlElement Mi(string v) => new("mi", v);

    [Fact]
    public void WrapsItsContentInARedColorCommand()
    {
        var merror = new MathMlElement("merror", "", [Mi("a")]);
        Assert.Equal("\\color{red}{a}", new MError(merror).Convert());
    }
}
