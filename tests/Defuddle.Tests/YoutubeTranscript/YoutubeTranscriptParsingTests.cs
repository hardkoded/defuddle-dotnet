// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

using System.Text.Json.Nodes;
using AngleSharp.Html.Parser;
using static Defuddle.Tests.YoutubeTranscript.YoutubeTestHelpers;

namespace Defuddle.Tests.YoutubeTranscript;

/// <summary>
/// Maps to <c>describe('YouTube transcript parsing')</c> in <c>tests/youtube-transcript.test.ts</c>. The port cannot click,
/// so the test that opens the transcript panel is left out (see tests/parity/not-ported.md).
/// </summary>
public sealed class YoutubeTranscriptParsingTests
{
    private const string OpenButton = """
        <ytd-video-description-transcript-section-renderer>
            <button id="open-transcript">Show transcript</button>
        </ytd-video-description-transcript-section-renderer>
        """;

    private const string TranscriptPanel = """
        <ytd-engagement-panel-section-list-renderer target-id="engagement-panel-searchable-transcript">
        <div id="segments-container">
            <ytd-transcript-segment-renderer>
                <div class="segment-timestamp">0:00</div>
                <div class="segment-text">Hello world.</div>
            </ytd-transcript-segment-renderer>
            <ytd-transcript-segment-renderer>
                <div class="segment-timestamp">0:05</div>
                <div class="segment-text">Second line.</div>
            </ytd-transcript-segment-renderer>
        </div>
        <div id="footer">
            <yt-sort-filter-sub-menu-renderer>
                <yt-dropdown-menu>
                    <button>English (auto-generated)</button>
                </yt-dropdown-menu>
            </yt-sort-filter-sub-menu-renderer>
        </div>
        </ytd-engagement-panel-section-list-renderer>
        """;

    private const string TranscriptPanelWithoutLanguageButton = """
        <ytd-engagement-panel-section-list-renderer target-id="engagement-panel-searchable-transcript">
        <div id="segments-container">
            <ytd-transcript-segment-renderer>
                <div class="segment-timestamp">0:00</div>
                <div class="segment-text">Hello world.</div>
            </ytd-transcript-segment-renderer>
        </div>
        </ytd-engagement-panel-section-list-renderer>
        """;

    private const string EnglishTrack =
        """{"languageCode":"en","name":{"simpleText":"English (auto-generated)"}}""";

    private const string EnglishAndChineseTracks =
        EnglishTrack + """,{"languageCode":"zh","name":{"simpleText":"中文"}}""";

    private static string Captions(string tracks) =>
        "{\"videoDetails\":{\"videoId\":\"test123\"},\"captions\":{\"playerCaptionsTracklistRenderer\":{\"captionTracks\":["
        + tracks
        + "]}}}";

    private static TranscriptData? Parse(string xml, string language = "en") =>
        CreateExtractor().ParseTranscriptXml(xml, language, []);

    private static string? Code(JsonObject? track) => (string?)track?["languageCode"];

    private static JsonObject? Pick(string tracks, string? language = null) =>
        CreateExtractor(options: new ExtractorOptions { Language = language })
            .PickCaptionTrack(
                [.. JsonNode.Parse(tracks)!.AsArray().Select(t => t!.AsObject())],
                null
            );

    private static JsonObject? PickFromPlayer(string player, string? language = null)
    {
        var data = JsonNode.Parse(player)!;
        return CreateExtractor(options: new ExtractorOptions { Language = language })
            .PickCaptionTrack(YoutubeExtractor.GetCaptionTracks(data), data);
    }

    // Upstream mocks fetchTranscript. These tests answer its requests with one caption track in the wanted language.
    private static DownloadFetch CaptionFetch(string language, string text, List<string> calls) =>
        (url, _) =>
        {
            calls.Add(url);
            return Task.FromResult(
                DownloadResponse.Text(
                    url.Contains("/youtubei/v1/player")
                        ? Captions(
                            $"{{\"languageCode\":\"{language}\",\"baseUrl\":\"https://www.youtube.com/api/timedtext?v=test123&lang={language}\"}}"
                        )
                    : url.Contains("/api/timedtext")
                        ? $"<transcript><text start=\"0\" dur=\"2\">{text}</text></transcript>"
                    : "{}"
                )
            );
        };

