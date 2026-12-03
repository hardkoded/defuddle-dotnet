// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using AngleSharp.Dom;

namespace Defuddle;

/// <summary>The transcript a site extractor found. Stands for the <c>TranscriptData</c> type of <c>defuddle/src/extractors/youtube.ts</c>.</summary>
internal sealed class TranscriptData
{
    public string Html { get; init; } = string.Empty;

    public string Text { get; init; } = string.Empty;

    public string? LanguageCode { get; init; }
}

/// <summary>Extracts YouTube video pages, with transcripts. Maps to <c>YoutubeExtractor</c> in <c>defuddle/src/extractors/youtube.ts</c>.</summary>
internal sealed class YoutubeExtractor(
    IDocument document,
    string url,
    IReadOnlyList<JsonNode?>? schemaOrgData,
    ExtractorOptions? options
) : BaseExtractor(document, url, schemaOrgData, options)
{
    private const string CjkSentencePunct = "。！？"; // 。！？
    private const string CjkCloseQuotes = "」』）"; // 」』）
    private const string CjkCharRanges = "぀-ゟ゠-ヿ㐀-䶿一-鿿豈-﫿가-힯";
    private const double TranscriptGroupGapSeconds = 20;
    private const double TranscriptMaxGroupSeconds = 30;
    private const int TurnMergeMaxWords = 80;
    private const double TurnMergeMaxSpanSeconds = 45;
    private const int ShortUtteranceMaxWords = 3;
    private const int FirstGroupMergeMinWords = 8;
    private const int MaxJsonDepth = 512;
    private static readonly TimeSpan s_fetchTimeout = TimeSpan.FromMilliseconds(4000);
    private static readonly TimeSpan s_regexTimeout = TimeSpan.FromSeconds(2);

    // Unofficial InnerTube API. Uses the Android client context to get caption track URLs.
    // The version may need updating if Google changes the API.
    private const string InnertubeApiUrl =
        "https://www.youtube.com/youtubei/v1/player?prettyPrint=false";
    private const string InnertubeClientVersion = "20.10.38";
    private const string InnertubeUserAgent =
        $"com.google.android.youtube/{InnertubeClientVersion} (Linux; U; Android 14)";
    private const string InnertubeNextUrl =
        "https://www.youtube.com/youtubei/v1/next?prettyPrint=false";

    private const string InnertubeContext =
        "{\"client\":{\"clientName\":\"ANDROID\",\"clientVersion\":\""
        + InnertubeClientVersion
        + "\"}}";
    private const string InnertubeIosContext =
        """{"client":{"clientName":"IOS","clientVersion":"20.10.3"}}""";
    private const string InnertubeWebContext =
        """{"client":{"clientName":"WEB","clientVersion":"2.20240101.00.00"}}""";

    private static readonly TranscriptSelectors s_desktopTranscriptSelectors = new(
        "ytd-transcript-segment-renderer",
        ".segment-timestamp",
        ".segment-text",
        null
    );

    private static readonly TranscriptSelectors s_mobileTranscriptSelectors = new(
        "transcript-segment-view-model",
        ".ytwTranscriptSegmentViewModelTimestamp",
        "span.yt-core-attributed-string",
        "timeline-chapter-view-model h3"
    );

    private static readonly Regex s_sentenceEnd = new(
        $"[.!?{CjkSentencePunct}][\"'\\u2019\\u201D){CjkCloseQuotes}]*\\s*\\z",
        RegexOptions.None,
        s_regexTimeout
    );

    private static readonly Regex s_questionEnd = new(
        $"[?\\uFF1F][\"'\\u2019\\u201D){CjkCloseQuotes}]*\\s*\\z",
        RegexOptions.None,
        s_regexTimeout
    );

    private static readonly Regex s_speakerMarker = new(
        @"^(>>|-\s)",
        RegexOptions.None,
        s_regexTimeout
    );
    private static readonly Regex s_speakerStrip = new(
        @"^(>>\s*|-\s+)",
        RegexOptions.None,
        s_regexTimeout
    );
    private static readonly Regex s_trailingComma = new(
        @",\s*\z",
        RegexOptions.None,
        s_regexTimeout
    );

    // Latin: sentence punct + optional quotes + whitespace + uppercase letter.
    // CJK: fullwidth sentence punct + optional close quotes + any CJK character (no space needed).
    // `.` is any character but a line terminator in JavaScript.
    private static readonly Regex s_midTextSentenceBoundary = new(
        $"^([^\\n\\r\\u2028\\u2029]*[.!?][\"'\\u2019\\u201D)]*)\\s+([A-Z][^\\n\\r\\u2028\\u2029]*)\\z"
            + $"|^([^\\n\\r\\u2028\\u2029]*[{CjkSentencePunct}][{CjkCloseQuotes}]*)([{CjkCharRanges}][^\\n\\r\\u2028\\u2029]*)\\z",
        RegexOptions.None,
        s_regexTimeout
    );

    private static readonly Regex s_affirmativePattern = new(
        @"^(mhm|yeah|yes|yep|right|okay|ok|absolutely|sure|exactly|uh-huh|mm-hmm)[.!,]?\s+",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant,
        s_regexTimeout
    );

    private static readonly Regex s_srv3Paragraph = new(
        @"<p\s+t=""([0-9]+)""[^>]*>([\s\S]*?)</p>",
        RegexOptions.None,
        s_regexTimeout
    );

    private static readonly Regex s_srv3Segment = new(
        @"<s[^>]*>([^<]*)</s>",
        RegexOptions.None,
        s_regexTimeout
    );

    private static readonly Regex s_simpleText = new(
        @"<text\s+start=""([^""]*)""[^>]*>([\s\S]*?)</text>",
        RegexOptions.None,
        s_regexTimeout
    );

    private static readonly Regex s_tag = new("<[^>]+>", RegexOptions.None, s_regexTimeout);
    private static readonly Regex s_multiSpace = new(@"\s{2,}", RegexOptions.None, s_regexTimeout);
    private static readonly Regex s_hexEntity = new(
        "&#x([0-9a-fA-F]+);",
        RegexOptions.None,
        s_regexTimeout
    );

    private static readonly Regex s_decEntity = new(
        "&#([0-9]+);",
        RegexOptions.None,
        s_regexTimeout
    );

    private readonly Dictionary<string, JsonNode?> _inlineJsonCache = [];
    private string? _videoId;

    public override bool CanExtract() => true;

    public override bool CanExtractAsync() => true;

    public override bool PrefersAsync() => true;

    public override ExtractorResult Extract() => BuildResult(ExtractTranscriptFromExistingDom());

    public override async Task<ExtractorResult> ExtractAsync(
        CancellationToken cancellationToken = default
    )
    {
        var existingTranscript = ExtractTranscriptFromExistingDom();
        if (ShouldUseExistingDomTranscript(existingTranscript))
        {
            return BuildResult(existingTranscript);
        }

        var transcript = await FetchTranscriptAsync(cancellationToken).ConfigureAwait(false)
            ?? existingTranscript
            ?? ExtractTranscriptFromOpenedDom();
        return BuildResult(transcript);
    }

    private static string NormalizeLanguageCode(string? code) =>
        (code ?? string.Empty).Trim().Replace('_', '-').ToLowerInvariant();

    // True if languageCode satisfies preferredLang:
    // - exact match (zh-CN === zh-CN), or
    // - same base AND at least one side is just the base (zh matches zh-CN, zh-CN matches zh)
    // Does NOT match across regional variants (zh-Hant does not satisfy zh-CN) -
    // use FindPreferredCaptionTrack for the more permissive API-path matching.
    private static bool LanguageCodeMatchesPreference(string? languageCode, string? preferredLang)
    {
        var a = NormalizeLanguageCode(languageCode);
        var b = NormalizeLanguageCode(preferredLang);
        if (a.Length == 0 || b.Length == 0)
        {
            return false;
        }

        if (a == b)
        {
            return true;
        }

        var aBase = a.Split('-')[0];
        var bBase = b.Split('-')[0];
        return aBase == bBase && (a == aBase || b == bBase);
    }

    private bool ShouldUseExistingDomTranscript(TranscriptData? transcript)
    {
        if (transcript == null)
        {
            return false;
        }

        if (string.IsNullOrEmpty(Options.Language))
        {
            return true;
        }

        return LanguageCodeMatchesPreference(transcript.LanguageCode, Options.Language);
    }

    internal static List<JsonObject> GetCaptionTracks(JsonNode? playerData) =>
        Get(playerData, "captions", "playerCaptionsTracklistRenderer", "captionTracks")
            is JsonArray captionTracks
            ? [.. captionTracks.OfType<JsonObject>()]
            : [];

    // More permissive than LanguageCodeMatchesPreference: also matches across regional variants
    // (zh-Hant satisfies zh-CN) as a last resort, since any Chinese is better than English.
    private static JsonObject? FindPreferredCaptionTrack(
        List<JsonObject> captionTracks,
        string? preferredLang
    )
    {
        var norm = NormalizeLanguageCode(preferredLang);
        if (norm.Length == 0)
        {
            return null;
        }

        var baseCode = norm.Split('-')[0];
        var normalized = captionTracks
            .Select(t => (t, code: NormalizeLanguageCode(Str(t["languageCode"]))))
            .ToList();

        // At each specificity level, prefer non-ASR tracks.
        JsonObject? FindBest(Func<string, bool> predicate)
        {
            var matches = normalized.Where(x => predicate(x.code)).ToList();
            return (
                matches.FirstOrDefault(x => Str(x.t["kind"]) != "asr") is { t: not null } nonAsr
                    ? nonAsr
                    : matches.FirstOrDefault()
            ).t;
        }

        return FindBest(code => code == norm)
            ?? FindBest(code => code == baseCode)
            ?? FindBest(code => code.Split('-')[0] == baseCode);
    }

    private static string LanguageBase(string? code) => NormalizeLanguageCode(code).Split('-')[0];

    private static bool IsEnglishTrack(JsonObject? track) =>
        LanguageBase(Str(track?["languageCode"])) == "en";

    private static bool TryGetIndex(JsonNode? value, int count, out int index)
    {
        index = -1;
        if (
            Num(value) is not { } number
            || number != Math.Floor(number)
            || number < 0
            || number >= count
        )
        {
            return false;
        }

        index = (int)number;
        return true;
    }

    private static JsonArray GetAudioTracks(JsonNode? playerData) =>
        Get(playerData, "captions", "playerCaptionsTracklistRenderer", "audioTracks") as JsonArray
        ?? [];

    // The audio track YouTube marks as default. The order of several audio
    // tracks varies between requests, so without a valid index none is assumed.
    private static JsonNode? GetDefaultAudioTrack(JsonNode? playerData)
    {
        var audioTracks = GetAudioTracks(playerData);
        var defaultIndex = Get(
            playerData,
            "captions",
            "playerCaptionsTracklistRenderer",
            "defaultAudioTrackIndex"
        );
        if (TryGetIndex(defaultIndex, audioTracks.Count, out var index))
        {
            return audioTracks[index];
        }

        return audioTracks.Count == 1 ? audioTracks[0] : null;
    }

    // YouTube's default caption for the current audio track. Translation
    // tracks are listed alphabetically (Afrikaans, Arabic, ...), so index 0
    // is usually a translation rather than the spoken language.
    private static JsonObject? GetDefaultCaptionTrack(
        List<JsonObject> captionTracks,
        JsonNode? playerData
    )
    {
        var renderer = Get(playerData, "captions", "playerCaptionsTracklistRenderer");
        if (!IsTruthy(renderer) || captionTracks.Count == 0)
        {
            return null;
        }

        // An explicit default caption is still read from the first audio track
        // when none is marked as default.
        var audioTrack = GetDefaultAudioTrack(playerData);
        var audioTracks = GetAudioTracks(playerData);
        var explicitTrack = audioTrack ?? (audioTracks.Count > 0 ? audioTracks[0] : null);
        JsonNode?[] candidates =
        [
            Get(explicitTrack, "defaultCaptionTrackIndex"),
            Get(renderer, "defaultCaptionTrackIndex"),
        ];
        foreach (var candidate in candidates)
        {
            if (TryGetIndex(candidate, captionTracks.Count, out var index))
            {
                return captionTracks[index];
            }
        }

        // Auto-dubbed videos may have several ASR tracks but no default caption
        // index. Match the default audio's language (e.g. "ja.4" or "en-US.10"),
        // preferring a manual track in that family over the auto-generated one.
        var audioLanguage = Str(Get(audioTrack, "audioTrackId"))?.Split('.')[0];
        var manualTracks = captionTracks.Where(track => !IsAsr(track)).ToList();
        return FindPreferredCaptionTrack(manualTracks, audioLanguage)
            ?? FindPreferredCaptionTrack(captionTracks, audioLanguage);
    }

    private static bool IsAsr(JsonObject track) => Str(track["kind"]) == "asr";

    // Without a default audio language, infer the spoken language from ASR.
    // Prefer a manual track in that family over the auto-generated track itself.
    private static JsonObject? GetOriginalLanguageTrack(
        List<JsonObject> captionTracks,
        JsonNode? playerData
    )
    {
        // A dub adds its own ASR track, which can be listed first. The default
        // audio's captionTrackIndices only order the ASR tracks here: their
        // first entry is often a translation, so it is not taken directly.
        var associatedTracks = new List<JsonObject>();
        if (Get(GetDefaultAudioTrack(playerData), "captionTrackIndices") is JsonArray indices)
        {
            foreach (var value in indices)
            {
                if (TryGetIndex(value, captionTracks.Count, out var index))
                {
                    associatedTracks.Add(captionTracks[index]);
                }
            }
        }

        var asrTrack = associatedTracks.FirstOrDefault(IsAsr)
            ?? captionTracks.FirstOrDefault(IsAsr);
        var baseCode = LanguageBase(Str(asrTrack?["languageCode"]));
        if (baseCode.Length == 0)
        {
            return null;
        }

        var manualOriginal = captionTracks.FirstOrDefault(track =>
            !IsAsr(track) && LanguageBase(Str(track["languageCode"])) == baseCode
        );
        return manualOriginal ?? asrTrack;
    }

    internal JsonObject? PickCaptionTrack(
        List<JsonObject> captionTracks,
        JsonNode? playerData = null
    )
    {
        if (captionTracks.Count == 0)
        {
            return null;
        }

        var preferredLang = Options.Language;
        if (!string.IsNullOrEmpty(preferredLang))
        {
            var match = FindPreferredCaptionTrack(captionTracks, preferredLang);
            if (match != null)
            {
                return match;
            }
        }

        var defaultTrack = GetDefaultCaptionTrack(captionTracks, playerData);
        if (defaultTrack != null)
        {
            return defaultTrack;
        }

        var originalTrack = GetOriginalLanguageTrack(captionTracks, playerData);
        if (originalTrack != null)
        {
            return originalTrack;
        }

        // Prefer English including regional variants (en-US, en-GB). The
        // previous exact `languageCode === 'en'` check missed those and
        // fell through to the first translation track.
        var nonAsr = captionTracks.Where(track => !IsAsr(track)).ToList();
        var pool = nonAsr.Count > 0 ? nonAsr : captionTracks;
        return pool.FirstOrDefault(IsEnglishTrack) ?? pool[0];
    }

    private static string GetTrackDisplayName(JsonObject? track)
    {
        var simple = Str(Get(track, "name", "simpleText"));
        if (!string.IsNullOrEmpty(simple))
        {
            return simple!;
        }

        if (Get(track, "name", "runs") is JsonArray runs)
        {
            var joined = string.Concat(runs.Select(run => Str(Get(run, "text")) ?? string.Empty))
                .Trim();
            if (joined.Length > 0)
            {
                return joined;
            }
        }

        return string.Empty;
    }

    private static string NormalizeLanguageLabel(string label) =>
        Regex
            .Replace(
                Regex.Replace(label, @"\s*\([^)]*\)\s*", " ", RegexOptions.None, s_regexTimeout),
                @"\s+",
                " ",
                RegexOptions.None,
                s_regexTimeout
            )
            .Trim()
            .ToLowerInvariant();

    private string? GetTranscriptLanguageCodeFromDom()
    {
        var langButton = Document.QuerySelector(
            "ytd-engagement-panel-section-list-renderer[target-id=\"engagement-panel-searchable-transcript\"] #footer yt-sort-filter-sub-menu-renderer yt-dropdown-menu button"
        );
        var selectedLabel = langButton?.TextContent?.Trim();
        var captionTracks = GetCaptionTracks(GetValidatedPlayerResponse());
        var onlyTrack = captionTracks.Count == 1 ? captionTracks[0] : null;

        if (string.IsNullOrEmpty(selectedLabel))
        {
            return Str(onlyTrack?["languageCode"]);
        }

        var normalizedSelectedLabel = NormalizeLanguageLabel(selectedLabel!);
        var matchingTrack = captionTracks.FirstOrDefault(track =>
            NormalizeLanguageLabel(GetTrackDisplayName(track)) == normalizedSelectedLabel
        );
        return NullIfEmpty(Str(matchingTrack?["languageCode"]))
            ?? NullIfEmpty(Str(onlyTrack?["languageCode"]));
    }

    private List<TranscriptChapter> GetInlineChapters()
    {
        var videoId = GetVideoId();
        var inlineData = ParseInlineJson("ytInitialData");
        if (inlineData == null)
        {
            return [];
        }

        // After YouTube SPA navigation, ytInitialData is stale from the previous page load.
        // Validate it belongs to the current video before using it.
        if (videoId.Length > 0)
        {
            var currentVideoId = Str(
                Get(inlineData, "currentVideoEndpoint", "watchEndpoint", "videoId")
            );
            var endpointVideoId = Str(Get(inlineData, "endpoint", "watchEndpoint", "videoId"));
            if (currentVideoId != videoId && endpointVideoId != videoId)
            {
                return [];
            }
        }

        var chapters = ExtractChaptersFromPlayerBar(inlineData);
        return chapters.Count > 0 ? chapters : ExtractChaptersFromEngagementPanels(inlineData);
    }

    private IElement? GetTranscriptContainer() =>
        // Desktop YouTube
        Document.QuerySelector(
            "ytd-engagement-panel-section-list-renderer[target-id=\"engagement-panel-searchable-transcript\"] #segments-container"
        )
        // Mobile YouTube (m.youtube.com)
        ?? Document.QuerySelector(
            "ytm-macro-markers-list-renderer .ytm-macro-markers-list-container"
        );

    private static TranscriptSelectors? GetTranscriptSelectors(IElement container)
    {
        if (container.QuerySelectorAll("ytd-transcript-segment-renderer").Length > 0)
        {
            return s_desktopTranscriptSelectors;
        }

        if (container.QuerySelectorAll("transcript-segment-view-model").Length > 0)
        {
            return s_mobileTranscriptSelectors;
        }

        return null;
    }

    private TranscriptData? BuildTranscriptFromContainer(
        IElement container,
        List<TranscriptChapter> chapters
    )
    {
        if (container.Children.Length == 0)
        {
            return null;
        }

        var selectors = GetTranscriptSelectors(container);
        if (selectors == null)
        {
            return null;
        }

        var segments = new List<TranscriptSegment>();

        // Extract chapters from the DOM if the format supports inline chapters.
        var domChapters = new List<TranscriptChapter>();
        if (selectors.Chapters != null)
        {
            foreach (var ch in container.QuerySelectorAll(selectors.Chapters))
            {
                var title = (ch.TextContent ?? string.Empty).Trim();
                if (title.Length == 0)
                {
                    continue;
                }

                // Walk up to the panel item, then to the next sibling to find the timestamp.
                var panelItem = ch.Closest("macro-markers-panel-item-view-model");
                var nextItem = panelItem == null ? null : DefuddleDom.NextElementSibling(panelItem);
                var nextTimestamp = nextItem?.QuerySelector(selectors.Timestamp);
                var timeStr = (nextTimestamp?.TextContent ?? string.Empty).Trim();
                var seconds = ParseTimestamp(timeStr);
                if (seconds != null)
                {
                    domChapters.Add(new TranscriptChapter { Title = title, Start = seconds.Value });
                }
            }
        }

        foreach (var seg in container.QuerySelectorAll(selectors.Segments))
        {
            var timestampEl = seg.QuerySelector(selectors.Timestamp);
            var textEl = seg.QuerySelector(selectors.Text);
            if (timestampEl == null || textEl == null)
            {
                continue;
            }

            var timeStr = (timestampEl.TextContent ?? string.Empty).Trim();
            var text = (textEl.TextContent ?? string.Empty).Trim();
            if (text.Length == 0)
            {
                continue;
            }

            var seconds = ParseTimestamp(timeStr);
            if (seconds != null)
            {
                segments.Add(new TranscriptSegment { Start = seconds.Value, Text = text });
            }
        }

        if (segments.Count == 0)
        {
            return null;
        }

        var effectiveChapters = chapters.Count > 0 ? chapters : domChapters;
        var groups = GroupTranscriptSegments(segments);
        var built = DefuddleTranscript.BuildTranscript("youtube", groups, effectiveChapters);
        return new TranscriptData
        {
            Html = built.Html,
            Text = built.Text,
            LanguageCode = GetTranscriptLanguageCodeFromDom(),
        };
    }

    private TranscriptData? ExtractTranscriptFromExistingDom()
    {
        try
        {
            var container = GetTranscriptContainer();
            return container == null
                ? null
                : BuildTranscriptFromContainer(container, GetInlineChapters());
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            // Upstream logs the error and finds no transcript.
            return null;
        }
    }

    // Upstream's last resort opens YouTube's transcript panel (or, on m.youtube.com, the chapters and timeline panels) by clicking its
    // buttons, then polls the page with a MutationObserver until the segments render. That needs a live browser page. The DOM of a
    // fetched document is static and has no script engine, so there is nothing to click and canOpenTranscriptPanel() is false.
    private static TranscriptData? ExtractTranscriptFromOpenedDom() => null;

    private ExtractorResult BuildResult(TranscriptData? transcript)
    {
        var videoData = GetVideoData();
        var channelName = GetChannelName(videoData);
        var description = Str(videoData["description"]) ?? string.Empty;
        var formattedDescription = FormatDescription(description);

        var contentHtml =
            $"<iframe width=\"560\" height=\"315\" src=\"https://www.youtube.com/embed/{GetVideoId()}\" title=\"YouTube video player\" frameborder=\"0\" allow=\"accelerometer; autoplay; clipboard-write; encrypted-media; gyroscope; picture-in-picture; web-share\" referrerpolicy=\"strict-origin-when-cross-origin\" allowfullscreen></iframe>{formattedDescription}";
        if (!string.IsNullOrEmpty(transcript?.Html))
        {
            contentHtml += transcript!.Html;
        }

        var variables = new Dictionary<string, string>
        {
            ["title"] = Str(videoData["name"]) ?? string.Empty,
            ["author"] = channelName,
            ["site"] = "YouTube",
            ["image"] = videoData["thumbnailUrl"] is JsonArray thumbnails
                ? Str(thumbnails.Count > 0 ? thumbnails[0] : null) ?? string.Empty
                : string.Empty,
        };
        if (Str(videoData["uploadDate"]) is { } uploadDate)
        {
            variables["published"] = uploadDate;
        }

        variables["description"] = Slice(description, 200).Trim();

        if (!string.IsNullOrEmpty(transcript?.Text))
        {
            variables["transcript"] = transcript!.Text;
        }

        if (!string.IsNullOrEmpty(transcript?.LanguageCode))
        {
            variables["language"] = transcript!.LanguageCode!;
        }

        return new ExtractorResult
        {
            Content = contentHtml,
            ContentHtml = contentHtml,
            ExtractedContent = new Dictionary<string, string>
            {
                ["videoId"] = GetVideoId(),
                ["author"] = channelName,
            },
            Variables = variables,
        };
    }

    private static string FormatDescription(string description) =>
        $"<p>{DefuddleDom.EscapeHtml(description).Replace("\n", "<br>")}</p>";

    internal JsonObject GetVideoData()
    {
        var videoId = GetVideoId();

        // Read ld+json directly from the DOM so we can validate it against the current video ID.
        // schemaOrgData (passed in at construction) may be absent or stale after YouTube SPA
        // navigation because YouTube removes the VideoObject ld+json block on client-side nav.
        JsonObject? fallbackVideoObject = null;
        foreach (var script in Document.QuerySelectorAll("script[type=\"application/ld+json\"]"))
        {
            try
            {
                var data = JsonNode.Parse(script.TextContent ?? string.Empty);
                var items = data is JsonArray array ? array.ToList() : [data];
                JsonObject? videoObject = null;
                foreach (var item in items)
                {
                    // Reading a property of null throws upstream, which skips the script.
                    if (item == null)
                    {
                        throw new JsonException("null item");
                    }

                    if (item is not JsonObject obj || Str(obj["@type"]) != "VideoObject")
                    {
                        continue;
                    }

                    if (videoId.Length == 0)
                    {
                        videoObject = obj;
                        break;
                    }

                    var id = FirstTruthy(obj["@id"], obj["url"], obj["embedUrl"]) is { } idNode
                        ? Str(idNode) ?? string.Empty
                        : string.Empty;
                    if (id.Contains(videoId, StringComparison.Ordinal))
                    {
                        videoObject = obj;
                        break;
                    }
                }

                // If the VideoObject contains a "description" property, it is the main video metadata block. Use it directly.
                // It contains: "@id", "name", "author", "description", "duration", "embedUrl", "uploadDate", "genre", "thumbnailUrl", and "interactionStatistic" properties.
                if (videoObject != null && IsTruthy(videoObject["description"]))
                {
                    return videoObject;
                }

                // If the VideoObject contains a "comment" property, it contains data related to the first comment rendered on the page.
                // It also contains: "@id", "name", "thumbnailUrl", and "uploadDate" properties of the video.
                // Use it as a fallback if we can't find a better match.
                if (
                    videoObject != null
                    && (IsTruthy(videoObject["comment"]) || fallbackVideoObject == null)
                )
                {
                    fallbackVideoObject = videoObject;
                }
            }
            catch (JsonException)
            {
                // Ignore invalid JSON.
            }
        }

        // If we found a VideoObject with comments but no description, return it as a fallback to at least get the title and thumbnail.
        if (fallbackVideoObject != null)
        {
            return fallbackVideoObject;
        }

        // Fall back to og:* meta tags. YouTube usually does not update these after SPA navigation.
        if (videoId.Length > 0)
        {
            var ogUrl = Document.QuerySelector("meta[property=\"og:url\"]")?.GetAttribute("content")
                ?? string.Empty;

            // Validate that the og:url corresponds to the current video ID to avoid using stale metadata after SPA navigation.
            if (ogUrl.Contains(videoId, StringComparison.Ordinal))
            {
                return new JsonObject
                {
                    ["name"] = Document
                        .QuerySelector("meta[property=\"og:title\"]")
                        ?.GetAttribute("content")
                        ?? string.Empty,
                    ["description"] = Document
                        .QuerySelector("meta[property=\"og:description\"]")
                        ?.GetAttribute("content")
                        ?? string.Empty,
                    ["thumbnailUrl"] = Document
                        .QuerySelector("meta[property=\"og:image\"]")
                        ?.GetAttribute("content")
                        ?? string.Empty,
                };
            }
        }

        return [];
    }

    private string GetChannelName(JsonObject videoData)
    {
        var fromDom = GetChannelNameFromDom();
        if (fromDom.Length > 0)
        {
            return fromDom;
        }

        var fromPlayer = GetChannelNameFromPlayerResponse();
        if (fromPlayer.Length > 0)
        {
            return fromPlayer;
        }

        return Str(videoData["author"]) ?? string.Empty;
    }

    private string GetChannelNameFromDom()
    {
        string[] ownerSelectors =
        [
            "ytd-video-owner-renderer #channel-name a[href^=\"/@\"]",
            "#owner-name a[href^=\"/@\"]",
        ];
        foreach (var selector in ownerSelectors)
        {
            var value = Document.QuerySelector(selector)?.TextContent?.Trim();
            if (!string.IsNullOrEmpty(value))
            {
                return value!;
            }
        }

        return GetChannelNameFromMicrodata();
    }

    private string GetChannelNameFromMicrodata()
    {
        var authorRoot = Document.QuerySelector("[itemprop=\"author\"]");
        if (authorRoot == null)
        {
            return string.Empty;
        }

        var metaName = authorRoot.QuerySelector("meta[itemprop=\"name\"]")?.GetAttribute("content");
        if (!string.IsNullOrEmpty(metaName))
        {
            return metaName!.Trim();
        }

        var linkName = authorRoot.QuerySelector("link[itemprop=\"name\"]")?.GetAttribute("content");
        if (!string.IsNullOrEmpty(linkName))
        {
            return linkName!.Trim();
        }

        var text = authorRoot.QuerySelector("[itemprop=\"name\"], a, span");
        return text?.TextContent?.Trim() ?? string.Empty;
    }

    private string GetChannelNameFromPlayerResponse()
    {
        var data = GetValidatedPlayerResponse();
        if (data == null)
        {
            return string.Empty;
        }

        return
            FirstTruthy(
                Get(data, "videoDetails", "author"),
                Get(data, "videoDetails", "ownerChannelName"),
                Get(data, "microformat", "playerMicroformatRenderer", "ownerChannelName")
            )
                is { } name
            ? Str(name) ?? string.Empty
            : string.Empty;
    }

    /// <summary>Returns ytInitialPlayerResponse only if its video ID matches the expected video (stale after SPA navigation).</summary>
    internal JsonNode? GetValidatedPlayerResponse(string? videoId = null)
    {
        videoId ??= GetVideoId();
        if (videoId.Length == 0)
        {
            return null;
        }

        var data = ParseInlineJson("ytInitialPlayerResponse");
        if (data == null)
        {
            return null;
        }

        var detailVideoId = Str(Get(data, "videoDetails", "videoId"));
        var microformatVideoId = Str(
            Get(data, "microformat", "playerMicroformatRenderer", "externalVideoId")
        );
        return detailVideoId == videoId || microformatVideoId == videoId ? data : null;
    }

    internal JsonNode? ParseInlineJson(string globalName)
    {
        if (_inlineJsonCache.TryGetValue(globalName, out var cached))
        {
            return cached;
        }

        foreach (var script in Document.QuerySelectorAll("script"))
        {
            var text = script.TextContent ?? string.Empty;
            var nameIndex = text.IndexOf(globalName, StringComparison.Ordinal);
            if (nameIndex < 0)
            {
                continue;
            }

            var startIndex = text.IndexOf('{', nameIndex);
            if (startIndex == -1)
            {
                continue;
            }

            var endIndex = FindClosingBrace(text, startIndex);
            if (endIndex == -1)
            {
                continue;
            }

            try
            {
                var parsed = ParseJson(text.Substring(startIndex, endIndex + 1 - startIndex));
                _inlineJsonCache[globalName] = parsed;
                return parsed;
            }
            catch (JsonException)
            {
                // Upstream logs the error and tries the next script.
            }
        }

        return null;
    }

    // The index of the brace that closes the one at startIndex, or -1. Braces inside strings, such as in a video title, don't count.
    private static int FindClosingBrace(string text, int startIndex)
    {
        var depth = 0;
        var inString = false;
        for (var i = startIndex; i < text.Length; i++)
        {
            var ch = text[i];
            if (inString)
            {
                if (ch == '\\')
                {
                    i++; // Skip the escaped character.
                }
                else if (ch == '"')
                {
                    inString = false;
                }
            }
            else if (ch == '"')
            {
                inString = true;
            }
            else if (ch == '{')
            {
                depth += 1;
            }
            else if (ch == '}')
            {
                depth -= 1;
                if (depth == 0)
                {
                    return i;
                }
            }
        }

        return -1;
    }

    // JSON.parse has no depth limit. The default of System.Text.Json (64) is too low for YouTube's page data.
    private static JsonNode? ParseJson(string json) =>
        JsonNode.Parse(json, documentOptions: new JsonDocumentOptions { MaxDepth = MaxJsonDepth });

    private async Task<TranscriptData?> FetchTranscriptAsync(CancellationToken cancellationToken)
    {
        try
        {
            var videoId = GetVideoId();
            if (videoId.Length == 0)
            {
                return null;
            }

            var chaptersTask = FetchChaptersAsync(videoId, cancellationToken);

            // Start the caption XML fetch from inline data immediately (no API needed).
            // It runs in parallel with the API-based path below.
            var inlineTrack = GetInlineCaptionTrack();
            var inlineXmlTask =
                inlineTrack != null
                    ? FetchCaptionXmlAsync(inlineTrack, chaptersTask, cancellationToken)
                    : null;

            // API-based path: fetch player data for fresh caption tracks.
            var playerData = await FetchPlayerDataAsync(videoId, cancellationToken)
                .ConfigureAwait(false);
            var apiTrack =
                playerData != null
                    ? PickCaptionTrack(GetCaptionTracks(playerData), playerData)
                    : null;

            // If the API returned a different/better track, fetch its XML.
            // Skip if it is the same URL the inline path is already fetching.
            var apiBaseUrl = Str(apiTrack?["baseUrl"]);
            var apiXmlTask =
                !string.IsNullOrEmpty(apiBaseUrl) && apiBaseUrl != Str(inlineTrack?["baseUrl"])
                    ? FetchCaptionXmlAsync(apiTrack!, chaptersTask, cancellationToken)
                    : null;

            // Prefer the API result, fall back to inline.
            var apiResult = apiXmlTask != null ? await apiXmlTask.ConfigureAwait(false) : null;
            if (apiResult != null)
            {
                return apiResult;
            }

            return inlineXmlTask != null ? await inlineXmlTask.ConfigureAwait(false) : null;
        }
        catch (Exception) when (!cancellationToken.IsCancellationRequested)
        {
            // Upstream logs the error and finds no transcript.
            return null;
        }
    }

    private JsonObject? GetInlineCaptionTrack()
    {
        var data = GetValidatedPlayerResponse();
        var tracks = GetCaptionTracks(data);
        if (tracks.Count == 0)
        {
            return null;
        }

        var track = PickCaptionTrack(tracks, data);
        return !string.IsNullOrEmpty(Str(track?["baseUrl"])) ? track : null;
    }

    private async Task<TranscriptData?> FetchCaptionXmlAsync(
        JsonObject track,
        Task<List<TranscriptChapter>> chaptersTask,
        CancellationToken cancellationToken
    )
    {
        try
        {
            // Validate the URL to prevent SSRF in server-side contexts.
            var baseUrl = Str(track["baseUrl"]);
            var captionUrl = new Uri(baseUrl!);
            if (!captionUrl.Host.EndsWith(".youtube.com", StringComparison.Ordinal))
            {
                return null;
            }

            var captionHeaders = new HeaderCollection();
            captionHeaders.Add("User-Agent", "Mozilla/5.0");
            if (!string.IsNullOrEmpty(Options.Language))
            {
                captionHeaders.Add("Accept-Language", Options.Language!);
            }

            var response = await FetchWithTimeoutAsync(
                    baseUrl!,
                    captionHeaders,
                    s_fetchTimeout,
                    cancellationToken: cancellationToken
                )
                .ConfigureAwait(false);
            if (!response.Ok)
            {
                return null;
            }

            var xml = ReadText(response);
            if (xml.Length == 0)
            {
                return null;
            }

            var chapters = await chaptersTask.ConfigureAwait(false);
            return ParseTranscriptXml(
                xml,
                NullIfEmpty(Str(track["languageCode"])) ?? "en",
                chapters
            );
        }
        catch (Exception) when (!cancellationToken.IsCancellationRequested)
        {
            return null;
        }
    }

    private async Task<JsonNode?> PostInnertubeAsync(
        string apiUrl,
        string context,
        string videoId,
        string? userAgent,
        CancellationToken cancellationToken
    )
    {
        var headers = new HeaderCollection();
        headers.Add("Content-Type", "application/json");
        if (userAgent != null)
        {
            headers.Add("User-Agent", userAgent);
        }

        if (!string.IsNullOrEmpty(Options.Language))
        {
            headers.Add("Accept-Language", Options.Language!);
        }

        var body = new JsonObject
        {
            ["context"] = JsonNode.Parse(context),
            ["videoId"] = videoId,
        }.ToJsonString();
        var response = await FetchWithTimeoutAsync(
                apiUrl,
                headers,
                s_fetchTimeout,
                "POST",
                body,
                cancellationToken
            )
            .ConfigureAwait(false);
        return response.Ok ? ParseJson(ReadText(response)) : null;
    }

    internal async Task<JsonNode?> FetchPlayerDataAsync(
        string videoId,
        CancellationToken cancellationToken
    )
    {
        // Try the iOS client first - it does not require a special User-Agent header,
        // so it works in browser extensions where User-Agent is a forbidden header.
        // Then the Android client (requires a matching User-Agent - works server-side
        // and in content scripts on youtube.com, but not from extension pages),
        // then the WEB client as the last API fallback.
        (string Context, string? UserAgent)[] clients =
        [
            (InnertubeIosContext, null),
            (InnertubeContext, InnertubeUserAgent),
            (InnertubeWebContext, null),
        ];
        foreach (var (context, userAgent) in clients)
        {
            try
            {
                var data = await PostInnertubeAsync(
                        InnertubeApiUrl,
                        context,
                        videoId,
                        userAgent,
                        cancellationToken
                    )
                    .ConfigureAwait(false);
                if (data != null && GetCaptionTracks(data).Count > 0)
                {
                    return data;
                }
            }
            catch (Exception) when (!cancellationToken.IsCancellationRequested)
            {
                // This client failed - fall through to the next one.
            }
        }

        // Last resort: inline data matching the requested video ID.
        var fallbackData = GetValidatedPlayerResponse(videoId);
        return GetCaptionTracks(fallbackData).Count > 0 ? fallbackData : null;
    }

    private async Task<List<TranscriptChapter>> FetchChaptersAsync(
        string videoId,
        CancellationToken cancellationToken
    )
    {
        var inlineChapters = GetInlineChapters();
        if (inlineChapters.Count > 0)
        {
            return inlineChapters;
        }

        try
        {
            var data = await PostInnertubeAsync(
                    InnertubeNextUrl,
                    InnertubeWebContext,
                    videoId,
                    null,
                    cancellationToken
                )
                .ConfigureAwait(false);
            if (data == null)
            {
                return [];
            }

            // Try chapterRenderer from the player bar (explicit chapters).
            var chapters = ExtractChaptersFromPlayerBar(data);
            if (chapters.Count > 0)
            {
                return chapters;
            }

            // Fall back to macroMarkersListItemRenderer from engagement panels
            // (auto-generated "Key moments" from description timestamps).
            return ExtractChaptersFromEngagementPanels(data);
        }
        catch (Exception) when (!cancellationToken.IsCancellationRequested)
        {
            return [];
        }
    }

    private static List<TranscriptChapter> ExtractChaptersFromPlayerBar(JsonNode? data)
    {
        var chapters = new List<TranscriptChapter>();
        if (
            Get(
                data,
                "playerOverlays",
                "playerOverlayRenderer",
                "decoratedPlayerBarRenderer",
                "decoratedPlayerBarRenderer",
                "playerBar",
                "multiMarkersPlayerBarRenderer",
                "markersMap"
            )
            is not JsonArray panels
        )
        {
            return chapters;
        }

        foreach (var panel in panels)
        {
            if (Get(panel, "value", "chapters") is not JsonArray markers)
            {
                continue;
            }

            foreach (var marker in markers)
            {
                var ch = Get(marker, "chapterRenderer");
                if (ch == null)
                {
                    continue;
                }

                var title = Str(Get(ch, "title", "simpleText")) ?? string.Empty;
                var startMs = Num(Get(ch, "timeRangeStartMillis"));
                if (title.Length > 0 && startMs != null)
                {
                    chapters.Add(
                        new TranscriptChapter { Title = title, Start = startMs.Value / 1000 }
                    );
                }
            }
        }

        return chapters;
    }

    private static List<TranscriptChapter> ExtractChaptersFromEngagementPanels(JsonNode? data)
    {
        var chapters = new List<TranscriptChapter>();
        if (Get(data, "engagementPanels") is not JsonArray panels)
        {
            return chapters;
        }

        foreach (var panel in panels)
        {
            var content = Get(panel, "engagementPanelSectionListRenderer", "content");
            if (Get(content, "macroMarkersListRenderer", "contents") is not JsonArray items)
            {
                continue;
            }

            foreach (var item in items)
            {
                var renderer = Get(item, "macroMarkersListItemRenderer");
                if (renderer == null)
                {
                    continue;
                }

                var title = Str(Get(renderer, "title", "simpleText")) ?? string.Empty;
                var timeStr = Str(Get(renderer, "timeDescription", "simpleText")) ?? string.Empty;
                if (title.Length == 0 || timeStr.Length == 0)
                {
                    continue;
                }

                var seconds = ParseTimestamp(timeStr);
                if (seconds != null)
                {
                    chapters.Add(new TranscriptChapter { Title = title, Start = seconds.Value });
                }
            }
        }

        return chapters;
    }

    private static double? ParseTimestamp(string ts)
    {
        var parts = ts.Split(':').Select(ToNumber).ToArray();
        if (parts.Any(double.IsNaN))
        {
            return null;
        }

        return parts.Length switch
        {
            3 => (parts[0] * 3600) + (parts[1] * 60) + parts[2],
            2 => (parts[0] * 60) + parts[1],
            _ => null,
        };
    }

    // JavaScript's Number(string): trims whitespace, an empty string is 0, anything unparseable is NaN.
    private static double ToNumber(string text)
    {
        var trimmed = text.Trim();
        if (trimmed.Length == 0)
        {
            return 0;
        }

        return double.TryParse(
            trimmed,
            NumberStyles.Float,
            CultureInfo.InvariantCulture,
            out var value
        )
            ? value
            : double.NaN;
    }

    internal TranscriptData? ParseTranscriptXml(
        string xml,
        string languageCode,
        List<TranscriptChapter> chapters
    )
    {
        var segments = new List<TranscriptSegment>();

        // Handle the srv3 format: <p t="ms" d="ms"><s>word</s>...</p>
        foreach (Match match in s_srv3Paragraph.Matches(xml))
        {
            if (
                !double.TryParse(
                    match.Groups[1].Value,
                    NumberStyles.Float,
                    CultureInfo.InvariantCulture,
                    out var startMs
                )
            )
            {
                continue;
            }

            var inner = match.Groups[2].Value;

            // Extract text from <s> children, or use the raw text.
            var text = string.Concat(
                s_srv3Segment.Matches(inner).Cast<Match>().Select(m => m.Groups[1].Value)
            );

            // Fall back to stripping all tags if there are no <s> elements.
            if (text.Length == 0)
            {
                text = s_tag.Replace(inner, string.Empty);
            }

            // Collapse subtitle line breaks to spaces.
            text = s_multiSpace.Replace(text.Replace('\n', ' '), " ");

            // Decode HTML entities.
            text = DecodeEntities(text);
            if (text.Trim().Length > 0)
            {
                segments.Add(new TranscriptSegment { Start = startMs / 1000, Text = text.Trim() });
            }
        }

        // Fall back to the simple format: <text start="s" dur="s">content</text>
        if (segments.Count == 0)
        {
            foreach (Match match in s_simpleText.Matches(xml))
            {
                if (
                    !double.TryParse(
                        match.Groups[1].Value,
                        NumberStyles.Float,
                        CultureInfo.InvariantCulture,
                        out var start
                    )
                )
                {
                    continue;
                }

                var text = DecodeEntities(
                    s_multiSpace.Replace(
                        s_tag.Replace(match.Groups[2].Value, string.Empty).Replace('\n', ' '),
                        " "
                    )
                );
                if (text.Trim().Length > 0)
                {
                    segments.Add(new TranscriptSegment { Start = start, Text = text.Trim() });
                }
            }
        }

        if (segments.Count == 0)
        {
            return null;
        }

        var groups = GroupTranscriptSegments(segments);
        var built = DefuddleTranscript.BuildTranscript("youtube", groups, chapters);
        return new TranscriptData
        {
            Html = built.Html,
            Text = built.Text,
            LanguageCode = languageCode,
        };
    }

    // The replacement order is upstream's: &amp; first, so "&amp;lt;" decodes twice.
    private static string DecodeEntities(string text)
    {
        var decoded = text.Replace("&amp;", "&")
            .Replace("&lt;", "<")
            .Replace("&gt;", ">")
            .Replace("&quot;", "\"")
            .Replace("&#39;", "'")
            .Replace("&apos;", "'");
        decoded = s_hexEntity.Replace(decoded, m => FromCodePoint(m, NumberStyles.HexNumber));
        return s_decEntity.Replace(decoded, m => FromCodePoint(m, NumberStyles.None));
    }

    // String.fromCodePoint: a lone surrogate is allowed, a number past U+10FFFF throws.
    private static string FromCodePoint(Match match, NumberStyles style)
    {
        var code = int.Parse(match.Groups[1].Value, style, CultureInfo.InvariantCulture);
        return code is >= 0xD800 and <= 0xDFFF
            ? ((char)code).ToString()
            : char.ConvertFromUtf32(code);
    }

    private string GetVideoId()
    {
        if (_videoId == null)
        {
            var uri = new Uri(Url);
            if (uri.Host == "youtu.be")
            {
                _videoId = uri.AbsolutePath.Substring(1);
            }
            else if (uri.AbsolutePath.Contains("/shorts/", StringComparison.Ordinal))
            {
                var afterShorts = uri.AbsolutePath.Split(["/shorts/"], StringSplitOptions.None)[1];
                _videoId = afterShorts.Split('/')[0];
            }
            else
            {
                _videoId = QueryParameter(uri.Query, "v") ?? string.Empty;
            }
        }

        return _videoId;
    }

    // URLSearchParams.get: the first value of the parameter, percent-decoded, with + as a space.
    private static string? QueryParameter(string query, string name)
    {
        foreach (var pair in query.TrimStart('?').Split('&'))
        {
            var separator = pair.IndexOf('=');
            var key = separator < 0 ? pair : pair.Substring(0, separator);
            if (Decode(key) == name)
            {
                return separator < 0 ? string.Empty : Decode(pair.Substring(separator + 1));
            }
        }

        return null;

        static string Decode(string value) => Uri.UnescapeDataString(value.Replace('+', ' '));
    }

    /// <summary>
    /// Groups raw transcript segments into readable blocks. If speaker markers (&gt;&gt; or -) are present, groups by speaker turn.
    /// Otherwise, groups by sentence boundaries.
    /// </summary>
    private static List<TranscriptSegment> GroupTranscriptSegments(List<TranscriptSegment> segments)
    {
        if (segments.Count == 0)
        {
            return [];
        }

        var hasSpeakerMarkers = segments.Any(s => s_speakerMarker.IsMatch(s.Text));
        return hasSpeakerMarkers ? GroupBySpeaker(segments) : GroupBySentence(segments);
    }

    /// <summary>
    /// Groups segments by speaker turns, then by sentences within each turn.
    /// Each "&gt;&gt;" or "- " marker starts a new speaker turn (with blank line separation).
    /// Within a turn, text is split at sentence boundaries for readability.
    /// Tracks alternating speaker identity (0/1).
    /// </summary>
    private static List<TranscriptSegment> GroupBySpeaker(List<TranscriptSegment> segments)
    {
        // First pass: collect segments into speaker turns.
        var turns = new List<SpeakerTurn>();
        SpeakerTurn? currentTurn = null;
        var speakerIndex = -1;
        var prevSegText = string.Empty;

        foreach (var seg in segments)
        {
            var isSpeakerChange = s_speakerMarker.IsMatch(seg.Text);
            var cleanText = s_speakerStrip.Replace(seg.Text, string.Empty, 1);

            // Only treat a marker as a real speaker change if the previous segment
            // ended at a sentence boundary - otherwise it is a mid-sentence
            // false positive from auto-captions.
            var prevEndsWithComma = s_trailingComma.IsMatch(prevSegText);
            var prevEndedSentence =
                (s_sentenceEnd.IsMatch(prevSegText) || prevSegText.Length == 0)
                && !prevEndsWithComma;
            var isRealSpeakerChange = isSpeakerChange && prevEndedSentence;

            if (isRealSpeakerChange)
            {
                if (currentTurn != null)
                {
                    turns.Add(currentTurn);
                }

                speakerIndex = (speakerIndex + 1) % 2;
                currentTurn = new SpeakerTurn
                {
                    Start = seg.Start,
                    Segments = [new TranscriptSegment { Start = seg.Start, Text = cleanText }],
                    SpeakerChange = true,
                    Speaker = speakerIndex,
                };
            }
            else
            {
                currentTurn ??= new SpeakerTurn { Start = seg.Start };
                currentTurn.Segments.Add(
                    new TranscriptSegment { Start = seg.Start, Text = cleanText }
                );
            }

            prevSegText = cleanText;
        }

        if (currentTurn != null)
        {
            turns.Add(currentTurn);
        }

        // Split turns that start with a short affirmative (for example "Mhm.", "Yeah.")
        // followed by longer text - the affirmative is likely the other speaker.
        SplitAffirmativeTurns(turns);

        // Second pass: split each turn into sentence groups, then merge longer
        // contiguous runs so interview answers do not get a timestamp per sentence.
        var groups = new List<TranscriptSegment>();
        foreach (var turn in turns)
        {
            var sentenceGroups =
                turn.Speaker == null
                    ? GroupBySentence(turn.Segments)
                    : MergeSentenceGroupsWithinTurn(GroupBySentence(turn.Segments));
            for (var i = 0; i < sentenceGroups.Count; i++)
            {
                groups.Add(
                    new TranscriptSegment
                    {
                        Start = sentenceGroups[i].Start,
                        Text = sentenceGroups[i].Text,
                        SpeakerChange = i == 0 && turn.SpeakerChange,
                        Speaker = turn.Speaker,
                    }
                );
            }
        }

        return groups;
    }

    /// <summary>
    /// Splits turns that start with a short affirmative response (for example "Mhm.", "Yeah.")
    /// followed by longer content. The affirmative belongs to the current speaker,
    /// but the rest is likely the other speaker (missed diarization in auto-captions).
    /// </summary>
    private static void SplitAffirmativeTurns(List<SpeakerTurn> turns)
    {
        for (var i = 0; i < turns.Count; i++)
        {
            var turn = turns[i];
            if (turn.Speaker == null || turn.Segments.Count == 0)
            {
                continue;
            }

            var firstSeg = turn.Segments[0];
            var match = s_affirmativePattern.Match(firstSeg.Text);
            if (!match.Success)
            {
                continue;
            }

            // Don't split if the affirmative ends with a comma - the speaker is continuing.
            if (s_trailingComma.IsMatch(match.Value))
            {
                continue;
            }

            // Check that there is substantial content after the affirmative.
            // Only split when the remainder is long enough to be a different speaker's
            // response, not just the same speaker continuing after an affirmative.
            var remainder = firstSeg.Text.Substring(match.Value.Length).Trim();
            var restSegments = turn.Segments.Skip(1).ToList();
            var restWords =
                ContentScorer.CountWords(remainder)
                + restSegments.Sum(s => ContentScorer.CountWords(s.Text));
            if (restWords < 30)
            {
                continue;
            }

            // Split: keep the affirmative in the current turn, move the rest to a new turn with the flipped speaker.
            var affirmativeText = match.Value.TrimEnd();
            var newRestSegments =
                remainder.Length > 0
                    ?
                    [
                        new TranscriptSegment { Start = firstSeg.Start, Text = remainder },
                        .. restSegments,
                    ]
                    : restSegments;
            var affirmativeTurn = new SpeakerTurn
            {
                Start = turn.Start,
                Segments =
                [
                    new TranscriptSegment { Start = firstSeg.Start, Text = affirmativeText },
                ],
                SpeakerChange = turn.SpeakerChange,
                Speaker = turn.Speaker,
            };
            var restTurn = new SpeakerTurn
            {
                // Upstream reads newRestSegments[0], which throws on an empty list. The remainder is empty
                // only when the rest segments carry the words, so the list is never empty here.
                Start = newRestSegments[0].Start,
                Segments = newRestSegments,
                SpeakerChange = true,
                Speaker = turn.Speaker == 0 ? 1 : 0,
            };
            turns.RemoveAt(i);
            turns.InsertRange(i, [affirmativeTurn, restTurn]);
            i++; // Skip the newly inserted rest turn.
        }
    }

    private static List<TranscriptSegment> MergeSentenceGroupsWithinTurn(
        List<TranscriptSegment> groups
    )
    {
        if (groups.Count <= 1)
        {
            return groups;
        }

        var merged = new List<TranscriptSegment>();
        var current = CloneSegment(groups[0]);
        var currentIsFirstInTurn = true;
        for (var i = 1; i < groups.Count; i++)
        {
            var next = groups[i];
            if (ShouldMergeSentenceGroups(current, next, currentIsFirstInTurn))
            {
                current.Text = $"{current.Text} {next.Text}";
                continue;
            }

            merged.Add(current);
            current = CloneSegment(next);
            currentIsFirstInTurn = false;
        }

        merged.Add(current);
        return merged;
    }

    private static TranscriptSegment CloneSegment(TranscriptSegment segment) =>
        new()
        {
            Start = segment.Start,
            Text = segment.Text,
            SpeakerChange = segment.SpeakerChange,
            Speaker = segment.Speaker,
        };

    private static bool ShouldMergeSentenceGroups(
        TranscriptSegment current,
        TranscriptSegment next,
        bool currentIsFirstInTurn
    )
    {
        var currentWords = ContentScorer.CountWords(current.Text);
        var nextWords = ContentScorer.CountWords(next.Text);

        if (
            IsShortStandaloneUtterance(current.Text, currentWords)
            || IsShortStandaloneUtterance(next.Text, nextWords)
        )
        {
            return false;
        }

        if (currentIsFirstInTurn && currentWords < FirstGroupMergeMinWords)
        {
            return false;
        }

        if (s_questionEnd.IsMatch(current.Text) || s_questionEnd.IsMatch(next.Text))
        {
            return false;
        }

        if (currentWords + nextWords > TurnMergeMaxWords)
        {
            return false;
        }

        return !(next.Start - current.Start > TurnMergeMaxSpanSeconds);
    }

    private static bool IsShortStandaloneUtterance(string text, int? words = null)
    {
        var w = words ?? ContentScorer.CountWords(text);
        return w > 0 && w <= ShortUtteranceMaxWords && s_sentenceEnd.IsMatch(text);
    }

    /// <summary>
    /// Groups segments by sentence boundaries for transcripts without speaker markers.
    /// Accumulates text until a segment ends with sentence-ending punctuation (.!?),
    /// or until a very large time gap between segments.
    /// </summary>
    private static List<TranscriptSegment> GroupBySentence(List<TranscriptSegment> segments)
    {
        var groups = new List<TranscriptSegment>();
        var pending = new List<TranscriptSegment>();

        void PushGroup(List<TranscriptSegment> segs)
        {
            var text = string.Join(" ", segs.Select(s => s.Text)).Trim();
            if (text.Length > 0)
            {
                groups.Add(new TranscriptSegment { Start = segs[0].Start, Text = text });
            }
        }

        void FlushAll()
        {
            if (pending.Count == 0)
            {
                return;
            }

            PushGroup(pending);
            pending.Clear();
        }

        void FlushUpTo(int idx)
        {
            if (idx <= 0)
            {
                return;
            }

            var head = pending.GetRange(0, idx);
            pending.RemoveRange(0, idx);
            PushGroup(head);
        }

        foreach (var seg in segments)
        {
            // YouTube often emits sparse caption windows 10-15s apart even when the
            // sentence is still continuing, so only treat very large gaps as breaks.
            if (
                pending.Count > 0
                && seg.Start - pending[pending.Count - 1].Start > TranscriptGroupGapSeconds
            )
            {
                FlushAll();
            }

            pending.Add(seg);

            if (s_sentenceEnd.IsMatch(seg.Text))
            {
                FlushAll();
                continue;
            }

            // For unpunctuated ASR transcripts, break at the best natural
            // point once the group exceeds TranscriptMaxGroupSeconds.
            if (seg.Start - pending[0].Start >= TranscriptMaxGroupSeconds)
            {
                var breakIdx = FindNaturalBreak(pending);
                if (breakIdx > 0 && breakIdx < pending.Count)
                {
                    FlushUpTo(breakIdx);
                }
                else
                {
                    FlushAll();
                }
            }
        }

        FlushAll();
        return groups;
    }

    /// <summary>
    /// Finds the best natural break point in a list of segments.
    /// Prefers mid-text sentence boundaries (". A") over gap-based breaks.
    /// May splice a segment in two when a sentence boundary is found mid-text.
    /// Returns the index to break BEFORE (that is, flush segments 0..idx-1).
    /// </summary>
    private static int FindNaturalBreak(List<TranscriptSegment> segments)
    {
        if (segments.Count <= 1)
        {
            return -1;
        }

        var minStart = segments[0].Start + (TranscriptMaxGroupSeconds / 2);

        // Priority 1: last segment containing a mid-text sentence boundary.
        // Split that segment so the boundary falls at a clean edge.
        for (var i = segments.Count - 1; i >= 0; i--)
        {
            if (segments[i].Start < minStart)
            {
                break;
            }

            var match = s_midTextSentenceBoundary.Match(segments[i].Text);
            if (match.Success)
            {
                var before = match.Groups[1].Success
                    ? match.Groups[1].Value
                    : match.Groups[3].Value;
                var after = match.Groups[2].Success ? match.Groups[2].Value : match.Groups[4].Value;
                var start = segments[i].Start;
                segments.RemoveAt(i);
                segments.InsertRange(
                    i,
                    [
                        new TranscriptSegment { Start = start, Text = before },
                        new TranscriptSegment { Start = start, Text = after },
                    ]
                );
                return i + 1;
            }
        }

        // Priority 2: largest gap (natural pause) in the eligible range.
        var bestIdx = -1;
        double bestGap = 0;
        for (var i = 1; i < segments.Count; i++)
        {
            if (segments[i].Start < minStart)
            {
                continue;
            }

            var gap = segments[i].Start - segments[i - 1].Start;
            if (gap >= bestGap)
            {
                bestGap = gap;
                bestIdx = i;
            }
        }

        return bestIdx;
    }

    // JSON helpers. A missing or null property reads as null, like undefined upstream.
    private static JsonNode? Get(JsonNode? node, params string[] path)
    {
        foreach (var key in path)
        {
            if (node is not JsonObject obj)
            {
                return null;
            }

            node = obj[key];
        }

        return node;
    }

    private static string? Str(JsonNode? node) =>
        node is JsonValue value && value.TryGetValue<string>(out var text) ? text : null;

    private static double? Num(JsonNode? node) =>
        node is JsonValue value && value.TryGetValue<double>(out var number) ? number : null;

    private static bool IsTruthy(JsonNode? node) =>
        node switch
        {
            null => false,
            JsonValue value when value.TryGetValue<string>(out var text) => text.Length > 0,
            JsonValue value when value.TryGetValue<bool>(out var flag) => flag,
            JsonValue value when value.TryGetValue<double>(out var number) => number != 0
                && !double.IsNaN(number),
            _ => true,
        };

    // The first truthy node, like the || chain upstream, or the last node when none is.
    private static JsonNode? FirstTruthy(params JsonNode?[] nodes) =>
        nodes.FirstOrDefault(IsTruthy) ?? nodes[nodes.Length - 1];

    private static string? NullIfEmpty(string? value) => string.IsNullOrEmpty(value) ? null : value;

    private static string Slice(string text, int length) =>
        text.Length <= length ? text : text.Substring(0, length);

    private sealed record TranscriptSelectors(
        string Segments,
        string Timestamp,
        string Text,
        string? Chapters
    );

    private sealed class SpeakerTurn
    {
        public double Start { get; init; }

        public List<TranscriptSegment> Segments { get; init; } = [];

        public bool SpeakerChange { get; init; }

        public int? Speaker { get; init; }
    }
}
