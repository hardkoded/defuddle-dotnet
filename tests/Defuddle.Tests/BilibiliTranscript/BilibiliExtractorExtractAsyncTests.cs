// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

using AngleSharp.Html.Parser;

namespace Defuddle.Tests.BilibiliTranscript;

// The cache and header tests of "BilibiliExtractor — extractAsync".
public sealed class BilibiliExtractorExtractAsyncTests
{
    private const string Subtitles =
        """{"code":0,"data":{"subtitle":{"subtitles":[{"lan":"zh-CN","subtitle_url":"//aisubtitle.hdslb.com/bfs/ai_subtitle/test.json"}]}}}""";

    private static BilibiliExtractor CreateExtractor(string bvid, DownloadFetch fetch) =>
        new(
            new HtmlParser().ParseDocument("<html><body></body></html>"),
            "https://www.bilibili.com/video/" + bvid,
            null,
            new ExtractorOptions { Fetch = fetch }
        );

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
    public async Task Does_not_cache_a_failed_transcript_lookup()
    {
        var hasTracks = false;
        var fetch = Fetch(() => hasTracks, []);

        var first = await CreateExtractor("BV1RETRY", fetch).ExtractAsync();
        Assert.DoesNotContain("transcript", first.Variables!.Keys);

        hasTracks = true;
        var second = await CreateExtractor("BV1RETRY", fetch).ExtractAsync();
        Assert.Contains("你好", second.Variables!["transcript"]);
    }

    [Fact]
    public async Task Does_not_send_a_User_Agent_header()
    {
        var requests = new List<DownloadRequest>();

        var result = await CreateExtractor("BV1NOUA", Fetch(() => true, requests)).ExtractAsync();

        Assert.Contains("你好", result.Variables!["transcript"]);
        Assert.Equal(3, requests.Count);
        Assert.All(requests, request => Assert.Null(request.Headers.Get("User-Agent")));
    }
}