    private static DownloadFetch FailingFetch(List<string> calls) =>
        (url, _) =>
        {
            calls.Add(url);
            throw new InvalidOperationException("unavailable");
        };

    private static (YoutubeExtractor Extractor, Func<int> Clicks) WithOpenButton(
        string body,
        ExtractorOptions options
    )
    {
        var document = new HtmlParser().ParseDocument($"<html><body>{body}</body></html>");
        var clicks = 0;
        document.QuerySelector("#open-transcript")!.AddEventListener("click", (_, _) => clicks++);
        var extractor = new YoutubeExtractor(
            document,
            "https://www.youtube.com/watch?v=test123",
            null,
            options
        );
        return (extractor, () => clicks);
    }

    private static string InlinePage(string tracks) =>
        $"<script>var ytInitialPlayerResponse = {Captions(tracks)};</script>";

    [Fact]
    public void ParsesSrv3Format()
    {
        var result = Parse(
            """
            <?xml version="1.0" encoding="utf-8"?>
            <timedtext>
            <body>
            <p t="0" d="5000"><s>Hello </s><s>world.</s></p>
            <p t="5000" d="3000"><s>Second line.</s></p>
            <p t="65000" d="2000"><s>After one minute</s></p>
            </body>
            </timedtext>
            """
        );

        Assert.NotNull(result);
        Assert.Equal("en", result!.LanguageCode);

        // Sentences are grouped, paragraphs carry a timestamp.
        var lines = result!.Text.Split('\n');
        Assert.Equal("**0:00** · Hello world.", lines[0]);
        Assert.Equal("**0:05** · Second line.", lines[1]);
        Assert.Equal("**1:05** · After one minute", lines[2]);

        Assert.Contains("<p class=\"transcript-segment\">", result.Html);
        Assert.Contains("<span class=\"timestamp\"", result.Html);
        Assert.Contains("<h2>Transcript</h2>", result.Html);
    }

    [Fact]
    public void ParsesSimpleFormat()
    {
        var result = Parse(
            """
            <?xml version="1.0" encoding="utf-8"?>
            <transcript>
            <text start="0" dur="5">Hello world.</text>
            <text start="5.5" dur="3">Second line.</text>
            <text start="3661" dur="2">Hour mark</text>
            </transcript>
            """,
            "es"
        );

        Assert.NotNull(result);
        Assert.Equal("es", result!.LanguageCode);

        var lines = result!.Text.Split('\n');
        Assert.Equal("**0:00** · Hello world.", lines[0]);
        Assert.Equal("**0:05** · Second line.", lines[1]);
        Assert.Equal("**1:01:01** · Hour mark", lines[2]);
    }

    [Fact]
    public void DecodesHtmlEntitiesIncludingNumeric()
    {
        var result = Parse(
            """
            <timedtext><body>
            <p t="0" d="1000"><s>it&apos;s &amp; that&#39;s &quot;quoted.&quot;</s></p>
            <p t="1000" d="1000"><s>&#x2019;smart&#x2019; &#8212; dash</s></p>
            </body></timedtext>
            """
        );

        Assert.NotNull(result);
        var lines = result!.Text.Split('\n');
        Assert.Equal("**0:00** · it's & that's \"quoted.\"", lines[0]);
        Assert.Equal("**0:01** · ’smart’ — dash", lines[1]);
    }

    [Fact]
    public void ReturnsUndefinedForEmptyTranscript()
    {
        var result = Parse(
            """
            <?xml version="1.0" encoding="utf-8"?><timedtext><body></body></timedtext>
            """
        );

        Assert.Null(result);
    }

    [Fact]
    public void FallsBackToStrippingTagsWhenNoSElements()
    {
        var result = Parse(
            """
            <timedtext><body>
            <p t="0" d="5000">Plain text without s tags</p>
            </body></timedtext>
            """
        );

        Assert.Equal("**0:00** · Plain text without s tags", result?.Text);
    }

