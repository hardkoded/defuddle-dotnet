// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

using AngleSharp.Html.Parser;

namespace Defuddle.Tests.RedditFeed;

// "reddit feed fallback". A response carries no final URL here, so the login wall is told apart by its missing post.
public sealed class RedditFeedFallbackTests
{
    private const string LoginHtml =
        """<html><head><title>Welcome to Reddit</title></head><body><form id="login"></form></body></html>""";

    private static string Feed(
        string postId,
        params (string Id, string Author, string Body)[] comments
    )
    {
        var entries = string.Concat(
            comments.Select(c =>
                $"""
                    <entry>
                        <author><name>/u/{c.Author}</name><uri>https://www.reddit.com/user/{c.Author}</uri></author>
                        <content type="html">&lt;!-- SC_OFF --&gt;&lt;div class="md"&gt;&lt;p&gt;{c.Body}&lt;/p&gt;&lt;/div&gt;&lt;!-- SC_ON --&gt;</content>
                        <id>t1_{c.Id}</id>
                        <link href="https://www.reddit.com/r/testsub/comments/{postId}/a_post/{c.Id}/"/>
                        <updated>2026-07-20T10:00:00+00:00</updated>
                        <title>/u/{c.Author} on A post title</title>
                    </entry>
                    """
            )
        );

        return $"""
            <?xml version="1.0" encoding="UTF-8"?>
            <feed xmlns="http://www.w3.org/2005/Atom">
                <title>A post title : testsub</title>
                <entry>
                    <author><name>/u/postauthor</name><uri>https://www.reddit.com/user/postauthor</uri></author>
                    <content type="html">&lt;!-- SC_OFF --&gt;&lt;div class="md"&gt;&lt;p&gt;The original post body.&lt;/p&gt;&lt;/div&gt;&lt;!-- SC_ON --&gt;</content>
                    <id>t3_{postId}</id>
                    <link href="https://www.reddit.com/r/testsub/comments/{postId}/a_post/"/>
                    <updated>2026-07-20T09:00:00+00:00</updated>
                    <title>A post title</title>
                </entry>{entries}
            </feed>
            """;
    }

    // Mirrors Reddit today: old.reddit.com redirects to /login/, the feed serves content.
    private static DownloadFetch RedditFetch(
        string postId,
        List<(string Url, DownloadRequest Request)> calls,
        params (string Id, string Author, string Body)[] comments
    ) =>
        (url, request) =>
        {
            calls.Add((url, request));
            if (url.Contains("old.reddit.com"))
            {
                return Task.FromResult(DownloadResponse.Text(LoginHtml));
            }

            return url.Contains(".rss")
                ? Task.FromResult(DownloadResponse.Text(Feed(postId, comments)))
                : throw new InvalidOperationException($"unexpected request: {url}");
        };

    private static RedditExtractor ExtractorFor(
        string postId,
        DownloadFetch fetch,
        IncludeReplies? replies = null
    ) =>
        new(
            new HtmlParser().ParseDocument(
                "<html><body><shreddit-post></shreddit-post></body></html>"
            ),
            $"https://www.reddit.com/r/testsub/comments/{postId}/a_post/",
            null,
            new ExtractorOptions { Fetch = fetch, IncludeReplies = replies }
        );

    [Fact]
    public async Task FallsBackToTheFeedWhenOldRedditComServesALoginWall()
    {
        var fetch = RedditFetch(
            "aaa001",
            [],
            ("c1", "commenter_one", "MARKER_FIRST_COMMENT"),
            ("c2", "commenter_two", "MARKER_SECOND_COMMENT")
        );
        var result = await ExtractorFor("aaa001", fetch).ExtractAsync();

        Assert.Equal("A post title", result.Variables!["title"]);
        Assert.Equal("postauthor", result.Variables["author"]);
        Assert.Equal("r/testsub", result.Variables["site"]);
        Assert.Contains("The original post body.", result.Content);
        Assert.Contains("MARKER_FIRST_COMMENT", result.Content);
        Assert.Contains("MARKER_SECOND_COMMENT", result.Content);
        Assert.Contains("commenter_one", result.Content);
        // The escaped markup in the feed must survive as real HTML, not text.
        Assert.DoesNotContain("&lt;p&gt;", result.Content);
    }

    [Fact]
    public async Task IncludeRepliesFalseDropsFeedComments()
    {
        var fetch = RedditFetch("aaa002", [], ("c1", "commenter_one", "MARKER_COMMENT"));

        var result = await ExtractorFor("aaa002", fetch, IncludeReplies.None).ExtractAsync();

        Assert.Contains("The original post body.", result.Content);
        Assert.DoesNotContain("MARKER_COMMENT", result.Content);
    }

