// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

using AngleSharp.Dom;

namespace Defuddle.Tests.Debug;

public sealed class PipelineTogglesTests
{
    private static Task<DefuddleResponse> ParseAsync(DefuddleOptions? options = null) =>
        DebugOptionsTests.ParseAsync(options);

    [Fact]
    public async Task ScoreAndRemoveFalseSkipsContentScoring()
    {
        var withScoring = await ParseAsync(new DefuddleOptions { Debug = true });
        var withoutScoring = await ParseAsync(
            new DefuddleOptions { Debug = true, RemoveLowScoring = false }
        );

        Assert.DoesNotContain(withoutScoring.Debug!.Removals, r => r.Step == "scoreAndRemove");
        Assert.True(withoutScoring.WordCount >= withScoring.WordCount);
    }

    [Fact]
    public async Task RemoveHiddenElementsFalseSkipsHiddenElementRemoval()
    {
        var withoutHidden = await ParseAsync(
            new DefuddleOptions { Debug = true, RemoveHiddenElements = false }
        );

        Assert.DoesNotContain(withoutHidden.Debug!.Removals, r => r.Step == "removeHiddenElements");
    }

    [Fact]
    public async Task RemoveSmallImagesFalsePreservesSmallImages()
    {
        var withRemoval = await ParseAsync();
        var withoutRemoval = await ParseAsync(new DefuddleOptions { RemoveSmallImages = false });

        Assert.True(withoutRemoval.Content.Length >= withRemoval.Content.Length);
    }

    [Fact]
    public async Task AllTogglesOffProducesMoreOrEqualContent()
    {
        var defaults = await ParseAsync();
        var allOff = await ParseAsync(
            new DefuddleOptions
            {
                RemoveLowScoring = false,
                RemoveHiddenElements = false,
                RemoveSmallImages = false,
                RemoveExactSelectors = false,
                RemovePartialSelectors = false,
            }
        );

        Assert.True(allOff.WordCount >= defaults.WordCount);
    }
}
