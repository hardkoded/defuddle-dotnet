// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

using AngleSharp.Html.Parser;
using Defuddle;

namespace Defuddle.Tests;

/// <summary>
/// Tests of the defuddle site extractors for Reddit, Hacker News, Discourse, Mastodon and LWN. Defuddle's own tests are not part
/// of vercel/ai, so these have no upstream <c>it</c> to port.
/// </summary>
public sealed class SiteExtractorsTests
{
    private static ExtractorResult Run(string html, string url, IncludeReplies? replies = null)
    {
        var document = new HtmlParser().ParseDocument(html);
        var extractor = ExtractorRegistry.FindExtractor(
            document,
            url,
            null,
            new ExtractorOptions { IncludeReplies = replies }
        );
        Assert.NotNull(extractor);
        Assert.True(extractor!.CanExtract());
        return extractor.Extract();
    }

    private const string RedditHtml = """
        <html><body><shreddit-post author="alice"><h1>Title here</h1>
        <div slot="text-body"><p>Body text</p></div></shreddit-post>
        <shreddit-comment depth="0" author="bob" score="5" permalink="/r/x/comments/abc/t/c1/" created="2024-03-05T10:00:00Z"><div slot="comment"><p>Hi</p></div></shreddit-comment>
        <shreddit-comment depth="1" author="carol" score="2" created="2024-03-06T10:00:00Z"><div slot="comment"><p>Reply</p></div></shreddit-comment>
        </body></html>
        """;

    [Fact]
    public void RedditExtractsPostAndNestedComments()
    {
        var result = Run(RedditHtml, "https://www.reddit.com/r/x/comments/abc/t/");

        Assert.Equal("Title here", result.Variables!["title"]);
        Assert.Equal("alice", result.Variables["author"]);
        Assert.Equal("r/x", result.Variables["site"]);
        Assert.Equal("Body text", result.Variables["description"]);
        Assert.Equal("abc", result.ExtractedContent!["postId"]);
        Assert.Contains("<p>Body text</p>", result.ContentHtml);
        Assert.Contains("5 points", result.ContentHtml);
        Assert.Contains("https://reddit.com/r/x/comments/abc/t/c1/", result.ContentHtml);
        Assert.Contains("2024-03-06", result.ContentHtml);
        Assert.Contains("<blockquote><div class=\"comment\">", result.ContentHtml);
    }

    [Fact]
    public void RedditOmitsCommentsWhenRepliesAreOff()
    {
        var result = Run(
            RedditHtml,
            "https://www.reddit.com/r/x/comments/abc/t/",
            IncludeReplies.None
        );

        Assert.DoesNotContain("bob", result.ContentHtml);
    }

    [Fact]
    public void RedditExtractsOldRedditComments()
    {
        const string html = """
            <html><body><div class="thing link" data-author="alice" data-subreddit="x"><a class="title">Old title</a>
            <div class="usertext-body"><div class="md"><p>Old body</p></div></div></div>
            <div class="commentarea"><div class="sitetable">
              <div class="thing comment" data-author="bob" data-permalink="/r/x/comments/abc/t/c1/">
                <div class="entry"><div class="tagline"><span class="score unvoted">3 points</span><time datetime="2024-01-02T00:00:00Z"></time></div>
                <div class="usertext-body"><div class="md"><p>Top</p></div></div></div>
                <div class="child"><div class="sitetable">
                  <div class="thing comment" data-author="carol"><div class="entry"><div class="usertext-body"><div class="md"><p>Nested</p></div></div></div></div>
                </div></div>
              </div>
            </div></div></body></html>
            """;

        var result = Run(html, "https://old.reddit.com/r/x/comments/abc/t/");

        Assert.Equal("Old title", result.Variables!["title"]);
        Assert.Equal("x", result.ExtractedContent!["subreddit"]);
        Assert.Contains("3 points", result.ContentHtml);
        Assert.Contains("<p>Nested</p>", result.ContentHtml);
        Assert.Contains("2024-01-02", result.ContentHtml);
    }

    private const string Feed = """
        <feed><entry><id>t3_abc</id><author><name>/u/alice</name></author><title>Feed &amp; title</title><updated>2024-03-05T10:00:00+00:00</updated>
        <link href="https://www.reddit.com/r/x/comments/abc/t/"/><content type="html">&lt;div class=&quot;md&quot;&gt;&lt;p&gt;Feed body&lt;/p&gt;&lt;/div&gt;</content></entry>
        <entry><id>t1_c1</id><author><name>/u/bob</name></author><title>c</title><updated>2024-03-06T10:00:00+00:00</updated>
        <link href="https://www.reddit.com/r/x/comments/abc/t/c1/"/><content type="html">&lt;div class=&quot;md&quot;&gt;&lt;p&gt;A reply&lt;/p&gt;&lt;/div&gt;</content></entry></feed>
        """;

