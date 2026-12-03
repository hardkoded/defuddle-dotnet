// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

using System.Net;
using System.Net.Http;
using System.Text;
using static Defuddle.Tests.TwitterLinkedom.TwitterPages;

namespace Defuddle.Tests.TwitterLinkedom;

public sealed class TwitterExtractorMarkupResilienceTests
{
    private const string Url = "https://x.com/examplename/status/1001";

    // Failing the fetch keeps the tests hermetic and forces the DOM extraction path under test.
    private static async Task<DefuddleResponse> ParseAsync(string body, HttpClient? client = null)
    {
        using var offline = TestHelpers.OfflineClient();
        var options = new DefuddleOptions { Url = Url, HttpClient = client ?? offline };
        return await new DefuddleParser(Page(body), options).ParseAsync();
    }

    [Fact]
    public async Task CurrentMarkupPostHeadingAboveAConversationSection()
    {
        var result = await ParseAsync(
            $"""
            <div aria-label="Timeline: Conversation">
                <div><h2>Post</h2></div>
                <section>
                    <div>{Main}{SelfReply}{Reply}</div>
                </section>
            </div>
            """
        );

        Assert.Contains("twitter post", result.Content);
        Assert.Equal("@examplename", result.Author);

        // Main tweet and self-reply are post content; the other person is a reply.
        Assert.Contains("Durable formats outlast the apps that read them.", result.Content);
        Assert.Contains("A follow-up in the same thread.", result.Content);
        Assert.Contains("A reply from someone else.", result.Content);
    }

    [Fact]
    public async Task LegacyMarkupTrailingDiscoverMoreSectionIsExcluded()
    {
        var result = await ParseAsync(
            $"""
            <div aria-label="Timeline: Conversation">
                {Main}{SelfReply}{Reply}
                <div>
                    <section><h2>Discover more</h2>{Discover}</section>
                </div>
            </div>
            """
        );

        Assert.Contains("twitter post", result.Content);
        Assert.Contains("Durable formats outlast the apps that read them.", result.Content);
        Assert.Contains("A reply from someone else.", result.Content);
        Assert.DoesNotContain("Promoted content past the boundary.", result.Content);
    }

    [Fact]
    public async Task NoBoundarySectionAtAllEveryTweetIsKept()
    {
        var result = await ParseAsync(
            $"""<div aria-label="Timeline: Conversation">{Main}{SelfReply}{Reply}</div>"""
        );

        Assert.Contains("Durable formats outlast the apps that read them.", result.Content);
        Assert.Contains("A follow-up in the same thread.", result.Content);
        Assert.Contains("A reply from someone else.", result.Content);
    }

    [Fact]
    public async Task HandleSurvivesAReorderedNameBlock()
    {
        // Verified badge link first, handle as plain text rather than a link:
        // links[1] would have returned the badge and broken thread detection.
        const string reordered = """
            <div data-testid="cellInnerDiv">
                <article data-testid="tweet">
                    <div data-testid="User-Name">
                        <a href="/i/verified-badge"><span>Verified</span></a>
                        <a href="/examplename"><span>Example Name</span></a>
                        <span>@examplename</span>
                        <a href="/examplename/status/1005"><time datetime="2026-01-02T05:04:05.000Z">Jan 2</time></a>
                    </div>
                    <div data-testid="tweetText">Second post in the thread.</div>
                </article>
            </div>
            """;

        var result = await ParseAsync(
            $"""<div aria-label="Timeline: Conversation">{Main}{reordered}{Reply}</div>"""
        );

        Assert.Equal("@examplename", result.Author);

        // Must land in post content, not in the comments block.
        Assert.True(
            result.Content.IndexOf("Second post in the thread.", StringComparison.Ordinal)
                < result.Content.IndexOf("twitter comments", StringComparison.Ordinal)
        );
    }

    [Fact]
    public async Task DomThreadWinsOverTheAsyncSingleTweetPathEvenDetached()
    {
        // The async fetch succeeds here: the DOM still has to win because it is richer.
        using var singleTweet = new HttpClient(new SingleTweetHandler());

        var result = await ParseAsync(
            $"""<div aria-label="Timeline: Conversation">{Main}{SelfReply}{Reply}</div>""",
            singleTweet
        );

        Assert.Contains("A follow-up in the same thread.", result.Content);
        Assert.Contains("A reply from someone else.", result.Content);
        Assert.Contains("twitter comments", result.Content);
    }

    [Fact]
    public async Task FallsBackToASingleTweetWhenThereIsNoTimeline()
    {
        var result = await ParseAsync(
            $"<div>{Tweet("examplename", "Example Name", "A single tweet with no surrounding timeline.", "1001")}</div>"
        );

        Assert.Contains("twitter post", result.Content);
        Assert.Contains("A single tweet with no surrounding timeline.", result.Content);
        Assert.Equal("@examplename", result.Author);
    }

    private sealed class SingleTweetHandler : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken
        )
        {
            if (request.RequestUri!.Host != "api.fxtwitter.com")
            {
                return Task.FromResult(new HttpResponseMessage(HttpStatusCode.NotFound));
            }

            var body = """
                {"code":200,"tweet":{"text":"Durable formats outlast the apps that read them.","author":{"name":"Example Name","screen_name":"examplename"}}}
                """;
            return Task.FromResult(
                new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new StringContent(body, Encoding.UTF8, "application/json"),
                }
            );
        }
    }
}
