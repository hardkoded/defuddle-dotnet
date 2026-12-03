// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

using AngleSharp.Dom;
using AngleSharp.Html.Parser;
using Defuddle;

namespace Defuddle.Tests;

/// <summary>
/// Tests of the defuddle social extractors (<c>extractors/twitter</c>, <c>x-article</c>, <c>x-oembed</c>, <c>threads</c>,
/// <c>bluesky</c>, <c>linkedin</c>). Defuddle's own tests are not part of vercel/ai, so these have no upstream <c>it</c> to port.
/// </summary>
public sealed class SocialExtractorTests
{
    private static IDocument Parse(string body) =>
        new HtmlParser().ParseDocument($"<html><head></head><body>{body}</body></html>");

    private static ExtractorResult Extract(
        string url,
        string body,
        ExtractorOptions? options = null
    )
    {
        var extractor = ExtractorRegistry.FindExtractor(Parse(body), url, null, options);
        Assert.NotNull(extractor);
        return extractor!.Extract();
    }

    private const string TweetPage = """
        <div data-testid="cellInnerDiv"><article data-testid="tweet">
          <div data-testid="User-Name"><a href="/alice"><span>Alice</span></a><a href="/alice">@alice</a></div>
          <div data-testid="tweetText"><span>Hello <a href="/bob">@bob</a></span></div>
          <time datetime="2026-03-01T10:00:00.000Z"></time>
        </article></div>
        <div data-testid="cellInnerDiv"><article data-testid="tweet">
          <div data-testid="User-Name"><a href="/carol">Carol</a><a href="/carol">@carol</a></div>
          <div data-testid="tweetText"><span>A reply</span></div>
          <a href="/carol/status/2"><time datetime="2026-03-02T10:00:00.000Z"></time></a>
        </article></div>
        <section><h2>Discover more</h2></section>
        """;

    [Fact]
    public void Twitter_extracts_the_post_and_replies()
    {
        var result = Extract("https://x.com/alice/status/1", TweetPage);

        Assert.Equal("@alice", result.Variables!["author"]);
        Assert.Equal("Post by @alice on X", result.Variables["title"]);
        Assert.Equal("Hello @bob", result.Variables["description"]);
        Assert.Equal("1", result.ExtractedContent!["tweetId"]);
        Assert.Contains("<p>Hello @bob</p>", result.ContentHtml);
        Assert.Contains("A reply", result.ContentHtml);
        Assert.Contains("Carol @carol", result.ContentHtml);
    }

    [Fact]
    public void Twitter_leaves_out_replies_when_they_are_excluded()
    {
        var result = Extract(
            "https://x.com/alice/status/1",
            TweetPage,
            new ExtractorOptions { IncludeReplies = IncludeReplies.None }
        );

        Assert.DoesNotContain("A reply", result.ContentHtml);
    }

    [Fact]
    public void XArticle_extracts_the_article()
    {
        var result = Extract(
            "https://x.com/alice/article/42",
            """
            <div data-testid="twitter-article-title">My article</div>
            <div itemprop="author"><meta itemprop="name" content="Alice"><meta itemprop="additionalName" content="alice"></div>
            <div data-testid="twitterArticleRichTextView">
              <div class="longform-unstyled" data-offset-key="a"><span style="font-weight: bold">Bold</span> text</div>
            </div>
            """
        );

        Assert.Equal("My article", result.Variables!["title"]);
        Assert.Equal("Alice (@alice)", result.Variables["author"]);
        Assert.Equal("42", result.ExtractedContent!["articleId"]);
        Assert.Contains("<p><strong>Bold</strong> text</p>", result.ContentHtml);
        Assert.DoesNotContain("data-offset-key", result.ContentHtml);
    }