    [Fact]
    public async Task RedditFallsBackToTheAtomFeedWhenOldRedditIsALoginWall()
    {
        var requested = new List<string>();
        var options = new ExtractorOptions
        {
            Fetch = (url, request) =>
            {
                requested.Add(url);
                return Task.FromResult(
                    url.Contains("old.reddit.com", StringComparison.Ordinal)
                        ? DownloadResponse.Text("<html><body>login</body></html>", "text/html")
                        : DownloadResponse.Text(Feed, "application/atom+xml")
                );
            },
        };
        var document = new HtmlParser().ParseDocument("<html><body></body></html>");
        var extractor = ExtractorRegistry.FindPreferredAsyncExtractor(
            document,
            "https://www.reddit.com/r/x/comments/abc/t/",
            null,
            options
        );
        Assert.NotNull(extractor);

        var result = await extractor!.ExtractAsync();

        Assert.Equal(
            [
                "https://old.reddit.com/r/x/comments/abc/t/",
                "https://www.reddit.com/r/x/comments/abc/t/.rss",
            ],
            requested
        );
        Assert.Equal("Feed & title", result.Variables!["title"]);
        Assert.Equal("alice", result.Variables["author"]);
        Assert.Contains("<p>Feed body</p>", result.ContentHtml);
        Assert.Contains("<p>A reply</p>", result.ContentHtml);
    }

