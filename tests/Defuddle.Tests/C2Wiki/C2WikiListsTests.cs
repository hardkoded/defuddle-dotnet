// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

namespace Defuddle.Tests.C2Wiki;

/// <summary>Maps to <c>describe('C2 wiki lists')</c> in <c>tests/c2-wiki.test.ts</c>.</summary>
public sealed class C2WikiListsTests
{
    private static string Render(string text) => C2WikiExtractor.RenderPage(text, null);

    [Fact]
    public void KeepsItemsAtTheSameDepthAsSiblingsAfterAJumpOfTwoLevels() =>
        Assert.Equal(
            "<ul><ul><li>First\n<li>Second\n<li>Third\n</ul></ul>After",
            Render("**First\n**Second\n**Third\nAfter")
        );

    [Fact]
    public void NestsOneLevelAtATime() =>
        Assert.Equal(
            "<ul><li>First\n<ul><li>Nested\n</ul><li>Second\n</ul>",
            Render("*First\n**Nested\n*Second")
        );
}
