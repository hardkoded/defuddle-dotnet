// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

using AngleSharp.Html.Parser;

namespace Defuddle.Tests;

/// <summary>Relative links of a page without a URL. Upstream's <c>new URL</c> throws for them, so they stay as written.</summary>
public sealed class RelativeUrlTests
{
    private const string Html =
        """<html><head><title>T</title></head><body><article><p>Look at the shaded side first, and then at the rest of the pool. <a href="/anemones">Anemones</a> and <a href="crabs.html">crabs</a> and <a href="https://example.com/x">x</a>.</p><p><img src="img/pool.jpg" alt="Pool" width="600" height="400"></p></article></body></html>""";

    [Theory]
    [InlineData(null)]
    [InlineData("about:blank")]
    [InlineData("not a url")]
    public void KeepsRelativeLinksWhenThereIsNoBaseUrl(string? url)
    {
        var content = DefuddleParser.ParseHtml(Html, new DefuddleOptions { Url = url }).Content;

        Assert.Contains("href=\"/anemones\"", content);
        Assert.Contains("href=\"crabs.html\"", content);
        Assert.Contains("href=\"https://example.com/x\"", content);
        Assert.Contains("src=\"img/pool.jpg\"", content);
        Assert.DoesNotContain("about:", content);
    }

    [Fact]
    public void KeepsRelativeLinksOfADocumentWithoutAUrl()
    {
        var content = new DefuddleParser(new HtmlParser().ParseDocument(Html)).Parse().Content;

        Assert.Contains("href=\"/anemones\"", content);
    }

    [Fact]
    public void ResolvesAgainstAnAbsoluteBaseHrefWithoutAPageUrl()
    {
        var content = DefuddleParser
            .ParseHtml(Html.Replace("<head>", "<head><base href=\"https://base.example/dir/\">"))
            .Content;

        Assert.Contains("href=\"https://base.example/anemones\"", content);
        Assert.Contains("href=\"https://base.example/dir/crabs.html\"", content);
    }

    [Fact]
    public void ResolvesAgainstThePageUrl()
    {
        var content = DefuddleParser
            .ParseHtml(Html, new DefuddleOptions { Url = "https://example.com/a/b" })
            .Content;

        Assert.Contains("href=\"https://example.com/anemones\"", content);
        Assert.Contains("href=\"https://example.com/a/crabs.html\"", content);
    }
}
