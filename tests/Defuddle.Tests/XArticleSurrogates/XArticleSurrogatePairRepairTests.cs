// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

using System.Text.RegularExpressions;

namespace Defuddle.Tests.XArticleSurrogates;

public sealed class XArticleSurrogatePairRepairTests
{
    // U+1F504 split into its high and low surrogate.
    private const string High = "\uD83D";
    private const string Low = "\uDD04";
    private const string Emoji = High + Low;
    private const string Url = "https://x.com/testuser/article/123456789";

    private static async Task<DefuddleResponse> ParseAsync(string paragraphInner)
    {
        var document = TestHelpers.ParseDocument(
            $"""
            <html><head><title>Test Article</title></head>
            <body>
                <div data-testid="twitterArticleRichTextView">
                    <h1 data-testid="twitter-article-title">Test Article</h1>
                    <div class="public-DraftStyleDefault-block">{paragraphInner}</div>
                </div>
            </body></html>
            """
        );
        using var offline = TestHelpers.OfflineClient();
        var options = new DefuddleOptions { Url = Url, HttpClient = offline };
        return await new DefuddleParser(document, options).ParseAsync();
    }

    private static void AssertNoLoneSurrogate(string content) =>
        Assert.DoesNotMatch(
            new Regex(@"[\uD800-\uDBFF](?![\uDC00-\uDFFF])|(?<![\uD800-\uDBFF])[\uDC00-\uDFFF]"),
            content
        );

    [Fact]
    public async Task RepairsEmojiSplitAcrossBoldSpanBoundary()
    {
        // Draft.js splits the emoji so the high surrogate is in a text node and the
        // low surrogate is inside the following bold span.
        var result = await ParseAsync(
            $"""Refresh {High}<span style="font-weight: bold">{Low} updates</span> daily"""
        );

        Assert.Contains(Emoji, result.Content);
        AssertNoLoneSurrogate(result.Content);
    }

    [Fact]
    public async Task RepairsEmojiSplitAcrossLinkBoundary()
    {
        var result = await ParseAsync($"""See {High}<a href="https://example.com">{Low}here</a>""");

        AssertNoLoneSurrogate(result.Content);
    }

    [Fact]
    public async Task PreservesIntactEmojisUnchanged()
    {
        var result = await ParseAsync($"Refresh {Emoji} daily");

        Assert.Contains(Emoji, result.Content);
        AssertNoLoneSurrogate(result.Content);
    }
}
