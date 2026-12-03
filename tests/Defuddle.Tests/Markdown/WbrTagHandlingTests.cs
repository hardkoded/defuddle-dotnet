// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

namespace Defuddle.Tests.Markdown;

/// <summary>Port of <c>describe('wbr tag handling')</c> in <c>tests/markdown.test.ts</c>.</summary>
public sealed class WbrTagHandlingTests
{
    [Fact]
    public async Task ShouldRemoveWbrTagsWithoutAddingSpaces()
    {
        var result = await MarkdownTestHelpers.ParseAsync(
            "<html><head><title>Test</title></head><body><article><p>Super<wbr>cali<wbr>fragilistic</p></article></body></html>",
            "https://example.com"
        );
        Assert.Contains("Supercalifragilistic", result.ContentMarkdown);
    }

    [Fact]
    public async Task ShouldHandleWbrInsideLinks()
    {
        var result = await MarkdownTestHelpers.ParseAsync(
            "<html><head><title>Test</title></head><body><article><p><a href=\"https://example.com\">long<wbr>word</a></p></article></body></html>",
            "https://example.com"
        );
        Assert.Contains("longword", result.ContentMarkdown);
    }
}