    [Fact]
    public async Task PrefersOldRedditComWhenItReturnsRealContent()
    {
        // An authenticated options.fetch still reaches the post, which carries scores and nesting the feed lacks.
        var calls = 0;
        DownloadFetch fetch = (url, request) =>
        {
            calls++;
            return url.Contains("old.reddit.com")
                ? Task.FromResult(
                    DownloadResponse.Text(
                        """
                        <html><body>
                            <div class="thing link" data-author="postauthor" data-subreddit="testsub">
                                <a class="title" href="/x">A post title</a>
                                <div class="usertext-body"><div class="md"><p>OLD_REDDIT_BODY</p></div></div>
                            </div>
                        </body></html>
                        """
                    )
                )
                : throw new InvalidOperationException($"feed should not be requested: {url}");
        };

        var result = await ExtractorFor("aaa003", fetch).ExtractAsync();

        Assert.Contains("OLD_REDDIT_BODY", result.Content);
        Assert.Equal(1, calls);
    }

    [Fact]
    public async Task RepeatedExtractionIssuesOneRequestPerUrl()
    {
        // ParseAsync tries two finders and the CLI reparses with a bot UA, so the extractor is constructed up to four
        // times for one user-facing parse. The cache only covers the default path.
        var calls = new List<(string Url, DownloadRequest Request)>();
        var fetch = RedditFetch("aaa004", calls, ("c1", "commenter_one", "MARKER"));

        for (var i = 0; i < 4; i++)
        {
            var extractor = new RedditExtractor(
                new HtmlParser().ParseDocument(
                    "<html><body><shreddit-post></shreddit-post></body></html>"
                ),
                "https://www.reddit.com/r/testsub/comments/aaa004/a_post/",
                null,
                new ExtractorOptions { DefaultFetch = fetch }
            );
            var result = await extractor.ExtractAsync();
            Assert.Contains("MARKER", result.Content);
        }

        Assert.Single(calls, c => c.Url.Contains(".rss"));
        Assert.Single(calls, c => c.Url.Contains("old.reddit.com"));
    }

    [Fact]
    public async Task ACallerSuppliedFetchBypassesTheSharedCache()
    {
        // The cache is keyed by URL alone, so reusing it across callers would let an authenticated response and an
        // anonymous one be served to each other.
        var calls = new List<(string Url, DownloadRequest Request)>();
        var fetch = RedditFetch("aaa008", calls, ("c1", "commenter_one", "MARKER"));

        await ExtractorFor("aaa008", fetch).ExtractAsync();
        await ExtractorFor("aaa008", fetch).ExtractAsync();

        Assert.Equal(2, calls.Count(c => c.Url.Contains(".rss")));
    }

    [Fact]
    public async Task AlwaysSendsANonEmptyUserAgent()
    {
        // Reddit 403s requests with no User-Agent.
        var calls = new List<(string Url, DownloadRequest Request)>();
        var fetch = RedditFetch("aaa006", calls, ("c1", "commenter_one", "MARKER"));
        await ExtractorFor("aaa006", fetch).ExtractAsync();

        Assert.NotEmpty(calls);
        Assert.All(calls, c =>
            Assert.False(string.IsNullOrEmpty(c.Request.Headers.Get("User-Agent")))
        );
    }

    [Fact]
    public async Task AsksTheFeedURLForAFeed()
    {
        var calls = new List<(string Url, DownloadRequest Request)>();
        var fetch = RedditFetch("aaa007", calls);
        await ExtractorFor("aaa007", fetch).ExtractAsync();

        var feedCall = calls.First(c => c.Url.Contains(".rss"));
        Assert.Contains("atom", feedCall.Request.Headers.Get("Accept"));
    }

    [Fact]
    public async Task SurfacesTheFeedStatusWhenRedditBlocksTheRequest()
    {
        DownloadFetch fetch = (url, request) =>
            Task.FromResult(
                url.Contains("old.reddit.com")
                    ? DownloadResponse.Text(LoginHtml)
                    : new DownloadResponse(429, [])
            );

        var error = await Assert.ThrowsAnyAsync<Exception>(() =>
            ExtractorFor("aaa005", fetch).ExtractAsync()
        );
        Assert.Contains("Failed to fetch www.reddit.com: 429", error.Message);
    }
}