    [Fact]
    public void GroupsSegmentsBySpeakerTurns()
    {
        var result = Parse(
            """
            <timedtext><body>
            <p t="0" d="3000"><s>Welcome to the show.</s></p>
            <p t="3000" d="3000"><s>&gt;&gt; Tell me about your work.</s></p>
            <p t="6000" d="3000"><s>Well I started</s></p>
            <p t="9000" d="3000"><s>back in 2010.</s></p>
            <p t="12000" d="3000"><s>&gt;&gt; That's interesting.</s></p>
            </body></timedtext>
            """
        );

        // The preamble has no speaker marker, and a blank line comes before each speaker change.
        var lines = result!.Text.Split('\n');
        Assert.Equal("**0:00** · Welcome to the show.", lines[0]);
        Assert.Equal("", lines[1]);
        Assert.Equal("**0:03** · Tell me about your work.", lines[2]);
        Assert.Equal("**0:06** · Well I started back in 2010.", lines[3]);
        Assert.Equal("", lines[4]);
        Assert.Equal("**0:12** · That's interesting.", lines[5]);
    }

    [Fact]
    public void GroupsSegmentsByDashSpeakerMarkers()
    {
        var result = Parse(
            """
            <timedtext><body>
            <p t="0" d="3000"><s>- Some things are not normal.</s></p>
            <p t="3000" d="7000"><s>By that I mean if you go out in the world.</s></p>
            <p t="10000" d="6000"><s>You will find that most data clusters around some average.</s></p>
            <p t="24000" d="3000"><s>- Nature shows power laws all over the place.</s></p>
            <p t="27000" d="3000"><s>That seems weird.</s></p>
            </body></timedtext>
            """
        );

        // The dash is stripped, and a blank line comes before the second speaker.
        var lines = result!.Text.Split('\n');
        Assert.Equal("**0:00** · Some things are not normal.", lines[0]);
        Assert.Equal(
            "**0:03** · By that I mean if you go out in the world. You will find that most data clusters around some average.",
            lines[1]
        );
        Assert.Equal("", lines[2]);
        Assert.Contains("Nature shows power laws all over the place.", lines[3]);
        Assert.DoesNotContain("- ", lines[3]);
    }

    [Fact]
    public void BreaksAtMidTextSentenceBoundariesInUnpunctuatedAsr()
    {
        var result = Parse(
            """
            <timedtext><body>
            <p t="0" d="2000"><s>Oh yeah. Yeah. I started</s></p>
            <p t="2000" d="2000"><s>using Twitter because I was bored. So</s></p>
            <p t="4000" d="2000"><s>my wife and I were traveling around</s></p>
            <p t="6000" d="2000"><s>in Europe for December. We were just</s></p>
            <p t="8000" d="2000"><s>kind of nomading around. We went to</s></p>
            <p t="10000" d="2000"><s>like Copenhagen went to a few different</s></p>
            <p t="12000" d="2000"><s>countries. Um and for me it was just</s></p>
            <p t="14000" d="2000"><s>like a coding vacation. So every day I</s></p>
            <p t="16000" d="2000"><s>was coding and that is like my favorite</s></p>
            <p t="18000" d="2000"><s>kind of vacation just to just like code</s></p>
            <p t="20000" d="2000"><s>all day. It is the best. And at some</s></p>
            <p t="22000" d="2000"><s>point I just kind of got bored and like</s></p>
            <p t="24000" d="2000"><s>I ran out of ideas for you know like a</s></p>
            <p t="26000" d="2000"><s>few hours. I was like okay what do I</s></p>
            <p t="28000" d="2000"><s>want to do next? And so I opened</s></p>
            <p t="30000" d="2000"><s>Twitter. I saw some people tweeting</s></p>
            <p t="32000" d="2000"><s>about it and then I just started</s></p>
            </body></timedtext>
            """
        );

        // The break is at a sentence boundary, not at the 30s mark mid-sentence.
        var firstGroup = result!.Text.Split('\n')[0];
        Assert.Matches(@"[.!?]\z", firstGroup);
        Assert.DoesNotMatch(@"(?i)\b(of|and|I|the|a|to)\s*\z", firstGroup);
    }

    [Fact]
    public void BreaksAtCjkSentencePunctuation()
    {
        var result = Parse(
            """
            <timedtext><body>
            <p t="0" d="2000"><s>这是第一句话关于人工智能。</s></p>
            <p t="2000" d="2000"><s>这是第二句关于机器学习。</s></p>
            </body></timedtext>
            """,
            "zh"
        );

        var lines = result!.Text.Split('\n');
        Assert.Equal("**0:00** · 这是第一句话关于人工智能。", lines[0]);
        Assert.Equal("**0:02** · 这是第二句关于机器学习。", lines[1]);
    }

