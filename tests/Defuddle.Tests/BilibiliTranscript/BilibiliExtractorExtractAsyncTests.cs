// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

using static Defuddle.Tests.BilibiliTranscript.BilibiliTestHelpers;

namespace Defuddle.Tests.BilibiliTranscript;

/// <summary>
/// Maps to <c>describe('BilibiliExtractor — extractAsync')</c> in <c>tests/bilibili-transcript.test.ts</c>. Upstream mocks
/// private methods; these tests answer their requests instead.
/// </summary>
public sealed class BilibiliExtractorExtractAsyncTests
{
    private const string Subtitles =
        """{"code":0,"data":{"subtitle":{"subtitles":[{"lan":"zh-CN","subtitle_url":"//aisubtitle.hdslb.com/bfs/ai_subtitle/test.json"}]}}}""";

    private static BilibiliExtractor ExtractorFor(string bvid, DownloadFetch fetch) =>
        CreateExtractor(
            "https://www.bilibili.com/video/" + bvid,
            new ExtractorOptions { Fetch = fetch }
        );

    [Fact]
    public async Task ReturnsResultWithTranscriptFromMockedApi()
    {
        DownloadFetch fetch = (url, _) =>
            Task.FromResult(
                DownloadResponse.Text(
                    url.Contains("/x/web-interface/view")
                        ? """{"code":0,"data":{"bvid":"BV1nNkFBMEDS","aid":123,"title":"Test Video","desc":"Desc","pic":"https://i0.hdslb.com/cover.jpg","pubdate":1700000000,"owner":{"name":"TestAuthor"},"pages":[{"cid":456,"page":1,"part":"Part 1","duration":120}]}}"""
                    : url.Contains("/x/player/") ? Subtitles
                    : """{"body":[{"from":0,"to":1,"content":"你好世界"}]}"""
                )
            );

        var result = await ExtractorFor("BV1nNkFBMEDS", fetch).ExtractAsync();

        Assert.Equal("Test Video", result.Variables!["title"]);
        Assert.Equal("TestAuthor", result.Variables["author"]);
        Assert.Equal("Bilibili", result.Variables["site"]);
        Assert.Contains("你好世界", result.Variables["transcript"]);
        Assert.Equal("zh-CN", result.Variables["language"]);
        Assert.Contains("<iframe", result.Content);
        Assert.Contains("player.bilibili.com", result.Content);
    }

    [Fact]
    public async Task ReturnsResultWithoutTranscriptWhenNoTracks()
    {
        DownloadFetch fetch = (url, _) =>
            Task.FromResult(
                DownloadResponse.Text(
                    url.Contains("/x/web-interface/view")
                        ? """{"code":0,"data":{"bvid":"BV1DIFFERENT","aid":999,"title":"No Sub","owner":{"name":"Auth"},"pages":[{"cid":789,"page":1}]}}"""
                        : """{"code":0,"data":{}}"""
                )
            );

        var result = await ExtractorFor("BV1DIFFERENT", fetch).ExtractAsync();

        Assert.Equal("No Sub", result.Variables!["title"]);
        Assert.DoesNotContain("transcript", result.Variables.Keys);
    }

    [Fact]
    public async Task ReturnsEmptyResultWhenFetchViewDataFails()
    {
        DownloadFetch fetch = (_, _) => Task.FromResult(new DownloadResponse(500, null));

        var result = await ExtractorFor("BV1nNkFBMEDS", fetch).ExtractAsync();

        Assert.True(
            !result.Variables!.TryGetValue("title", out var title) || string.IsNullOrEmpty(title)
        );
        Assert.DoesNotContain("transcript", result.Variables.Keys);
    }

    [Fact]
    public void PrefersAsyncReturnsTrue() => Assert.True(CreateExtractor().PrefersAsync());

    [Fact]
    public void ExtractReturnsResultWithoutTranscriptSyncPath()
    {
        var result = CreateExtractor().Extract();

        Assert.NotNull(result.Content);
    }

    private static DownloadFetch Fetch(Func<bool> hasTracks, List<DownloadRequest> requests) =>
        (url, request) =>
        {
            requests.Add(request);
            var body =
                url.Contains("/x/web-interface/view")
                    ? """{"code":0,"data":{"aid":1,"title":"T","pages":[{"cid":2,"page":1}]}}"""
                : url.Contains("/x/player/")
                    ? hasTracks() ? Subtitles
                        : """{"code":0,"data":{}}"""
                : """{"body":[{"from":0,"to":1,"content":"你好"}]}""";
            return Task.FromResult(DownloadResponse.Text(body));
        };

    [Fact]
    public async Task DoesNotCacheAFailedTranscriptLookup()
    {
        var hasTracks = false;
        var fetch = Fetch(() => hasTracks, []);

        var first = await ExtractorFor("BV1RETRY", fetch).ExtractAsync();
        Assert.DoesNotContain("transcript", first.Variables!.Keys);

        hasTracks = true;
        var second = await ExtractorFor("BV1RETRY", fetch).ExtractAsync();
        Assert.Contains("你好", second.Variables!["transcript"]);
    }

    [Fact]
    public async Task DoesNotSendAUserAgentHeader()
    {
        var requests = new List<DownloadRequest>();

        var result = await ExtractorFor("BV1NOUA", Fetch(() => true, requests)).ExtractAsync();

        Assert.Contains("你好", result.Variables!["transcript"]);
        Assert.Equal(3, requests.Count);
        Assert.All(requests, request => Assert.Null(request.Headers.Get("User-Agent")));
    }
}
