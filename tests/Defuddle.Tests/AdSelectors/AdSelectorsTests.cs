// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

using AngleSharp.Dom;

namespace Defuddle.Tests.AdSelectors;

public sealed class AdSelectorsTests
{
    private const string Url = "https://example.com/article";

    private static readonly string s_html = TestHelpers.ReadFixture("issues--360-with-ad-content");

    [Fact]
    public void PreservesArticleContinuationsAndChartsInsideWithAdWrappers()
    {
        var source = TestHelpers.ParseDocument(s_html);
        var content = Extract(s_html);

        Assert.All(source.QuerySelectorAll("article > p, .with-ad blockquote p"), paragraph =>
            Assert.Contains(paragraph.TextContent, content.Body!.TextContent)
        );
        Assert.Equal(
            "https://example.com/chart.png",
            content.QuerySelector("img")?.GetAttribute("src")
        );
        Assert.DoesNotContain("Advertisement:", content.Body!.TextContent);
    }

    [Theory]
    [InlineData("with-ad")]
    [InlineData("article-section with-ad")]
    [InlineData("with-ad article-section")]
    [InlineData("WITH-AD")]
    public void PreservesTheClassTokenRegardlessOfOrdering(string className)
    {
        var content = Extract(s_html.Replace("class=\"with-ad\"", $"class=\"{className}\""));

        Assert.Contains(
            "The first continuation explains the measurements",
            content.Body!.TextContent
        );
        Assert.DoesNotContain("Advertisement:", content.Body!.TextContent);
    }

    [Theory]
    [InlineData("display-ad")]
    [InlineData("SPONSOR-AD")]
    [InlineData("not-with-ad")]
    [InlineData("with-ad-extra-ad")]
    [InlineData("ad with-ad")]
    [InlineData("ad-zone with-ad")]
    [InlineData("promo with-ad")]
    [InlineData("inarticle-ad with-ad")]
    public void StillRemovesAdvertisingMarkedWithClassName(string className)
    {
        var html = s_html;
        const string marker = "<div class=\"display-ad\">";
        var index = html.IndexOf(marker, StringComparison.Ordinal);
        Assert.True(index >= 0);
        html =
            html.Substring(0, index)
            + $"<div class=\"{className}\">"
            + html.Substring(index + marker.Length);

        var content = Extract(html);

        Assert.DoesNotContain("unrelated paid placement", content.Body!.TextContent);
    }

    private static IDocument Extract(string html)
    {
        var result = DefuddleParser.ParseHtml(html, new DefuddleOptions { Url = Url });
        return TestHelpers.ParseDocument(
            $"<!DOCTYPE html><html><body>{result.Content}</body></html>"
        );
    }
}