    [Fact]
    public void BreaksAtMidTextCjkSentenceBoundaryInLongSegments()
    {
        // Segments spanning more than 30s where CJK punctuation falls mid-segment.
        var segments = Enumerable
            .Range(0, 17)
            .Select(i =>
                $"<p t=\"{i * 2000}\" d=\"2000\"><s>{(i == 12 ? "这很重要。接下来我们" : "继续讨论这个话题")}</s></p>"
            );

        var result = Parse(
            $"<timedtext><body>{string.Join("\n", segments)}</body></timedtext>",
            "zh"
        );

        // The first group ends at the ideographic period, not at an arbitrary 30s cut.
        Assert.Matches("。\\z", result!.Text.Split('\n')[0]);
    }

    [Fact]
    public void GroupsSegmentsBySentencesWhenNoSpeakerMarkers()
    {
        var result = Parse(
            """
            <timedtext><body>
            <p t="0" d="2000"><s>The quick brown</s></p>
            <p t="2000" d="2000"><s>fox jumps over the lazy dog.</s></p>
            <p t="4000" d="2000"><s>Then it ran</s></p>
            <p t="6000" d="2000"><s>away quickly.</s></p>
            </body></timedtext>
            """
        );

        var lines = result!.Text.Split('\n');
        Assert.Equal("**0:00** · The quick brown fox jumps over the lazy dog.", lines[0]);
        Assert.Equal("**0:04** · Then it ran away quickly.", lines[1]);
    }

    [Fact]
    public void KeepsSparseCaptionWindowsTogetherUntilTheSentenceEnds()
    {
        var result = Parse(
            """
            <timedtext><body>
            <p t="43000" d="3000"><s>Today I have the pleasure of interviewing George Church.</s></p>
            <p t="46000" d="3000"><s>I don't know how to introduce you.</s></p>
            <p t="65000" d="3000"><s>&gt;&gt; By what year would it be</s></p>
            <p t="76000" d="3000"><s>the case that, if you make it to that year, technology in bio will keep progressing to such</s></p>
            <p t="92000" d="3000"><s>an extent that your lifespan will increase by</s></p>
            <p t="103000" d="3000"><s>a year, every year, or more?</s></p>
            </body></timedtext>
            """
        );

        var lines = result!.Text.Split('\n');
        Assert.Equal(
            "**0:43** · Today I have the pleasure of interviewing George Church.",
            lines[0]
        );
        Assert.Equal("**0:46** · I don't know how to introduce you.", lines[1]);
        Assert.Equal("", lines[2]);
        Assert.Equal(
            "**1:05** · By what year would it be the case that, if you make it to that year, technology in bio will keep progressing to such an extent that your lifespan will increase by a year, every year, or more?",
            lines[3]
        );
    }

    [Fact]
    public void MergesLongerAnswersWithinOneSpeakerTurnIntoFewerTimestamps()
    {
        var result = Parse(
            """
            <timedtext><body>
            <p t="0" d="3000"><s>Welcome to the show.</s></p>
            <p t="3000" d="3000"><s>&gt;&gt; I think we're gonna be in a world where the models will make mistakes much less often than humans.</s></p>
            <p t="9000" d="3000"><s>They'll be stranger mistakes.</s></p>
            <p t="13000" d="3000"><s>So we need to invent slurring for LLMs.</s></p>
            </body></timedtext>
            """
        );

        var lines = result!.Text.Split('\n');
        Assert.Equal("**0:00** · Welcome to the show.", lines[0]);
        Assert.Equal("", lines[1]);
        Assert.Equal(
            "**0:03** · I think we're gonna be in a world where the models will make mistakes much less often than humans. They'll be stranger mistakes. So we need to invent slurring for LLMs.",
            lines[2]
        );
    }

    [Fact]
    public void KeepsShortStandaloneResponsesIsolatedWithinASpeakerTurn()
    {
        var result = Parse(
            """
            <timedtext><body>
            <p t="0" d="3000"><s>Can that work?</s></p>
            <p t="3000" d="3000"><s>&gt;&gt; Yes.</s></p>
            <p t="6000" d="3000"><s>I think this approach is promising in a narrow set of cases.</s></p>
            </body></timedtext>
            """
        );

        var lines = result!.Text.Split('\n');
        Assert.Equal("**0:00** · Can that work?", lines[0]);
        Assert.Equal("", lines[1]);
        Assert.Equal("**0:03** · Yes.", lines[2]);
        Assert.Equal(
            "**0:06** · I think this approach is promising in a narrow set of cases.",
            lines[3]
        );
    }

