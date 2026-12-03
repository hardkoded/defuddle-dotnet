// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

namespace Defuddle.Tests.Markdown;

/// <summary>Port of <c>describe('links with spaces')</c> in <c>tests/markdown.test.ts</c>.</summary>
public sealed class LinksWithSpacesTests
{
    [Fact]
    public void ShouldWrapLinkDestinationsContainingSpacesInAngleBrackets()
    {
        var markdown = MarkdownConverter.CreateMarkdownContent(
            "<article><p><a href=\"myapp:open shared page\">Open page</a></p></article>",
            "https://example.com"
        );
        Assert.Contains("[Open page](<myapp:open shared page>)", markdown);
    }

    [Fact]
    public void ShouldKeepNormalLinkDestinationsUnchanged()
    {
        var markdown = MarkdownConverter.CreateMarkdownContent(
            "<article><p><a href=\"https://example.com/page\">Open page</a></p></article>",
            "https://example.com"
        );
        Assert.Contains("[Open page](https://example.com/page)", markdown);
    }

    [Fact]
    public void ShouldPreserveExistingParenthesisEscapingForNormalLinkDestinations()
    {
        var markdown = MarkdownConverter.CreateMarkdownContent(
            "<article><p><a href=\"https://example.com/page(1)\">Open page</a></p></article>",
            "https://example.com"
        );
        Assert.Contains("[Open page](https://example.com/page\\(1\\))", markdown);
    }

    [Fact]
    public void ShouldPreserveTitlesOnLinkDestinationsContainingSpaces()
    {
        var markdown = MarkdownConverter.CreateMarkdownContent(
            "<article><p><a href=\"myapp:open shared page\" title=\"Shared page\">Open page</a></p></article>",
            "https://example.com"
        );
        Assert.Contains("[Open page](<myapp:open shared page> \"Shared page\")", markdown);
    }
}
