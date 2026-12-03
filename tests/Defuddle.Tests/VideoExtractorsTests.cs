// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

using AngleSharp.Dom;
using AngleSharp.Html.Parser;
using Defuddle;

namespace Defuddle.Tests;

/// <summary>
/// Tests of the defuddle YouTube and Bilibili extractors (<c>extractors/youtube</c>, <c>extractors/bilibili</c>,
/// <c>utils/transcript</c>). Defuddle's own tests are not part of vercel/ai, so these have no upstream <c>it</c> to port.
/// </summary>
public sealed class VideoExtractorsTests
{
    private const string YoutubeUrl = "https://www.youtube.com/watch?v=abc123";
    private const string BilibiliUrl = "https://www.bilibili.com/video/BV1xx411c7mD?p=2";

    private static IDocument Parse(string html) => new HtmlParser().ParseDocument(html);

    private static DownloadFetch Fetch(Func<string, DownloadRequest, DownloadResponse> handler) =>
        (url, request) => Task.FromResult(handler(url, request));

    private static ExtractorOptions Options(DownloadFetch fetch, string? language = null) =>
        new() { Fetch = fetch, Language = language };

    private static string YoutubePage(string extra = "") =>
        $$"""
            <html><head>
            <script type="application/ld+json">{"@type":"VideoObject","@id":"https://www.youtube.com/watch?v=abc123","name":"A title","description":"Line one\n<b>two</b>","uploadDate":"2024-01-02","thumbnailUrl":["https://i.ytimg.com/a.jpg"],"author":"LD Author"}</script>
            {{extra}}
            </head><body></body></html>
            """;

    [Fact]
    public void Registry_finds_the_youtube_and_bilibili_extractors()
    {
        var document = Parse("<html></html>");
        Assert.IsType<YoutubeExtractor>(
            ExtractorRegistry.FindExtractor(document, YoutubeUrl, null, null)
        );
        Assert.IsType<YoutubeExtractor>(
            ExtractorRegistry.FindExtractor(document, "https://youtu.be/abc123", null, null)
        );
        Assert.IsType<BilibiliExtractor>(
            ExtractorRegistry.FindExtractor(document, BilibiliUrl, null, null)
        );
        // A Bilibili page without a BV id cannot be extracted.
        Assert.Null(
            ExtractorRegistry.FindExtractor(document, "https://www.bilibili.com/", null, null)
        );
    }

    [Fact]
    public void Youtube_builds_the_embed_description_and_variables_from_the_page()
    {
        var extractor = new YoutubeExtractor(Parse(YoutubePage()), YoutubeUrl, null, null);

        var result = extractor.Extract();

        Assert.Contains("https://www.youtube.com/embed/abc123", result.ContentHtml);
        Assert.Contains("<p>Line one<br>&lt;b&gt;two&lt;/b&gt;</p>", result.ContentHtml);
        Assert.Equal("A title", result.Variables!["title"]);
        Assert.Equal("LD Author", result.Variables["author"]);
        Assert.Equal("YouTube", result.Variables["site"]);
        Assert.Equal("https://i.ytimg.com/a.jpg", result.Variables["image"]);
        Assert.Equal("2024-01-02", result.Variables["published"]);
        Assert.Equal("abc123", result.ExtractedContent!["videoId"]);
        Assert.DoesNotContain("transcript", result.Variables.Keys);
    }

    [Fact]
    public void Youtube_reads_a_transcript_that_the_page_already_renders()
    {
        const string transcript = """
            <ytd-engagement-panel-section-list-renderer target-id="engagement-panel-searchable-transcript">
            <div id="segments-container">
            <ytd-transcript-segment-renderer><div class="segment-timestamp">0:05</div><div class="segment-text">Hello there.</div></ytd-transcript-segment-renderer>
            <ytd-transcript-segment-renderer><div class="segment-timestamp">1:02:03</div><div class="segment-text">Second sentence.</div></ytd-transcript-segment-renderer>
            </div></ytd-engagement-panel-section-list-renderer>
            """;
        var page = YoutubePage().Replace("</body>", transcript + "</body>");
        var extractor = new YoutubeExtractor(Parse(page), YoutubeUrl, null, null);

        var result = extractor.Extract();

        Assert.Equal(
            "**0:05** · Hello there.\n**1:02:03** · Second sentence.",
            result.Variables!["transcript"]
        );
        Assert.Contains("<div class=\"youtube transcript\">", result.ContentHtml);
        Assert.Contains("data-timestamp=\"3723\">1:02:03</span>", result.ContentHtml);
    }

