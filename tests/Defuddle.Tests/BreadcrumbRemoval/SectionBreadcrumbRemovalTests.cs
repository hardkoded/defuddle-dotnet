// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

namespace Defuddle.Tests.BreadcrumbRemoval;

public sealed class SectionBreadcrumbRemovalTests
{
    private const string Filler =
        "<p>Lorem ipsum dolor sit amet consectetur adipiscing elit sed do eiusmod tempor incididunt ut labore et dolore magna aliqua ut enim ad minim veniam quis nostrud exercitation ullamco laboris.</p>";

    private const string PageUrl = "https://pages.example.com/acmelabs/posts/12345";

    [Fact]
    public void KeepsALinkToAnotherHostWhosePathPrefixesThePagePath()
    {
        const string href = "https://social.example.net/acme";

        var result = Parse(href);

        Assert.Contains(href, result.Content);
        Assert.Contains($"({href})", result.ContentMarkdown);
    }

    [Fact]
    public void KeepsASameSiteLinkWhosePathPrefixesThePagePathMidSegment()
    {
        const string href = "https://pages.example.com/acme";

        var result = Parse(href);

        Assert.Contains(href, result.Content);
        Assert.Contains($"({href})", result.ContentMarkdown);
    }

    [Theory]
    [InlineData("https://pages.example.com/blog")]
    [InlineData("https://pages.example.com/blog/")]
    [InlineData("https://pages.example.com/blog/2024")]
    [InlineData("https://pages.example.com/blog/2024/")]
    public void RemovesALinkToTheParentPath(string href)
    {
        var result = Parse(href, "https://pages.example.com/blog/2024/post");

        Assert.DoesNotContain(href, result.Content);
        Assert.DoesNotContain("our profile", result.Content);
        // The rest of the article survives, so the assertions above are not passing vacuously
        Assert.Contains("Lorem ipsum", result.Content);
    }

    // The link is wrapped in a <span>, because a bare <a> among other prose is exempted by the rule's closest("p") guard.
    // The paragraph runs past ten words, because a shorter one would itself be matched and removed whole.
    private static DefuddleResponse Parse(string href, string url = PageUrl) =>
        DefuddleParser.ParseHtml(
            $"""
            <!DOCTYPE html>
            <html>
            <head><title>Prefixed Path</title></head>
            <body>
                <article>
                    <h1>Prefixed Path</h1>
                    {Filler}
                    <p>This paragraph runs past the ten word guard so the rule reaches the wrapper
                    around the link rather than the paragraph itself, and it ends with a link to
                    <span><a href="{href}">our profile</a></span>.</p>
                    {Filler}
                </article>
            </body>
            </html>
            """,
            new DefuddleOptions { Url = url, SeparateMarkdown = true }
        );
}