    [Fact]
    public void Threads_extracts_the_post_from_a_pagelet()
    {
        var result = Extract(
            "https://www.threads.com/@dana/post/abc",
            """
            <div data-pagelet="threads_post_page_1"><div data-pressable-container>
              <a href="/@dana" role="link">dana</a>
              <time datetime="2026-04-04T00:00:00Z"></time>
              <span dir="auto">First thread post</span>
            </div></div>
            <div data-pagelet="threads_post_page_2"><div data-pressable-container>
              <a href="/@erin" role="link">erin</a>
              <span dir="auto">Nice one</span>
            </div></div>
            """
        );

        Assert.Equal("@dana", result.Variables!["author"]);
        Assert.Equal("2026-04-04", result.Variables["published"]);
        Assert.Equal("First thread post", result.Variables["description"]);
        Assert.Contains("<p>First thread post</p>", result.ContentHtml);
        Assert.Contains("@erin", result.ContentHtml);
    }

    [Fact]
    public void Bluesky_extracts_the_post_and_replies()
    {
        var result = Extract(
            "https://bsky.app/profile/frank.test/post/1",
            """
            <div data-testid="postThreadScreen">
              <div data-testid="postThreadItem-by-frank.test">
                <a aria-label="Frank's avatar" href="/profile/frank.test"></a>
                <div data-word-wrap="1">Hello <a href="/profile/x">@gina.test</a>
                second line</div>
              </div>
              <div data-testid="postThreadItem-by-gina.test">
                <div></div><div data-word-wrap="1">A reply</div>
              </div>
            </div>
            """
        );

        Assert.Equal("Frank", result.Variables!["author"]);
        Assert.Equal("Post by Frank on Bluesky", result.Variables["title"]);
        Assert.Contains("https://bsky.app/profile/gina.test", result.ContentHtml);
        Assert.Contains("A reply", result.ContentHtml);
    }

    [Fact]
    public void LinkedIn_extracts_the_post_and_a_comment()
    {
        var result = Extract(
            "https://www.linkedin.com/posts/x",
            """
            <div role="article" class="feed-shared-update-v2" data-urn="urn:li:activity:1">
              <div class="update-components-actor__title"><span>Hana <span class="visually-hidden">Hana</span></span></div>
              <div class="update-components-text update-components-update-v2__commentary">First paragraph<br><br>Second</div>
              <article class="comments-comment-entity">
                <span class="comments-comment-meta__description-title">Ivo</span>
                <div class="comments-comment-entity__content"><div class="update-components-text">Great</div></div>
                <time class="comments-comment-meta__data">1d</time>
              </article>
            </div>
            """
        );

        Assert.Equal("Hana", result.Variables!["author"]);
        Assert.Equal("urn:li:activity:1", result.ExtractedContent!["postUrn"]);
        Assert.Contains("<p>First paragraph</p>\n<p>Second</p>", result.ContentHtml);
        Assert.Contains("Ivo", result.ContentHtml);
        Assert.Contains("Great", result.ContentHtml);
    }

    [Fact]
    public async Task XOembed_renders_a_tweet_from_FxTwitter_and_falls_back_to_oEmbed()
    {
        var urls = new List<string>();
        DownloadFetch fx = (url, _) =>
        {
            urls.Add(url);
            return Task.FromResult(
                url.StartsWith("https://api.fxtwitter.com/", StringComparison.Ordinal)
                    ? DownloadResponse.Text(
                        """{"tweet":{"text":"Hi there","created_at":"Mon Mar 02 10:00:00 +0000 2026","author":{"screen_name":"jo"},"raw_text":{"text":"Hi 😀 there","facets":[{"type":"italic","indices":[5,10]}]}}}""",
                        "application/json"
                    )
                    : DownloadResponse.Text("", "text/plain")
            );
        };
        var extractor = ExtractorRegistry.FindAsyncExtractor(
            Parse("<p>shell</p>"),
            "https://x.com/jo/status/7",
            null,
            new ExtractorOptions { Fetch = fx }
        );
        Assert.NotNull(extractor);
        Assert.True(extractor!.PrefersAsync());

        var result = await extractor.ExtractAsync();

        Assert.Equal("@jo", result.Variables!["author"]);
        Assert.Equal("Post by @jo on X", result.Variables["title"]);
        Assert.Contains("<p>Hi 😀 <em>there</em></p>", result.ContentHtml);
        Assert.Single(urls);
    }
}