    [Fact]
    public async Task Youtube_fetches_the_caption_track_of_the_player_response()
    {
        var calls = new List<string>();
        var fetch = Fetch(
            (url, request) =>
            {
                calls.Add(url);
                if (url.Contains("/youtubei/v1/player"))
                {
                    return DownloadResponse.Text(
                        """{"captions":{"playerCaptionsTracklistRenderer":{"captionTracks":[{"baseUrl":"https://www.youtube.com/api/timedtext?v=abc123&lang=fr","languageCode":"fr"},{"baseUrl":"https://www.youtube.com/api/timedtext?v=abc123&lang=en","languageCode":"en"}]}}}"""
                    );
                }

                if (url.Contains("/youtubei/v1/next"))
                {
                    return DownloadResponse.Text(
                        """{"engagementPanels":[{"engagementPanelSectionListRenderer":{"content":{"macroMarkersListRenderer":{"contents":[{"macroMarkersListItemRenderer":{"title":{"simpleText":"Intro"},"timeDescription":{"simpleText":"0:00"}}}]}}}}]}"""
                    );
                }

                return DownloadResponse.Text(
                    """<transcript><text start="1.5" dur="2">Fish &amp; chips.</text><text start="4" dur="2">Second &#39;one&#39;.</text></transcript>"""
                );
            }
        );
        var extractor = new YoutubeExtractor(
            Parse(YoutubePage()),
            YoutubeUrl,
            null,
            Options(fetch, "en")
        );

        var result = await extractor.ExtractAsync();

        Assert.Equal("en", result.Variables!["language"]);
        Assert.Contains("lang=en", calls.Single(c => c.Contains("timedtext")));
        Assert.Equal(
            "### Intro\n\n**0:01** · Fish & chips.\n**0:04** · Second 'one'.",
            result.Variables["transcript"]
        );
    }

    [Fact]
    public async Task Youtube_ignores_a_caption_track_outside_youtube_com()
    {
        var fetch = Fetch(
            (url, _) =>
                url.Contains("/youtubei/v1/player")
                    ? DownloadResponse.Text(
                        """{"captions":{"playerCaptionsTracklistRenderer":{"captionTracks":[{"baseUrl":"https://evil.test/timedtext","languageCode":"en"}]}}}"""
                    )
                    : throw new InvalidOperationException("Unexpected fetch of " + url)
        );
        var extractor = new YoutubeExtractor(
            Parse(YoutubePage()),
            YoutubeUrl,
            null,
            Options(fetch)
        );

        var result = await extractor.ExtractAsync();

        Assert.DoesNotContain("transcript", result.Variables!.Keys);
    }