    [Fact]
    public void EscapesHtmlInOutput()
    {
        var result = Parse(
            """
            <timedtext><body>
            <p t="0" d="1000"><s>a &lt;script&gt; tag</s></p>
            </body></timedtext>
            """
        );

        Assert.NotNull(result);
        Assert.Contains("a &lt;script&gt; tag", result!.Html);
        Assert.Equal("**0:00** · a <script> tag", result.Text);
    }

    [Fact]
    public void CollapsesNewlinesWithinCaptionSegmentsToSpaces()
    {
        var result = Parse(
            """
            <?xml version="1.0" encoding="utf-8"?>
            <timedtext format="3">
            <body>
            <p t="0" d="2690">- The first time I tried to use Obsidian,</p>
            <p t="6180" d="2960">I couldn&#39;t quite get
            it to do what I wanted.</p>
            <p t="9140" d="3010">And frankly, I just didn&#39;t
            get all of the hype.</p>
            </body>
            </timedtext>
            """
        );

        Assert.NotNull(result);
        Assert.Contains("I couldn't quite get it to do what I wanted.", result!.Text);
        Assert.Contains("And frankly, I just didn't get all of the hype.", result.Text);
        Assert.DoesNotContain("\n\n", result.Text);
    }

    [Fact]
    public void PickCaptionTrackFallsBackFromRegionalLanguageTagsToBaseLanguageTracks()
    {
        var track = Pick(
            """[{"languageCode":"en"},{"languageCode":"zh"},{"languageCode":"zh-Hant"}]""",
            "zh-CN"
        );

        Assert.Equal("zh", Code(track));
    }

    [Fact]
    public void PickCaptionTrackPrefersAnExactBaseLanguageTrackOverEarlierRegionalVariants()
    {
        var track = Pick(
            """[{"languageCode":"zh-Hant"},{"languageCode":"zh"},{"languageCode":"en"}]""",
            "zh"
        );

        Assert.Equal("zh", Code(track));
    }

    [Fact]
    public void PickCaptionTrackPrefersNonAsrTracksOverAutoGeneratedOnes()
    {
        var track = Pick("""[{"languageCode":"en","kind":"asr"},{"languageCode":"en"}]""");

        Assert.False(track!.ContainsKey("kind"));
        Assert.Equal("en", Code(track));
    }

    [Fact]
    public void PickCaptionTrackFallsBackToAsrWhenNoManualTracksExist()
    {
        var track = Pick("""[{"languageCode":"en","kind":"asr"}]""");

        Assert.Equal("asr", (string?)track!["kind"]);
    }

    [Fact]
    public void PickCaptionTrackTreatsEnUsAndEnGbAsEnglishInsteadOfTakingTheFirstTranslation()
    {
        var arabicFirst = Pick(
            """[{"languageCode":"ar"},{"languageCode":"en","kind":"asr"},{"languageCode":"en-GB"}]"""
        );
        Assert.Equal("en-GB", Code(arabicFirst));

        var afrikaansFirst = Pick(
            """[{"languageCode":"af"},{"languageCode":"ar"},{"languageCode":"en","kind":"asr"},{"languageCode":"en-US"}]"""
        );
        Assert.Equal("en-US", Code(afrikaansFirst));
    }

    [Fact]
    public void PickCaptionTrackUsesYouTubeDefaultCaptionTrackIndexOverAlphabeticalTranslations()
    {
        var track = PickFromPlayer(
            """{"captions":{"playerCaptionsTracklistRenderer":{"captionTracks":[{"languageCode":"en"},{"languageCode":"ja"}],"defaultAudioTrackIndex":0,"audioTracks":[{"defaultCaptionTrackIndex":1}]}}}"""
        );

        Assert.Equal("ja", Code(track));
    }

    [Fact]
    public void PickCaptionTrackPrefersTheSpokenAsrLanguageOverEnglishTranslations()
    {
        var track = Pick("""[{"languageCode":"en"},{"languageCode":"ja","kind":"asr"}]""");

        Assert.Equal("ja", Code(track));
    }

