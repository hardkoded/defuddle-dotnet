// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

namespace Defuddle.Tests.Markdown;

/// <summary>Port of <c>describe('exclamation mark before image')</c> in <c>tests/markdown.test.ts</c>.</summary>
public sealed class ExclamationMarkBeforeImageTests
{
    [Fact]
    public async Task ShouldAddSpaceBetweenExclamationAndImageSyntax()
    {
        var result = await MarkdownTestHelpers.ParseAsync(
            "<html><head><title>Test</title></head><body><article><p>Yey!<img src=\"https://example.com/img.png\" alt=\"IMG\"></p></article></body></html>",
            "https://example.com"
        );
        Assert.Contains("! ![IMG]", result.ContentMarkdown);
        Assert.DoesNotMatch(@"!!\[", result.ContentMarkdown);
    }

    [Fact]
    public async Task ShouldAddSpaceBetweenExclamationAndLinkedImage()
    {
        var result = await MarkdownTestHelpers.ParseAsync(
            "<html><head><title>Test</title></head><body><article><p>Hello!<a href=\"https://example.com\"><img src=\"https://example.com/img.png\" alt=\"photo\"></a></p></article></body></html>",
            "https://example.com"
        );
        Assert.Contains("! [![photo]", result.ContentMarkdown);
        Assert.DoesNotMatch(@"!\[!\[", result.ContentMarkdown);
    }

    [Fact]
    public async Task ShouldNotAffectNormalImageSyntax()
    {
        var result = await MarkdownTestHelpers.ParseAsync(
            "<html><head><title>Test</title></head><body><article><p>Hello world</p><img src=\"https://example.com/img.png\" alt=\"photo\"></article></body></html>",
            "https://example.com"
        );
        Assert.Contains("![photo](https://example.com/img.png)", result.ContentMarkdown);
    }

    [Fact]
    public async Task ShouldNotAddSpaceToExclamationThatIsNotBeforeImageSyntax()
    {
        var result = await MarkdownTestHelpers.ParseAsync(
            "<html><head><title>Test</title></head><body><article><p>Hello! This is great!</p></article></body></html>",
            "https://example.com"
        );
        Assert.Contains("Hello! This is great!", result.ContentMarkdown);
    }
}