    [Fact]
    public async Task Youtube_surfaces_a_caller_cancel()
    {
        using var cancellation = new CancellationTokenSource();
        var fetch = Fetch(
            (_, _) =>
            {
                cancellation.Cancel();
                throw new OperationCanceledException(cancellation.Token);
            }
        );
        var extractor = new YoutubeExtractor(
            Parse(YoutubePage()),
            YoutubeUrl,
            null,
            Options(fetch)
        );

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            extractor.ExtractAsync(cancellation.Token)
        );
    }

    [Fact]
    public async Task Youtube_groups_speaker_turns_of_a_srv3_transcript()
    {
        var fetch = Fetch(
            (url, _) =>
                url.Contains("/youtubei/v1/player")
                    ? DownloadResponse.Text(
                        """{"captions":{"playerCaptionsTracklistRenderer":{"captionTracks":[{"baseUrl":"https://www.youtube.com/api/timedtext?v=abc123","languageCode":"en"}]}}}"""
                    )
                : url.Contains("/youtubei/v1/next") ? DownloadResponse.Text("{}")
                : DownloadResponse.Text(
                    """<timedtext><body><p t="1000" d="1000"><s>&gt;&gt; How are you?</s></p><p t="3000" d="1000"><s>&gt;&gt; Fine, thanks.</s></p></body></timedtext>"""
                )
        );
        var extractor = new YoutubeExtractor(
            Parse(YoutubePage()),
            YoutubeUrl,
            null,
            Options(fetch)
        );

        var result = await extractor.ExtractAsync();

        Assert.Equal(
            "**0:01** · How are you?\n\n**0:03** · Fine, thanks.",
            result.Variables!["transcript"]
        );
        Assert.Contains("class=\"transcript-segment speaker-0\"", result.ContentHtml);
        Assert.Contains("class=\"transcript-segment speaker-1\"", result.ContentHtml);
    }

    [Fact]
    public void Transcript_formats_timestamps_and_places_chapters_before_their_segments()
    {
        Assert.Equal("0:09", DefuddleTranscript.FormatTimestamp(9.9));
        Assert.Equal("1:01:01", DefuddleTranscript.FormatTimestamp(3661));

        var built = DefuddleTranscript.BuildTranscript(
            "youtube",
            [
                new TranscriptSegment { Start = 1, Text = "a <b>" },
                new TranscriptSegment { Start = 70, Text = "c" },
            ],
            [
                new TranscriptChapter { Title = "Two", Start = 60 },
                new TranscriptChapter { Title = "One", Start = 0 },
            ]
        );

        Assert.Equal("### One\n\n**0:01** · a <b>\n\n### Two\n\n**1:10** · c", built.Text);
        Assert.Contains("<h3>One</h3>\n<p class=\"transcript-segment\">", built.Html);
        Assert.Contains("a &lt;b&gt;", built.Html);
    }

    private static DownloadFetch BilibiliFetch(List<string> calls) =>
        Fetch(
            (url, _) =>
            {
                calls.Add(url);
                if (url.Contains("/x/web-interface/view"))
                {
                    return DownloadResponse.Text(
                        """{"code":0,"data":{"aid":42,"title":"视频","desc":"d","pic":"https://i0.hdslb.com/p.jpg","pubdate":1700000000,"owner":{"name":"Up"},"pages":[{"cid":1,"part":"P1"},{"cid":2,"part":"P2"}]}}"""
                    );
                }

                if (url.Contains("/x/player/wbi/v2"))
                {
                    return DownloadResponse.Text(
                        """{"code":0,"data":{"subtitle":{"subtitles":[{"lan":"en","subtitle_url":"//i0.hdslb.com/en.json","id":2},{"lan":"zh-CN","subtitle_url":"//i0.hdslb.com/zh.json","id":1}]}}}"""
                    );
                }

                return url.Contains("zh.json")
                    ? DownloadResponse.Text(
                        """{"body":[{"from":1.5,"to":2,"content":"你好"},{"from":2.5,"to":3,"content":"世界"},{"from":60,"to":61,"content":"Next"}]}"""
                    )
                    : throw new InvalidOperationException("Unexpected fetch of " + url);
            }
        );

    [Fact]
    public async Task Bilibili_fetches_the_subtitles_of_the_requested_page()
    {
        var calls = new List<string>();
        var extractor = new BilibiliExtractor(
            Parse("<html></html>"),
            BilibiliUrl,
            null,
            Options(BilibiliFetch(calls))
        );

        var result = await extractor.ExtractAsync();

        Assert.Equal("视频", result.Variables!["title"]);
        Assert.Equal("Up", result.Variables["author"]);
        Assert.Equal("P2", result.Variables["part"]);
        Assert.Equal("2023-11-14T22:13:20.000Z", result.Variables["published"]);
        Assert.Equal("zh-CN", result.Variables["language"]);
        Assert.Equal("**0:01** · 你好世界\n\n**1:00** · Next", result.Variables["transcript"]);
        Assert.Equal("2", result.ExtractedContent!["cid"]);
        Assert.Contains(
            "player.bilibili.com/player.html?bvid=BV1xx411c7mD&page=2",
            result.ContentHtml
        );
        Assert.Contains("cid=2", calls.First(c => c.Contains("wbi/v2")));
    }

    [Fact]
    public async Task Bilibili_prefers_the_requested_language_and_caches_by_language()
    {
        var calls = new List<string>();
        var bilibili = BilibiliFetch(calls);
        DownloadFetch fetch = (url, request) =>
            url.Contains("en.json")
                ? Task.FromResult(
                    DownloadResponse.Text("""{"body":[{"from":1,"to":2,"content":"Hello"}]}""")
                )
                : bilibili(url, request);
        Task<ExtractorResult> Extract(string language) =>
            new BilibiliExtractor(
                Parse("<html></html>"),
                "https://www.bilibili.com/video/BV1cache0001?p=1",
                null,
                Options(fetch, language)
            ).ExtractAsync();

        var english = await Extract("en");
        var again = await Extract("en");

        Assert.Equal("en", english.Variables!["language"]);
        Assert.Equal("**0:01** · Hello", english.Variables["transcript"]);
        Assert.Equal(english.Variables["transcript"], again.Variables!["transcript"]);
        Assert.Single(calls, c => c.Contains("wbi/v2"));

        var chinese = await Extract("zh-CN");

        Assert.Equal("zh-CN", chinese.Variables!["language"]);
        Assert.Equal(2, calls.Count(c => c.Contains("wbi/v2")));
    }

    [Fact]
    public async Task Bilibili_ignores_a_subtitle_url_outside_bilibili_hosts()
    {
        var fetch = Fetch(
            (url, _) =>
                url.Contains("/x/web-interface/view")
                    ? DownloadResponse.Text("""{"code":0,"data":{"aid":1,"pages":[{"cid":1}]}}""")
                : url.Contains("/x/player/wbi/v2")
                    ? DownloadResponse.Text(
                        """{"code":0,"data":{"subtitle":{"subtitles":[{"lan":"en","subtitle_url":"https://evil.test/en.json"}]}}}"""
                    )
                : throw new InvalidOperationException("Unexpected fetch of " + url)
        );
        var extractor = new BilibiliExtractor(
            Parse("<html><head><title>Fallback</title></head></html>"),
            "https://www.bilibili.com/video/BV1evil00001",
            null,
            Options(fetch)
        );

        var result = await extractor.ExtractAsync();

        Assert.Equal("Fallback", result.Variables!["title"]);
        Assert.DoesNotContain("transcript", result.Variables.Keys);
    }
}