    [Fact]
    public void PickCaptionTrackStillHonorsAnExplicitLanguageOverYouTubeDefaults()
    {
        var track = PickFromPlayer(
            """{"captions":{"playerCaptionsTracklistRenderer":{"captionTracks":[{"languageCode":"ar"},{"languageCode":"en","kind":"asr"},{"languageCode":"en-GB"}],"audioTracks":[{"defaultCaptionTrackIndex":2}]}}}""",
            "ar"
        );

        Assert.Equal("ar", Code(track));
    }

    [Fact]
    public void ExtractReadsAnExistingTranscriptPanelWithoutOpeningIt()
    {
        var (extractor, clicks) = WithOpenButton(
            InlinePage(EnglishTrack) + OpenButton + TranscriptPanel,
            new ExtractorOptions()
        );

        var result = extractor.Extract();

        Assert.Equal("en", result.Variables!["language"]);
        Assert.Contains("**0:00** · Hello world.", result.Variables["transcript"]);
        Assert.Equal(0, clicks());
    }

    [Fact]
    public async Task FetchPlayerDataPrefersApiCaptionTracksOverInlinePlayerResponse()
    {
        DownloadFetch fetch = (_, _) =>
            Task.FromResult(
                DownloadResponse.Text(
                    Captions(
                        """{"languageCode":"en","baseUrl":"https://www.youtube.com/api/timedtext?v=test123&lang=en&fmt=srv3"}"""
                    )
                )
            );
        var extractor = CreateExtractor(
            InlinePage(
                """{"languageCode":"en","baseUrl":"https://www.youtube.com/api/timedtext?v=test123&exp=xpe&lang=en"}"""
            ),
            options: new ExtractorOptions { Fetch = fetch }
        );

        var tracks = YoutubeExtractor.GetCaptionTracks(
            await extractor.FetchPlayerDataAsync("test123", default)
        );

        Assert.Contains("fmt=srv3", (string?)Assert.Single(tracks)["baseUrl"]);
    }

    [Fact]
    public async Task FetchPlayerDataFallsBackToInlineDataWhenApiTimesOut()
    {
        DownloadFetch fetch = (_, _) => throw new TaskCanceledException("timeout");
        var extractor = CreateExtractor(
            InlinePage(
                """{"languageCode":"en","baseUrl":"https://www.youtube.com/api/timedtext?v=test123&lang=en"}"""
            ),
            options: new ExtractorOptions { Fetch = fetch }
        );

        var tracks = YoutubeExtractor.GetCaptionTracks(
            await extractor.FetchPlayerDataAsync("test123", default)
        );

        Assert.Contains("v=test123", (string?)Assert.Single(tracks)["baseUrl"]);
    }

    [Fact]
    public async Task ExtractAsyncUsesAnExistingTranscriptPanelBeforeOpeningIt()
    {
        var calls = new List<string>();
        var (extractor, clicks) = WithOpenButton(
            InlinePage(EnglishTrack) + OpenButton + TranscriptPanel,
            new ExtractorOptions { Fetch = FailingFetch(calls) }
        );

        var result = await extractor.ExtractAsync();

        Assert.Equal("en", result.Variables!["language"]);
        Assert.Contains("**0:00** · Hello world.", result.Variables["transcript"]);
        Assert.Equal(0, clicks());
        Assert.Empty(calls);
    }

    [Fact]
    public async Task ExtractAsyncPrefersRequestedTranscriptLanguageOverAnExistingDomTranscript()
    {
        var calls = new List<string>();
        var (extractor, clicks) = WithOpenButton(
            InlinePage(EnglishAndChineseTracks) + OpenButton + TranscriptPanel,
            new ExtractorOptions
            {
                Language = "zh",
                Fetch = CaptionFetch("zh", "你好，世界。", calls),
            }
        );

        var result = await extractor.ExtractAsync();

        Assert.Equal("zh", result.Variables!["language"]);
        Assert.Contains("**0:00** · 你好，世界。", result.Variables["transcript"]);
        Assert.Single(calls, c => c.Contains("/api/timedtext"));
        Assert.Equal(0, clicks());
    }

