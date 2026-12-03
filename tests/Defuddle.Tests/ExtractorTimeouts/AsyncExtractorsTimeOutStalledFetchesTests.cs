// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

using System.Collections.Concurrent;
using System.Net.Http;

namespace Defuddle.Tests.ExtractorTimeouts;

/// <summary>
/// Maps to <c>describe('async extractors time out stalled fetches')</c> in <c>tests/extractor-timeouts.test.ts</c>. Upstream
/// mocks <c>AbortSignal.timeout</c>; these tests wait for the real time limits.
/// </summary>
public sealed class AsyncExtractorsTimeOutStalledFetchesTests
{
    [Fact]
    public async Task C2Wiki()
    {
        const string url = "https://wiki.c2.com/?HarborPattern";
        var handler = new StalledHandler();

        await ParseAsync(
            "<html><head><title>Harbor Pattern</title></head><body><p>Loading the page.</p></body></html>",
            url,
            handler
        );

        Assert.Contains(handler.Requests, request =>
            request.Url.Contains("c2.com/wiki/remodel/pages/HarborPattern")
        );
        Assert.All(handler.Requests, request => Assert.True(request.CanBeCanceled));
    }

    [Fact]
    public async Task XFxTwitterAndOEmbed()
    {
        const string url = "https://x.com/sam/status/1234567890";
        var handler = new StalledHandler();

        await ParseAsync(
            "<html><head><title>X</title></head><body><div id=\"react-root\"></div></body></html>",
            url,
            handler
        );

        Assert.Contains(handler.Requests, request => request.Url.Contains("api.fxtwitter.com"));
        Assert.Contains(handler.Requests, request =>
            request.Url.Contains("publish.twitter.com/oembed")
        );
        Assert.All(handler.Requests, request => Assert.True(request.CanBeCanceled));
    }

    private static async Task ParseAsync(string html, string url, StalledHandler handler)
    {
        using var client = new HttpClient(handler) { Timeout = Timeout.InfiniteTimeSpan };
        var parse = TestHelpers.DefuddleAsync(
            html,
            url,
            new DefuddleOptions { HttpClient = client }
        );

        Assert.Same(parse, await Task.WhenAny(parse, Task.Delay(TimeSpan.FromSeconds(60))));
        await parse;
    }

    // A server that accepts the request and never answers, so only the time limit ends it.
    private sealed class StalledHandler : HttpMessageHandler
    {
        public ConcurrentQueue<(string Url, bool CanBeCanceled)> Requests { get; } = new();

        protected override async Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken
        )
        {
            Requests.Enqueue((request.RequestUri!.AbsoluteUri, cancellationToken.CanBeCanceled));
            await Task.Delay(Timeout.Infinite, cancellationToken);
            throw new InvalidOperationException("unreachable");
        }
    }
}
