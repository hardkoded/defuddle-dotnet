// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

using Defuddle.MathMlToLatex;

namespace Defuddle.Tests.Maction;

/// <summary>
/// Maps to <c>data/usecases/mathml-to-latex-convertion/converters/maction.test.ts</c>, <c>describe('MAction')</c> in <c>mathml-to-latex@1.8.0</c>.
/// </summary>
public sealed class MActionTests
{
    private static MathMlElement Mi(string v) => new("mi", v);

    private static MathMlElement Maction(
        List<MathMlElement> children,
        Dictionary<string, string>? attributes = null
    ) => new("maction", "", children, attributes ?? []);

    [Theory]
    [InlineData("toggle")]
    [InlineData(null)]
    public void JoinsChildrenWithAnArrowWhenActiontypeIs(string? actiontype)
    {
        var attributes = !string.IsNullOrEmpty(actiontype)
            ? new Dictionary<string, string> { ["actiontype"] = actiontype! }
            : [];
        Assert.Equal(
            "a \\Longrightarrow b",
            new MAction(Maction([Mi("a"), Mi("b")], attributes)).Convert()
        );
    }

    [Theory]
    [InlineData("statusline")]
    [InlineData("tooltip")]
    public void KeepsOnlyTheFirstChildForActiontype(string actiontype)
    {
        Assert.Equal(
            "a",
            new MAction(
                Maction(
                    [Mi("a"), Mi("b")],
                    new Dictionary<string, string> { ["actiontype"] = actiontype }
                )
            ).Convert()
        );
    }
}
