// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

namespace Defuddle.Tests.Markdown;

/// <summary>Port of <c>describe('base href resolution')</c> in <c>tests/markdown.test.ts</c>.</summary>
public sealed class BaseHrefResolutionTests
{
    [Fact]
    public async Task ShouldResolveRelativeURLsAgainstBaseHref()
    {
        var result = await MarkdownTestHelpers.ParseAsync(
            "<html><head><title>Test</title><base href=\"/html/2312.00752v2/\"></head><body><article><p>Content</p><img src=\"x1.png\"></article></body></html>",
            "https://arxiv.org/html/2312.00752"
        );
        Assert.Contains("https://arxiv.org/html/2312.00752v2/x1.png", result.Content);
    }

    [Fact]
    public async Task ShouldFallBackToDocumentURLWhenNoBaseHref()
    {
        var result = await MarkdownTestHelpers.ParseAsync(
            "<html><head><title>Test</title></head><body><article><p>Content</p><img src=\"x1.png\"></article></body></html>",
            "https://arxiv.org/html/2312.00752"
        );
        Assert.Contains("https://arxiv.org/html/x1.png", result.Content);
    }
}
