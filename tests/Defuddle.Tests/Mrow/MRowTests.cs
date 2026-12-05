// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

using Defuddle.MathMlToLatex;

namespace Defuddle.Tests.Mrow;

/// <summary>
/// Maps to <c>data/usecases/mathml-to-latex-convertion/converters/mrow/mrow.test.ts</c>, <c>describe('MRow')</c> in <c>mathml-to-latex@1.8.0</c>.
/// </summary>
public sealed class MRowTests
{
    private static MathMlElement Node(string name, string value) => new(name, value);

    [Fact]
    public void JoinsItsChildrenWithSpaces()
    {
        var mrow = new MathMlElement(
            "mrow",
            "",
            [Node("mn", "2"), Node("mo", "+"), Node("mn", "2")]
        );
        Assert.Equal("2 + 2", new MRow(mrow).Convert());
    }
}
