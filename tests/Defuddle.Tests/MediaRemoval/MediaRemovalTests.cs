// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

namespace Defuddle.Tests.MediaRemoval;

/// <summary>Maps to <c>describe('Media removal')</c> in <c>tests/media-removal.test.ts</c>.</summary>
public sealed class MediaRemovalTests
{
    [Fact]
    public async Task PreservesVideoElementsThatUseSourceChildren()
    {
        const string html = """
            <!DOCTYPE html>
            <html>
            <head><title>Video With Source</title></head>
            <body>
            <article>
            <h1>Video With Source</h1>
            <p>This article includes a real video element that uses nested source tags instead of a src attribute on the video element itself.</p>
            <video controls poster="https://example.com/poster.jpg">
            	<source src="https://example.com/video.mp4" type="video/mp4">
            </video>
            <p>The video should remain in the extracted HTML because it has a valid media source.</p>
            </article>
            </body>
            </html>
            """;

        var result = await TestHelpers.DefuddleAsync(
            html,
            "https://example.com/video-with-source",
            new DefuddleOptions { SeparateMarkdown = true }
        );

        Assert.Contains("<video", result.Content);
        Assert.Contains("<source", result.Content);
        Assert.Contains("https://example.com/video.mp4", result.Content);
    }
}