    [Fact]
    public async Task RedditFeedFailureThrows()
    {
        var options = new ExtractorOptions
        {
            Fetch = (url, request) => Task.FromResult(new DownloadResponse(429, [])),
        };
        var document = new HtmlParser().ParseDocument("<html><body></body></html>");
        var extractor = ExtractorRegistry.FindAsyncExtractor(
            document,
            "https://www.reddit.com/r/x/comments/abc/t/",
            null,
            options
        );

        var error = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            extractor!.ExtractAsync()
        );
        Assert.Equal("Failed to fetch www.reddit.com: 429", error.Message);
    }

    [Fact]
    public void HackerNewsExtractsAStoryWithComments()
    {
        const string html = """
            <html><body><table><tr><td><table class="fatitem">
            <tr class="athing" id="1"><td class="title"><span class="titleline"><a href="https://example.com/x">Story title</a></span></td></tr>
            <tr><td class="subtext"><span class="score">10 points</span> by <a class="hnuser" href="user?id=alice">alice</a> <span class="age" title="2024-03-05T10:00:00"><a>1 hour ago</a></span></td></tr>
            <tr><td><div class="toptext">Ask text</div></td></tr></table></td></tr>
            <tr class="athing comtr" id="2"><td><table><tr><td class="ind"><img width="0"></td><td><span class="comhead"><a class="hnuser" href="user?id=bob">bob</a> <span class="age" title="2024-03-05T11:00:00"></span></span><div class="comment"><span class="commtext">First</span></div></td></tr></table></td></tr>
            <tr class="athing comtr" id="3"><td><table><tr><td class="ind"><img width="40"></td><td><span class="comhead"><a class="hnuser" href="user?id=carol">carol</a></span><div class="comment"><span class="commtext">Second</span></div></td></tr></table></td></tr>
            </table></body></html>
            """;

        var result = Run(html, "https://news.ycombinator.com/item?id=1");

        Assert.Equal("Story title", result.Variables!["title"]);
        Assert.Equal("alice", result.Variables["author"]);
        Assert.Equal("2024-03-05", result.Variables["published"]);
        Assert.Equal("Story title - by alice on Hacker News", result.Variables["description"]);
        Assert.Equal("1", result.ExtractedContent!["postId"]);
        Assert.Contains("<a href=\"https://example.com/x\" target=\"_blank\">", result.ContentHtml);
        Assert.Contains("<div class=\"post-text\">Ask text</div>", result.ContentHtml);
        Assert.Contains("https://news.ycombinator.com/item?id=2", result.ContentHtml);
        Assert.Contains("First", result.ContentHtml);
        Assert.Contains("Second", result.ContentHtml);
    }

    [Fact]
    public void HackerNewsExtractsAListingPage()
    {
        const string html = """
            <html><head><title>New Links | Hacker News</title></head><body><table>
            <tr class="athing" id="10"><td><span class="titleline"><a href="https://a.test">First</a> <span class="sitebit"><span class="sitestr">a.test</span></span></span></td></tr>
            <tr><td class="subtext"><span class="score">5 points</span> <a class="hnuser" href="user?id=u1">u1</a> <span class="age" title="2024-03-05T10:00:00"></span> <a href="item?id=10">3&nbsp;comments</a></td></tr>
            <tr class="athing" id="11"><td><span class="titleline"><a href="https://b.test">Second</a></span></td></tr>
            <tr><td class="subtext"><a href="item?id=11">discuss</a></td></tr>
            </table><a class="morelink" href="?p=2">More</a></body></html>
            """;

        var result = Run(html, "https://news.ycombinator.com/newest");

        Assert.Equal("New Links", result.Variables!["title"]);
        Assert.Contains("<small>(a.test)</small>", result.ContentHtml);
        Assert.Contains(
            "5 points · by u1 · <a href=\"https://news.ycombinator.com/item?id=10\">3 comments</a>",
            result.ContentHtml
        );
        Assert.Contains("<p><a href=\"?p=2\">More</a></p>", result.ContentHtml);
        Assert.DoesNotContain("discuss", result.ContentHtml);
    }

    [Fact]
    public void HackerNewsExtractsACommentPage()
    {
        const string html = """
            <html><body><table class="fatitem"><tr class="athing" id="5"><td><span class="comhead"><a class="hnuser" href="user?id=dave">dave</a> <span class="age" title="2024-03-07T10:00:00"></span> | <span class="onstory">on: <a>Some story</a></span></span><div class="comment"><span class="commtext">Hello there</span></div></td></tr></table></body></html>
            """;

        var result = Run(html, "https://news.ycombinator.com/item?id=5");

        Assert.Equal("Comment by dave: Hello there", result.Variables!["title"]);
        Assert.Equal("Comment by dave on Hacker News", result.Variables["description"]);
        Assert.Contains("comment-author", result.ContentHtml);
    }

    [Fact]
    public void DiscourseExtractsTheTopicAndReplies()
    {
        const string html = """
            <html><head><meta name="generator" content="Discourse 3.2"><meta property="og:site_name" content="Forum">
            <meta property="article:published_time" content="2024-03-05T10:00:00Z"></head><body>
            <h1 data-topic-id="42"><a class="fancy-title">Topic title</a></h1><span class="badge-category__name">General</span>
            <a class="discourse-tag" data-tag-name="one">one</a><a class="discourse-tag">two</a>
            <div class="topic-post topic-owner"><div class="names"><a data-user-card="alice">Alice</a></div>
              <div class="cooked"><h2>H<a class="anchor"></a></h2><p>Original post</p><div class="cooked-selection-barrier"></div></div></div>
            <div class="topic-post"><div class="names"><a data-user-card="bob">Bob</a></div><a class="post-date" href="/t/x/42/2"><span class="relative-date" data-time="1709632800000"></span></a>
              <button class="like-count">3</button><div class="cooked"><p>A reply</p></div></div>
            </body></html>
            """;

        var result = Run(html, "https://forum.test/t/topic/42");

        Assert.Equal("Topic title", result.Variables!["title"]);
        Assert.Equal("alice", result.Variables["author"]);
        Assert.Equal("Forum", result.Variables["site"]);
        Assert.Equal("2024-03-05", result.Variables["published"]);
        Assert.Equal("HOriginal post", result.Variables["description"]);
        Assert.Equal("42", result.ExtractedContent!["topicId"]);
        Assert.Equal("General", result.ExtractedContent["category"]);
        Assert.Equal("one, two", result.ExtractedContent["tags"]);
        Assert.DoesNotContain("anchor", result.ContentHtml);
        Assert.DoesNotContain("selection-barrier", result.ContentHtml);
        Assert.Contains("3 likes", result.ContentHtml);
        Assert.Contains("https://forum.test/t/x/42/2", result.ContentHtml);
        Assert.Contains("2024-03-05", result.ContentHtml);
    }

    [Fact]
    public void DiscourseIgnoresPagesThatAreNotDiscourse()
    {
        var document = new HtmlParser().ParseDocument(
            "<html><body><div class=\"topic-post\"></div></body></html>"
        );
        var extractor = ExtractorRegistry.FindExtractor(
            document,
            "https://forum.test/t/topic/42",
            null,
            null
        );

        Assert.Null(extractor);
    }

    [Fact]
    public void MastodonExtractsThePostThreadAndReplies()
    {
        const string html = """
            <html><head><meta property="og:site_name" content="Mastodon Social"><meta property="og:published_time" content="2024-03-05T10:00:00Z"></head>
            <body><div id="mastodon">
            <div class="detailed-status__wrapper"><span class="display-name__html">Alice <img class="emojione" alt=":smile:"></span><span class="display-name__account">@alice@m.test</span>
              <div class="status__content"><div class="status__content__text"><p>Hello <span class="invisible">https://</span><span>world</span></p></div></div>
              <div class="media-gallery"><a class="media-gallery__item-thumbnail" href="https://m.test/a.png"><img alt="pic"></a></div></div>
            <div class="status__wrapper"><div class="status" data-id="2"></div><span class="display-name__account">@alice@m.test</span><div class="status__content"><div class="status__content__text"><p>Thread part</p></div></div></div>
            <div class="status__wrapper"><div class="status status--first-in-thread" data-id="3"></div><span class="display-name__html">Bob</span><span class="display-name__account">@bob@o.test</span>
              <a class="status__relative-time" href="/@bob/3"></a><time datetime="2024-03-06T10:00:00Z"></time><div class="status__content"><div class="status__content__text"><p>Reply</p></div></div></div>
            </div></body></html>
            """;

        var result = Run(html, "https://m.test/@alice/1");

        Assert.Equal("Alice :smile:", result.Variables!["author"]);
        Assert.Equal("Post by Alice :smile: on Mastodon Social", result.Variables["title"]);
        Assert.Equal("2024-03-05", result.Variables["published"]);
        Assert.Equal("Hello https://world", result.Variables["description"]);
        Assert.Equal("alice@m.test", result.ExtractedContent!["postAuthor"]);
        Assert.Contains("<p>Hello world</p>", result.ContentHtml);
        Assert.Contains("<img src=\"https://m.test/a.png\" alt=\"pic\" />", result.ContentHtml);
        Assert.Contains("<hr>\n<p>Thread part</p>", result.ContentHtml);
        Assert.Contains("Bob @bob@o.test", result.ContentHtml);
        Assert.Contains("https://m.test/@bob/3", result.ContentHtml);
    }

    [Fact]
    public void MastodonNeedsAMastodonMarker()
    {
        var document = new HtmlParser().ParseDocument(
            "<html><body><div class=\"detailed-status__wrapper\"></div></body></html>"
        );

        Assert.Null(
            ExtractorRegistry.FindExtractor(document, "https://m.test/@alice/1", null, null)
        );
    }

    [Fact]
    public void LwnExtractsTheArticleAndNestedComments()
    {
        const string html = """
            <html><head><meta property="og:description" content="Desc"></head><body>
            <div class="PageHeadline"><h1>Article title</h1></div><div class="Byline">[Posted March 5, 2024 by jake]</div>
            <div class="ArticleText"><main><p>Article body</p><hr><br clear="all">
            <details class="CommentBox"><summary><h3 class="CommentTitle">Re: x</h3><span class="CommentPoster"><a href="/Articles/1/#Comm1"><b>bob</b></a> (Posted March 6, 2024)</span></summary>
              <div class="FormattedComment"><p>Top</p></div>
              <details class="CommentBox"><summary><h3 class="CommentTitle">Re: x</h3><span class="CommentPoster"><b>carol</b> (Posted March 7, 2024)</span></summary><div class="FormattedComment"><p>Nested</p></div></details>
            </details></main></div></body></html>
            """;

        var result = Run(html, "https://lwn.net/Articles/1/");

        Assert.Equal("Article title", result.Variables!["title"]);
        Assert.Equal("jake", result.Variables["author"]);
        Assert.Equal("2024-03-05", result.Variables["published"]);
        Assert.Equal("Desc", result.Variables["description"]);
        Assert.Contains("<p>Article body</p>", result.ContentHtml);
        Assert.DoesNotContain("<hr><br", result.ContentHtml);
        Assert.Contains("<strong>Re: x</strong>", result.ContentHtml);
        Assert.Single(
            System.Text.RegularExpressions.Regex.Matches(
                result.ContentHtml,
                "<strong>Re: x</strong>"
            )
        );
        Assert.Contains("https://lwn.net/Articles/1/#Comm1", result.ContentHtml);
        Assert.Contains("<p>Nested</p>", result.ContentHtml);
        Assert.Contains("2024-03-07", result.ContentHtml);
    }

    [Fact]
    public void RegistryRoutesEachSiteToItsExtractor()
    {
        var document = new HtmlParser().ParseDocument("<html><body></body></html>");

        Assert.IsType<RedditExtractor>(
            ExtractorRegistry.FindAsyncExtractor(
                document,
                "https://www.reddit.com/r/x/comments/a/t/",
                null,
                null
            )
        );
        Assert.Null(
            ExtractorRegistry.FindExtractor(document, "https://lwn.net/Articles/1/", null, null)
        );
    }
}
