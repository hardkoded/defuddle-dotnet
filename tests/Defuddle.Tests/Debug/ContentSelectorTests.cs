// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

using AngleSharp.Dom;

namespace Defuddle.Tests.Debug;

public sealed class ContentSelectorTests
{
    private static Task<DefuddleResponse> ParseAsync(DefuddleOptions? options = null) =>
        DebugOptionsTests.ParseAsync(options);

    [Fact]
    public async Task ContentSelectorSelectsTheSpecifiedElement()
    {
        var result = await ParseAsync(
            new DefuddleOptions { Debug = true, ContentSelector = "body" }
        );

        Assert.Contains("body", result.Debug!.ContentSelector);
        Assert.NotEmpty(result.Content);
    }

    [Fact]
    public async Task ContentSelectorFallsBackToAutoDetectionOnNoMatch()
    {
        var auto = await ParseAsync(new DefuddleOptions { Debug = true });
        var fallback = await ParseAsync(
            new DefuddleOptions { Debug = true, ContentSelector = ".nonexistent-class-xyz" }
        );

        Assert.NotEmpty(fallback.Content);
        Assert.Equal(auto.Debug!.ContentSelector, fallback.Debug!.ContentSelector);
    }

    [Fact]
    public async Task ContentSelectorFallsBackToAutoDetectionWhenUnparseable()
    {
        var auto = await ParseAsync();
        var fallback = await ParseAsync(new DefuddleOptions { ContentSelector = "div#S:a" });

        Assert.Equal(auto.Content, fallback.Content);

        var debug = await ParseAsync(
            new DefuddleOptions { Debug = true, ContentSelector = "div#S:a" }
        );
        var error = Assert.Single(debug.Debug!.Errors!);
        Assert.Contains("Invalid contentSelector \"div#S:a\"", error);
    }

    [Fact]
    public async Task ContentSelectorWithSpecificElementNarrowsContent()
    {
        var auto = await ParseAsync();
        var narrow = await ParseAsync(new DefuddleOptions { ContentSelector = "p" });

        Assert.True(narrow.WordCount < auto.WordCount);
    }
}
