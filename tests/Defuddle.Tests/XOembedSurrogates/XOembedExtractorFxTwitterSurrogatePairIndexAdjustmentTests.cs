// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

using System.Net;
using System.Net.Http;
using System.Text;

namespace Defuddle.Tests.XOembedSurrogates;

public sealed class XOembedExtractorFxTwitterSurrogatePairIndexAdjustmentTests
{
    // Real FxTwitter API response: 4 emoji before the t.co URL cause a 4 unit offset between code point and UTF-16 indices.
    private const string EmojiUrl = "https://x.com/openclaw/status/2052096219233587451";

    private const string TweetWithEmoji = """
        {"code":200,"message":"OK","tweet":{
            "url":"https://x.com/openclaw/status/2052096219233587451",
            "id":"2052096219233587451",
            "text":"OpenClaw 2026.5.6 🦞\n\n🩺 doctor leaves Codex OAuth routes alone\n🔌 plugin fetch handles odd headers\n🌐 web_fetch cleans up timeouts\n\nSmall maintenance release:\nhttps://github.com/openclaw/openclaw/releases/tag/v2026.5.6",
            "raw_text":{
                "text":"OpenClaw 2026.5.6 🦞\n\n🩺 doctor leaves Codex OAuth routes alone\n🔌 plugin fetch handles odd headers\n🌐 web_fetch cleans up timeouts\n\nSmall maintenance release:\nhttps://t.co/VkjTYkoy7V",
                "display_text_range":[0,179],
                "facets":[{"type":"url","indices":[156,179],"original":"https://t.co/VkjTYkoy7V","replacement":"https://github.com/openclaw/openclaw/releases/tag/v2026.5.6","display":"github.com/openclaw/openc…"}]
            },
            "author":{"screen_name":"openclaw","name":"OpenClaw🦞"},
            "created_at":"2026-05-06T18:40:39.000Z"
        }}
        """;

    // A tweet without emoji: indices stay unchanged.
    private const string NoEmojiUrl = "https://x.com/testuser/status/999";

    private const string TweetNoEmoji = """
        {"code":200,"tweet":{
            "url":"https://x.com/testuser/status/999",
            "id":"999",
            "text":"Hello world!\n\nCheck this out:\nhttps://example.com/page",
            "raw_text":{
                "text":"Hello world!\n\nCheck this out:\nhttps://example.com/page",
                "facets":[{"type":"url","indices":[30,54],"original":"https://example.com/page","display":"example.com/page"}]
            },
            "author":{"screen_name":"testuser","name":"Test User"},
            "created_at":"2026-01-01T00:00:00.000Z"
        }}
        """;

    private static async Task<DefuddleResponse> ParseAsync(
        string tweet,
        string url,
        bool separateMarkdown = false
    )
    {
        var document = TestHelpers.ParseDocument(
            "<!DOCTYPE html><html><head><title>Test</title></head><body></body></html>"
        );
        using var client = new HttpClient(new TweetHandler(tweet));
        var options = new DefuddleOptions
        {
            Url = url,
            HttpClient = client,
            SeparateMarkdown = separateMarkdown,
        };
        return await new DefuddleParser(document, options).ParseAsync();
    }

    [Fact]
    public async Task RendersUrlFacetCorrectlyWhenTweetContainsEmojiBeforeTheUrl()
    {
        var result = await ParseAsync(TweetWithEmoji, EmojiUrl);

        // The link must not split the word "release" and must wrap the complete URL text.
        Assert.DoesNotContain("relea<a ", result.Content);
        Assert.Contains(
            "<a href=\"https://t.co/VkjTYkoy7V\">https://t.co/VkjTYkoy7V</a>",
            result.Content
        );
    }

    [Fact]
    public async Task RendersUrlFacetCorrectlyWhenTweetContainsNoEmoji()
    {
        var result = await ParseAsync(TweetNoEmoji, NoEmojiUrl);

        Assert.Contains(
            "<a href=\"https://example.com/page\">https://example.com/page</a>",
            result.Content
        );
    }

    [Fact]
    public async Task MarkdownOutputIsCleanWhenTweetHasEmojiBeforeUrl()
    {
        var result = await ParseAsync(TweetWithEmoji, EmojiUrl, separateMarkdown: true);

        Assert.DoesNotContain("relea[", result.ContentMarkdown);
        Assert.Contains(
            "[https://t.co/VkjTYkoy7V](https://t.co/VkjTYkoy7V)",
            result.ContentMarkdown
        );
    }

    private sealed class TweetHandler(string tweet) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken
        )
        {
            var found = request.RequestUri!.Host == "api.fxtwitter.com";
            return Task.FromResult(
                new HttpResponseMessage(found ? HttpStatusCode.OK : HttpStatusCode.NotFound)
                {
                    Content = new StringContent(
                        found ? tweet : "{\"html\":\"\"}",
                        Encoding.UTF8,
                        "application/json"
                    ),
                }
            );
        }
    }
}
