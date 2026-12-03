// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

using AngleSharp.Dom;

namespace Defuddle.Tests.PictureSrcset;

/// <summary>Maps to <c>describe('picture src resolution')</c> in <c>tests/picture-srcset.test.ts</c>.</summary>
public sealed class PictureSrcResolutionTests
{
    private const string Url = "https://example.com/article";

    private const string Filler =
        "<p>This article carries enough surrounding prose that the extractor keeps the figure and its caption during content extraction.</p>";

    private static async Task<IElement> ExtractAsync(string body)
    {
        var result = await TestHelpers.DefuddleAsync(
            $"<html><head><title>Figure</title></head><body><article>{Filler}{body}{Filler}</article></body></html>",
            Url,
            new DefuddleOptions { ContentSelector = "article" }
        );
        return TestHelpers
            .ParseDocument($"<html><body>{result.Content}</body></html>")
            .QuerySelector("figure, picture, img")!;
    }

    // Issue #406: markdown keeps a single src, so a <picture> must resolve to the largest srcset candidate, not the
    // first (smallest) one.
    [Fact]
    public async Task UsesTheHighestResolutionCandidateFromASourceSrcset()
    {
        var img = await ExtractAsync(
            """
            <picture>
            	<source srcset="https://cdn.example.com/img-320.jpg 320w, https://cdn.example.com/img-640.jpg 640w, https://cdn.example.com/img-1200.jpg 1200w">
            	<img src="https://cdn.example.com/img-320.jpg" alt="A landscape photo">
            </picture>
            """
        );

        Assert.Equal(
            "https://cdn.example.com/img-1200.jpg",
            img.QuerySelector("img")!.GetAttribute("src")
        );
    }

    [Fact]
    public async Task HonoursDensityDescriptorsAsWellAsWidths()
    {
        var img = await ExtractAsync(
            """
            <picture>
            	<source srcset="https://cdn.example.com/photo-1x.jpg 1x, https://cdn.example.com/photo-3x.jpg 3x, https://cdn.example.com/photo-2x.jpg 2x">
            	<img src="https://cdn.example.com/photo-1x.jpg" alt="A portrait photo">
            </picture>
            """
        );

        Assert.Equal(
            "https://cdn.example.com/photo-3x.jpg",
            img.QuerySelector("img")!.GetAttribute("src")
        );
    }
}
