// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

using AngleSharp.Html.Parser;
using Defuddle;

namespace Defuddle.Tests;

/// <summary>
/// Tests of the defuddle <c>MetadataExtractor</c> members (<c>metadata.ts</c>). Defuddle's own tests are not part of
/// vercel/ai, so these have no upstream <c>it</c> to port.
/// </summary>
public sealed class MetadataTests
{
    private static DefuddleMetadata Extract(
        string html,
        string? url = "https://www.example.com/post"
    )
    {
        var doc = new HtmlParser().ParseDocument(html);
        return MetadataExtractor.Extract(
            doc,
            MetadataExtractor.ExtractSchemaOrgData(doc),
            MetadataExtractor.CollectMetaTags(doc),
            url
        );
    }

    [Fact]
    public void ReadsDescriptionLanguageAndImageFromMetaTags()
    {
        var m = Extract(
            "<html lang=\"en_US\"><head><meta property=\"og:description\" content=\"A summary\">"
                + "<meta property=\"og:image\" content=\"https://e.com/i.png\"></head><body></body></html>"
        );
        Assert.Equal("A summary", m.Description);
        Assert.Equal("en-US", m.Language);
        Assert.Equal("https://e.com/i.png", m.Image);
        Assert.Equal("example.com", m.Domain);
    }

    [Fact]
    public void FallsBackToTheDefaultFavicon()
    {
        Assert.Equal("https://www.example.com/favicon.ico", Extract("<html></html>").Favicon);
        Assert.Equal(
            "/icon.png",
            Extract("<html><head><link rel=\"icon\" href=\"/icon.png\"></head></html>").Favicon
        );
        Assert.Equal(string.Empty, Extract("<html></html>", null).Favicon);
    }

    [Fact]
    public void ReadsTheAuthorFromMetaTagsAndCleansIt()
    {
        var m = Extract(
            "<html><head><meta name=\"author\" content=\"By Jane Doe and John Roe\"></head></html>"
        );
        Assert.Equal("Jane Doe, John Roe", m.Author);
    }

    // Ported from the defuddle fixture issues--463-hashtag-title.
    [Fact]
    public void IgnoresAPlaceholderAuthorButKeepsAHashtag()
    {
        var m = Extract(
            "<!DOCTYPE html><html lang=\"en\"><head>"
                + "<title>#TidyTuesday 2026 week 12 | Example Viz</title>"
                + "<meta property=\"og:title\" content=\"#TidyTuesday 2026 week 12\">"
                + "<meta name=\"twitter:title\" content=\"#TidyTuesday 2026 week 12\">"
                + "<meta name=\"author\" content=\"#author.fullName\"></head>"
                + "<body><main><article><p>A title that starts with a hashtag.</p></article></main></body></html>",
            "https://viz.example.com/profile/example-user/viz/weekly-challenge"
        );
        Assert.Equal("#TidyTuesday 2026 week 12", m.Title);
        Assert.Equal(string.Empty, m.Author);
        Assert.Equal("viz.example.com", m.Site);
        Assert.Equal(string.Empty, m.Published);
    }

    [Fact]
    public void ParsesMonthNamesCultureInvariantly()
    {
        Assert.Equal(string.Empty, MetadataExtractor.ParseDateText("15 APRİL 2025"));
        Assert.Equal("2025-04-15T00:00:00+00:00", MetadataExtractor.ParseDateText("15 APRIL 2025"));
    }

    [Fact]
    public void ReadsTheAuthorFromSchemaOrgAndTheByline()
    {
        var schema = Extract(
            "<html><head><script type=\"application/ld+json\">{\"author\":{\"name\":\"Ann Lee\"}}</script></head></html>"
        );
        Assert.Equal("Ann Lee", schema.Author);

        var byline = Extract("<html><body><h1>Title</h1><p>By Sam Poe</p></body></html>");
        Assert.Equal("Sam Poe", byline.Author);
        Assert.Equal("Sam Poe", byline.Site);
    }

    [Fact]
    public void ReadsThePublishedDate()
    {
        Assert.Equal(
            "2026-05-13",
            Extract(
                "<html><head><meta property=\"article:published_time\" content=\"2026-05-13\"></head></html>"
            ).Published
        );
        Assert.Equal(
            "2025-02-26T00:00:00+00:00",
            Extract("<html><body><h1>T</h1><p>26 February 2025</p></body></html>").Published
        );
        Assert.Equal(
            "2023-06-05T00:00:00+00:00",
            MetadataExtractor.ParseDateText("Posted June 5, 2023")
        );
    }

    [Fact]
    public void SkipsTimeElementsOfRelatedPostCards()
    {
        var m = Extract(
            "<html><body><a href=\"/other\"><time datetime=\"2020-01-01\"></time></a>"
                + "<time datetime=\"2024-03-04\"></time></body></html>"
        );
        Assert.Equal("2024-03-04", m.Published);
    }
}