    [Fact]
    public async Task ExtractAsyncDoesNotTrustDomTranscriptLanguageWhenNoSelectorIsPresentAndMultipleTracksExist()
    {
        var calls = new List<string>();
        var (extractor, _) = WithOpenButton(
            InlinePage(EnglishAndChineseTracks) + OpenButton + TranscriptPanelWithoutLanguageButton,
            new ExtractorOptions
            {
                Language = "zh",
                Fetch = CaptionFetch("zh", "你好，世界。", calls),
            }
        );

        var result = await extractor.ExtractAsync();

        Assert.Equal("zh", result.Variables!["language"]);
        Assert.Contains("**0:00** · 你好，世界。", result.Variables["transcript"]);
        Assert.Single(calls, c => c.Contains("/api/timedtext"));
    }

    [Fact]
    public async Task ExtractAsyncDoesNotOpenTheTranscriptPanelWhenApiTranscriptSucceeds()
    {
        var (extractor, clicks) = WithOpenButton(
            OpenButton,
            new ExtractorOptions { Fetch = CaptionFetch("en", "Hello world.", []) }
        );

        var result = await extractor.ExtractAsync();

        Assert.Equal("en", result.Variables!["language"]);
        Assert.Contains("**0:00** · Hello world.", result.Variables["transcript"]);
        Assert.Equal(0, clicks());
    }

    [Fact]
    public async Task ExtractAsyncSkipsTranscriptPanelOpeningInNonBrowserDomContexts()
    {
        var (extractor, clicks) = WithOpenButton(
            OpenButton,
            new ExtractorOptions { Fetch = FailingFetch([]) }
        );

        var result = await extractor.ExtractAsync();

        Assert.True(
            !result.Variables!.TryGetValue("transcript", out var transcript)
                || string.IsNullOrEmpty(transcript)
        );
        Assert.Equal(0, clicks());
    }

    [Fact]
    public void ExtractsTranscriptFromMobileYouTubeDom()
    {
        const string panel = """
            <ytm-macro-markers-list-renderer class="browsing-mode"><div class="ytm-macro-markers-list-container"><ytm-item-section-renderer><lazy-list>
            <macro-markers-panel-item-view-model><timeline-chapter-view-model>
                <h3 class="ytwTimelineChapterViewModelTitle">Introduction</h3>
            </timeline-chapter-view-model></macro-markers-panel-item-view-model>
            <macro-markers-panel-item-view-model><timeline-item-view-model><div class="ytwTimelineItemViewModelContentItems">
                <transcript-segment-view-model>
                    <div class="ytwTranscriptSegmentViewModelTimestamp">0:00</div>
                    <span class="yt-core-attributed-string" role="text">Hello and welcome to the show.</span>
                </transcript-segment-view-model>
            </div></timeline-item-view-model></macro-markers-panel-item-view-model>
            <macro-markers-panel-item-view-model><timeline-item-view-model><div class="ytwTimelineItemViewModelContentItems">
                <transcript-segment-view-model>
                    <div class="ytwTranscriptSegmentViewModelTimestamp">0:05</div>
                    <span class="yt-core-attributed-string" role="text">Today we discuss design.</span>
                </transcript-segment-view-model>
            </div></timeline-item-view-model></macro-markers-panel-item-view-model>
            <macro-markers-panel-item-view-model><timeline-chapter-view-model>
                <h3 class="ytwTimelineChapterViewModelTitle">Main Topic</h3>
            </timeline-chapter-view-model></macro-markers-panel-item-view-model>
            <macro-markers-panel-item-view-model><timeline-item-view-model><div class="ytwTimelineItemViewModelContentItems">
                <transcript-segment-view-model>
                    <div class="ytwTranscriptSegmentViewModelTimestamp">1:00</div>
                    <span class="yt-core-attributed-string" role="text">The design process has changed.</span>
                </transcript-segment-view-model>
            </div></timeline-item-view-model></macro-markers-panel-item-view-model>
            </lazy-list></ytm-item-section-renderer></div></ytm-macro-markers-list-renderer>
            """;
        var extractor = CreateExtractor(
            "<html><body>"
                + InlinePage("""{"languageCode":"en","name":{"simpleText":"English"}}""")
                + panel
                + "</body></html>",
            "https://m.youtube.com/watch?v=test123"
        );

        var result = extractor.Extract();

        Assert.Equal("en", result.Variables!["language"]);
        Assert.Contains(
            "**0:00** · Hello and welcome to the show.",
            result.Variables["transcript"]
        );
        Assert.Contains("**0:05** · Today we discuss design.", result.Variables["transcript"]);
        Assert.Contains(
            "**1:00** · The design process has changed.",
            result.Variables["transcript"]
        );

        // Chapters are read from the mobile DOM.
        Assert.Contains("Introduction", result.Content);
        Assert.Contains("Main Topic", result.Content);
    }

