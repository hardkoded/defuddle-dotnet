// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

namespace Defuddle.Tests.Markdown;

/// <summary>Port of <c>describe('empty links')</c> in <c>tests/markdown.test.ts</c>.</summary>
public sealed class EmptyLinksTests
{
    [Fact]
    public void ShouldKeepParagraphsApartWhenRemovingAnEmptyLinkBetweenThem()
    {
        var markdown = MarkdownConverter.CreateMarkdownContent(
            "<article><p>First</p><a href=\"https://example.com/x\"></a><p>Second</p></article>",
            "https://example.com"
        );
        Assert.Equal("First\n\nSecond", markdown);
    }

    [Fact]
    public void ShouldKeepACodeFenceOnItsOwnLineAfterAnEmptyLink()
    {
        var markdown = MarkdownConverter.CreateMarkdownContent(
            "<article><p>First</p><a href=\"https://example.com/x\"></a><pre><code>x</code></pre></article>",
            "https://example.com"
        );
        Assert.Equal("First\n\n```\nx\n```", markdown);
    }

    [Fact]
    public void ShouldRemoveAnEmptyHeadingAnchor()
    {
        var markdown = MarkdownConverter.CreateMarkdownContent(
            "<article><h2><a href=\"#title\"></a>Title</h2><p>Text</p></article>",
            "https://example.com"
        );
        Assert.Equal("## Title\n\nText", markdown);
    }
}
