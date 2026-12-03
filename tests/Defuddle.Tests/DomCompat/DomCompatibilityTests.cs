// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

namespace Defuddle.Tests.DomCompat;

/// <summary>Maps to <c>describe('DOM compatibility')</c> in <c>tests/dom-compat.test.ts</c>.</summary>
public sealed class DomCompatibilityTests
{
    private const string Page =
        "<html><head><title>An article</title></head><body><article><p>Article text.</p></article></body></html>";

    [Fact]
    public async Task UsesTheDocumentUrlForMetadataWithoutUrlMetaTags()
    {
        var document = await TestHelpers.ParseDocumentAsync(
            Page,
            "https://www.example.com/posts/article"
        );

        var result = await new DefuddleParser(document).ParseAsync();

        Assert.Equal("example.com", result.Site);
        Assert.Equal("example.com", result.Domain);
        Assert.Equal("https://www.example.com/favicon.ico", result.Favicon);
    }

    [Fact]
    public async Task UsesAnExplicitPageUrlForMetadata()
    {
        var document = await TestHelpers.ParseDocumentAsync(Page, "https://old.example/");

        var result = await TestHelpers.DefuddleAsync(document, "https://new.example/posts/article");

        Assert.Equal("new.example", result.Site);
        Assert.Equal("new.example", result.Domain);
        Assert.Equal("https://new.example/favicon.ico", result.Favicon);
    }

    [Fact]
    public async Task FallsBackToCanonicalMetadataWhenTheDocumentUrlIsAboutBlank()
    {
        var document = TestHelpers.ParseDocument(
            "<html><head><title>An article</title><link rel=\"canonical\" href=\"https://example.com/post\"></head><body><article><p>Article text.</p></article></body></html>"
        );

        var result = await new DefuddleParser(document).ParseAsync();

        Assert.Equal("example.com", result.Domain);
        Assert.Equal("https://example.com/favicon.ico", result.Favicon);
    }

    [Theory]
    [InlineData(
        "<div><span id=\"before\">Before</span></div><section><p id=\"body\">Body.</p></section><div><span id=\"after\">After</span></div>"
    )]
    [InlineData(
        "<div><div><span id=\"before\">Before</span></div></div><p id=\"body\">Body.</p><div><div><span id=\"after\">After</span></div></div>"
    )]
    public void ComparesDocumentOrderAcrossSeparateContainers(string html)
    {
        var document = TestHelpers.ParseDocument(
            $"<html><body><article>{html}</article></body></html>"
        );
        var before = document.GetElementById("before")!;
        var body = document.GetElementById("body")!;
        var after = document.GetElementById("after")!;
        var article = document.QuerySelector("article")!;

        Assert.True(DefuddleContentBoundary.IsAboveContentStart(before, body));
        Assert.False(DefuddleContentBoundary.IsAboveContentStart(after, body));
        Assert.False(DefuddleContentBoundary.IsAboveContentStart(body, body));
        Assert.False(DefuddleContentBoundary.IsAboveContentStart(before, null));
        Assert.False(
            DefuddleContentBoundary.IsAboveContentStart(document.CreateElement("p"), body)
        );
        Assert.True(DefuddleContentBoundary.IsAboveContentStart(article, body));
        Assert.False(DefuddleContentBoundary.IsAboveContentStart(body, article));
    }

    [Fact]
    public async Task PreservesDatesInsideLabeledEmailHeaderRows()
    {
        var result = await TestHelpers.DefuddleAsync(
            TestHelpers.ReadFixture("metadata--email-style-header-block"),
            "https://example.com/posts/announcement-reflection/",
            new DefuddleOptions { SeparateMarkdown = true }
        );

        Assert.Contains("Date: Wed, 08 Apr 2026", result.ContentMarkdown);
    }
}