    private static string PlayerResponse(string identity, string videoId = "test123") =>
        "{"
        + identity
        + "\"captions\":{\"playerCaptionsTracklistRenderer\":{\"captionTracks\":[{\"languageCode\":\"en\","
        + $"\"baseUrl\":\"https://www.youtube.com/api/timedtext?v={videoId}&lang=en\"}}]}}}}}}";

    private static string Page(string json) =>
        $"<html><body><script>var ytInitialPlayerResponse = {json};</script></body></html>";

    [Theory]
    [InlineData("failure")]
    [InlineData("no captions")]
    public async Task FetchPlayerDataRejectsStaleInlineDataAfterAPI(string apiResult)
    {
        var calls = 0;
        DownloadFetch fetch = (_, _) =>
        {
            calls++;
            return apiResult == "failure"
                ? throw new InvalidOperationException("API unavailable")
                : Task.FromResult(DownloadResponse.Text("{}"));
        };
        var extractor = CreateExtractor(
            Page(PlayerResponse("\"videoDetails\":{\"videoId\":\"other456\"},", "other456")),
            options: new ExtractorOptions { Fetch = fetch }
        );

        Assert.Null(await extractor.FetchPlayerDataAsync("test123", default));
        Assert.Equal(3, calls);
    }

    [Theory]
    [InlineData("\"videoDetails\":{\"videoId\":\"test123\"},", true)]
    [InlineData(
        "\"microformat\":{\"playerMicroformatRenderer\":{\"externalVideoId\":\"test123\"}},",
        true
    )]
    [InlineData("", false)]
    [InlineData("\"videoDetails\":{\"videoId\":\"\"},", false)]
    public async Task FetchPlayerDataValidatesInlineDataAfterAPIFailure(
        string identity,
        bool accepted
    )
    {
        var calls = 0;
        DownloadFetch fetch = (_, _) =>
        {
            calls++;
            throw new InvalidOperationException("API unavailable");
        };
        var data = PlayerResponse(identity);
        var extractor = CreateExtractor(
            Page(data),
            options: new ExtractorOptions { Fetch = fetch }
        );

        var result = await extractor.FetchPlayerDataAsync("test123", default);

        if (accepted)
        {
            Assert.True(JsonNode.DeepEquals(JsonNode.Parse(data), result));
        }
        else
        {
            Assert.Null(result);
        }

        Assert.Equal(3, calls);
    }

    [Theory]
    [InlineData("test123")]
    [InlineData("other456")]
    public async Task FetchPlayerDataUsesTheRequestedIDAfterNavigation(string inlineVideoId)
    {
        var data = PlayerResponse(
            $"\"videoDetails\":{{\"videoId\":\"{inlineVideoId}\"}},",
            inlineVideoId
        );
        var document = new HtmlParser().ParseDocument("<html><body></body></html>");
        var calls = 0;
        DownloadFetch fetch = (_, request) =>
        {
            calls++;
            var body = JsonNode.Parse(System.Text.Encoding.UTF8.GetString(request.Body!))!;
            Assert.Equal("test123", (string?)body["videoId"]);
            if (calls == 1)
            {
                // The page changes while the player API request is pending.
                var script = document.CreateElement("script");
                script.TextContent = $"var ytInitialPlayerResponse = {data};";
                document.Body!.AppendChild(script);
            }

            throw new InvalidOperationException("API unavailable");
        };
        var extractor = new YoutubeExtractor(
            document,
            "https://www.youtube.com/watch?v=test123",
            null,
            new ExtractorOptions { Fetch = fetch }
        );

        var result = await extractor.FetchPlayerDataAsync("test123", default);

        if (inlineVideoId == "test123")
        {
            Assert.True(JsonNode.DeepEquals(JsonNode.Parse(data), result));
        }
        else
        {
            Assert.Null(result);
        }

        Assert.Equal(3, calls);
    }
}
