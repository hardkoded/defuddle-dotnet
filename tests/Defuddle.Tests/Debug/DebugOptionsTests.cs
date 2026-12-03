// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

using AngleSharp.Dom;

namespace Defuddle.Tests.Debug;

public sealed class DebugOptionsTests
{
    internal static Task<DefuddleResponse> ParseAsync(DefuddleOptions? options = null) =>
        TestHelpers.DefuddleAsync(
            TestHelpers.ReadFixture("general--stephango.com-buy-wisely"),
            "https://stephango.com/buy-wisely",
            options
        );

    [Fact]
    public async Task DebugTrueReturnsDebugInfoWithContentSelectorAndRemovals()
    {
        var result = await ParseAsync(new DefuddleOptions { Debug = true });

        Assert.NotNull(result.Debug);
        Assert.NotEmpty(result.Debug.ContentSelector);
        Assert.NotNull(result.Debug.Removals);
    }

    [Fact]
    public async Task DebugFalseDoesNotIncludeDebugField() =>
        Assert.Null((await ParseAsync()).Debug);

    [Fact]
    public async Task DebugRemovalsIncludeStepAndTextForEachEntry()
    {
        var result = await ParseAsync(new DefuddleOptions { Debug = true });

        Assert.All(result.Debug!.Removals, removal =>
        {
            Assert.NotEmpty(removal.Step);
            Assert.NotNull(removal.Text);
            Assert.True(removal.Text.Length <= 200);
        });
    }

    [Fact]
    public async Task DebugRemovalsIncludeExpectedStepNames()
    {
        var result = await ParseAsync(new DefuddleOptions { Debug = true });

        Assert.All(result.Debug!.Removals.Select(r => r.Step).Distinct(), step =>
            Assert.Contains(
                step,
                new[] { "scoreAndRemove", "removeBySelector", "removeHiddenElements" }
            )
        );
    }
}
