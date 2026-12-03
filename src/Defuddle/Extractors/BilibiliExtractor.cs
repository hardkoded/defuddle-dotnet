// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using AngleSharp.Dom;

namespace Defuddle;

/// <summary>Extracts Bilibili video pages, with subtitles as the transcript. Maps to <c>BilibiliExtractor</c> in <c>defuddle/src/extractors/bilibili.ts</c>.</summary>
internal sealed class BilibiliExtractor(
    IDocument document,
    string url,
    IReadOnlyList<JsonNode?>? schemaOrgData,
    ExtractorOptions? options
) : BaseExtractor(document, url, schemaOrgData, options)
{
    private const double TranscriptGroupGapSeconds = 20;
    private const double TranscriptMaxGroupSeconds = 30;
    private const int TranscriptCacheLimit = 300;
    private static readonly TimeSpan s_fetchTimeout = TimeSpan.FromMilliseconds(4000);
    private static readonly TimeSpan s_regexTimeout = TimeSpan.FromSeconds(2);

    private static readonly Regex s_bvidPath = new(
        @"/video/(BV[0-9A-Za-z]+)/?",
        RegexOptions.None,
        s_regexTimeout
    );

    // The cache is shared by all extractors, so it is guarded by a lock. It holds only transcripts that were found.
    private static readonly object s_transcriptCacheLock = new();
    private static readonly Dictionary<string, TranscriptData> s_transcriptCache = [];
    private static readonly Queue<string> s_transcriptCacheKeys = new();

    private string? _bvid;

    public override bool CanExtract() => GetBvid().Length > 0;

    public override bool CanExtractAsync() => CanExtract();

    public override bool PrefersAsync() => true;

    public override ExtractorResult Extract() => BuildResult();

    public override async Task<ExtractorResult> ExtractAsync(
        CancellationToken cancellationToken = default
    )
    {
        var bvid = GetBvid();
        if (bvid.Length == 0)
        {
            return BuildResult();
        }

        var view = await FetchViewDataAsync(bvid, cancellationToken).ConfigureAwait(false);
        if (view == null)
        {
            return BuildResult();
        }

        var aid = Num(view["aid"]);
        var pages = view["pages"] is JsonArray array ? array : [];
        var pageNumber = GetPageNumber();
        var pageInfo =
            (
                pages.Count > 0
                    ? (pageNumber - 1 < pages.Count ? pages[pageNumber - 1] : null) ?? pages[0]
                    : null
            ) as JsonObject;
        var cid = Num(pageInfo?["cid"]);
        var preferredLang = NormalizeLanguageCode(Options.Language);
        var hasIds = aid is { } a && a != 0 && cid is { } c && c != 0;
        var cacheKey = hasIds ? $"{bvid}:{FormatNumber(cid!.Value)}:{preferredLang}" : string.Empty;

        TranscriptData? transcript = null;
        if (hasIds)
        {
            if (cacheKey.Length > 0 && TryGetCachedTranscript(cacheKey, out var cached))
            {
                transcript = cached;
            }
            else
            {
                transcript = await FetchTranscriptAsync(
                        aid!.Value,
                        cid!.Value,
                        bvid,
                        cancellationToken
                    )
                    .ConfigureAwait(false);
                // Only cache successes. A failed lookup is often transient
                // (the player API sometimes returns no subtitle tracks).
                if (cacheKey.Length > 0 && transcript != null)
                {
                    SetCachedTranscript(cacheKey, transcript);
                }
            }
        }

        return BuildResult(transcript, view, pageInfo, pageNumber);
    }

    private static bool TryGetCachedTranscript(string key, out TranscriptData? transcript)
    {
        lock (s_transcriptCacheLock)
        {
            return s_transcriptCache.TryGetValue(key, out transcript);
        }
    }

    private static void SetCachedTranscript(string key, TranscriptData transcript)
    {
        lock (s_transcriptCacheLock)
        {
            // A Map keeps the insertion position of a key that is set again.
            if (!s_transcriptCache.ContainsKey(key))
            {
                s_transcriptCacheKeys.Enqueue(key);
            }

            s_transcriptCache[key] = transcript;
            if (s_transcriptCache.Count > TranscriptCacheLimit)
            {
                s_transcriptCache.Remove(s_transcriptCacheKeys.Dequeue());
            }
        }
    }

    internal string GetBvid()
    {
        if (_bvid != null)
        {
            return _bvid;
        }

        try
        {
            var uri = new Uri(Url);
            var match = s_bvidPath.Match(uri.AbsolutePath);
            _bvid = match.Success ? match.Groups[1].Value : string.Empty;
        }
        catch (UriFormatException)
        {
            _bvid = string.Empty;
        }

        return _bvid;
    }

    internal int GetPageNumber()
    {
        try
        {
            var uri = new Uri(Url);
            var raw = "1";
            foreach (var pair in uri.Query.TrimStart('?').Split('&'))
            {
                var separator = pair.IndexOf('=');
                if ((separator < 0 ? pair : pair.Substring(0, separator)) == "p")
                {
                    var value = separator < 0 ? string.Empty : pair.Substring(separator + 1);
                    if (value.Length > 0)
                    {
                        raw = Uri.UnescapeDataString(value.Replace('+', ' '));
                    }

                    break;
                }
            }

            // parseInt reads the leading digits and ignores the rest.
            var digits = Regex.Match(
                raw.Trim(),
                @"^[+-]?[0-9]+",
                RegexOptions.None,
                s_regexTimeout
            );
            return
                digits.Success
                && int.TryParse(
                    digits.Value,
                    NumberStyles.AllowLeadingSign,
                    CultureInfo.InvariantCulture,
                    out var p
                )
                && p > 0
                ? p
                : 1;
        }
        catch (UriFormatException)
        {
            return 1;
        }
    }

    private static string FormatDescription(string desc)
    {
        var safe = DefuddleDom.EscapeHtml(desc).Replace("\n", "<br>");
        return safe.Length > 0 ? $"<p>{safe}</p>" : string.Empty;
    }

    private static string BuildEmbedHtml(string bvid, int pageNumber)
    {
        var src =
            $"https://player.bilibili.com/player.html?bvid={Uri.EscapeDataString(bvid)}&page={pageNumber}&high_quality=1&danmaku=0";
        return $"<iframe width=\"560\" height=\"315\" src=\"{src}\" title=\"Bilibili video player\" frameborder=\"0\" allowfullscreen></iframe>";
    }

    private ExtractorResult BuildResult(
        TranscriptData? transcript = null,
        JsonObject? view = null,
        JsonObject? pageInfo = null,
        int? pageNumber = null
    )
    {
        var bvid = GetBvid();
        var title =
            Str(view?["title"]) is { Length: > 0 } viewTitle ? viewTitle
            : Document.Title is { Length: > 0 } documentTitle ? documentTitle
            : string.Empty;
        var author = Str(Get(Get(view, "owner"), "name")) ?? string.Empty;
        var desc = Str(view?["desc"]) ?? string.Empty;
        var description = (desc.Length <= 200 ? desc : desc.Substring(0, 200)).Trim();
        var image = Str(view?["pic"]) ?? string.Empty;
        var published =
            Num(view?["pubdate"]) is { } pubdate && pubdate != 0
                ? DateTimeOffset
                    .FromUnixTimeMilliseconds((long)(pubdate * 1000))
                    .UtcDateTime.ToString(
                        "yyyy-MM-dd'T'HH:mm:ss.fff'Z'",
                        CultureInfo.InvariantCulture
                    )
                : string.Empty;

        var contentHtml = string.Empty;
        if (bvid.Length > 0)
        {
            contentHtml += BuildEmbedHtml(bvid, pageNumber ?? GetPageNumber());
        }

        if (desc.Length > 0)
        {
            contentHtml += FormatDescription(desc);
        }

        if (!string.IsNullOrEmpty(transcript?.Html))
        {
            contentHtml += transcript!.Html;
        }

        var variables = new Dictionary<string, string>
        {
            ["title"] = title,
            ["author"] = author,
            ["site"] = "Bilibili",
            ["image"] = image,
            ["published"] = published,
            ["description"] = description,
        };

        if (Str(pageInfo?["part"]) is { Length: > 0 } part)
        {
            variables["part"] = part;
        }

        if (!string.IsNullOrEmpty(transcript?.Text))
        {
            variables["transcript"] = transcript!.Text;
        }

        if (!string.IsNullOrEmpty(transcript?.LanguageCode))
        {
            variables["language"] = transcript!.LanguageCode!;
        }

        var extractedContent = new Dictionary<string, string> { ["videoId"] = bvid };
        if (Num(pageInfo?["cid"]) is { } cid && cid != 0)
        {
            extractedContent["cid"] = FormatNumber(cid);
        }

        return new ExtractorResult
        {
            Content = contentHtml,
            ContentHtml = contentHtml,
            ExtractedContent = extractedContent,
            Variables = variables,
        };
    }

    internal static string NormalizeLanguageCode(string? code) =>
        (code ?? string.Empty).Trim().Replace('_', '-').ToLowerInvariant();

    internal static SubtitleTrack? PickSubtitleTrack(
        List<SubtitleTrack> tracks,
        string? preferredLang
    )
    {
        if (tracks.Count == 0)
        {
            return null;
        }

        var pref = NormalizeLanguageCode(preferredLang);
        var prefBase = pref.Length > 0 ? pref.Split('-')[0] : string.Empty;

        var ranked = tracks
            .Select(
                (t, index) =>
                {
                    var code = NormalizeLanguageCode(t.Lan);
                    var prefScore = 3;
                    if (pref.Length > 0)
                    {
                        if (code == pref)
                        {
                            prefScore = 0;
                        }
                        else if (prefBase.Length > 0 && code == prefBase)
                        {
                            prefScore = 1;
                        }
                        else if (prefBase.Length > 0 && code.Split('-')[0] == prefBase)
                        {
                            prefScore = 2;
                        }
                    }

                    var aiScore = t.IsAiSubtitle == true || IsLikelyAiDoc(t.LanDoc) ? 1 : 0;
                    return new RankedTrack(
                        t,
                        prefScore,
                        aiScore,
                        LangPriority(code),
                        t.Id ?? 9007199254740991d,
                        NormalizeDoc(t.LanDoc),
                        StableUrlKey(t.SubtitleUrl),
                        index
                    );
                }
            )
            .ToList();

        ranked.Sort(
            (a, b) =>
            {
                if (a.PrefScore != b.PrefScore)
                {
                    return a.PrefScore.CompareTo(b.PrefScore);
                }

                if (a.AiScore != b.AiScore)
                {
                    return a.AiScore.CompareTo(b.AiScore);
                }

                if (a.Lp != b.Lp)
                {
                    return a.Lp.CompareTo(b.Lp);
                }

                if (a.Id != b.Id)
                {
                    return a.Id.CompareTo(b.Id);
                }

                if (a.Doc != b.Doc)
                {
                    return string.Compare(a.Doc, b.Doc, StringComparison.InvariantCulture);
                }

                if (a.UrlKey != b.UrlKey)
                {
                    return string.Compare(a.UrlKey, b.UrlKey, StringComparison.InvariantCulture);
                }

                return a.Index.CompareTo(b.Index);
            }
        );
        return ranked[0].Track;

        static string NormalizeDoc(string? doc) => (doc ?? string.Empty).Trim().ToLowerInvariant();

        static bool IsLikelyAiDoc(string? doc)
        {
            var d = NormalizeDoc(doc);
            return d.Contains("ai", StringComparison.Ordinal)
                || d.Contains("auto", StringComparison.Ordinal)
                || d.Contains("自动", StringComparison.Ordinal);
        }

        // Stable language preference when no explicit language is provided.
        static int LangPriority(string code) =>
            code is "zh-cn" or "zh-hans" ? 0
            : code == "zh" ? 1
            : code.StartsWith("zh-", StringComparison.Ordinal) ? 2
            : code == "en" || code.StartsWith("en-", StringComparison.Ordinal) ? 3
            : 4;

        static string StableUrlKey(string? u)
        {
            var input = (u ?? string.Empty).Trim();
            if (input.Length == 0)
            {
                return string.Empty;
            }

            if (
                Uri.TryCreate(
                    input.StartsWith("//", StringComparison.Ordinal) ? $"https:{input}" : input,
                    UriKind.Absolute,
                    out var parsed
                )
                // A rooted path is not a URL, but System.Uri reads it as a file path on Unix.
                && (!parsed.IsFile || input.StartsWith("file:", StringComparison.OrdinalIgnoreCase))
            )
            {
                return $"{parsed.Host.ToLowerInvariant()}{parsed.AbsolutePath}";
            }

            return input.Split('?')[0].Split('#')[0];
        }
    }

    private async Task<JsonObject?> FetchViewDataAsync(
        string bvid,
        CancellationToken cancellationToken
    )
    {
        try
        {
            var url =
                $"https://api.bilibili.com/x/web-interface/view?bvid={Uri.EscapeDataString(bvid)}";
            // Upstream sends `credentials: 'include'`. A fetch of this port has no cookie jar to include.
            var response = await FetchWithTimeoutAsync(
                    url,
                    JsonHeaders(),
                    s_fetchTimeout,
                    cancellationToken: cancellationToken
                )
                .ConfigureAwait(false);
            if (!response.Ok)
            {
                return null;
            }

            var json = ReadJson(response);
            return Num(json?["code"]) == 0 ? json?["data"] as JsonObject : null;
        }
        catch (Exception) when (!cancellationToken.IsCancellationRequested)
        {
            return null;
        }
    }

    private static HeaderCollection JsonHeaders()
    {
        var headers = new HeaderCollection();
        headers.Add("Accept", "application/json");
        return headers;
    }

    internal static List<SubtitleTrack> ParseSubtitleTracks(JsonNode? json)
    {
        var subtitle = Get(Get(json, "data"), "subtitle");
        JsonNode?[] candidates =
        [
            Get(subtitle, "subtitles"),
            Get(subtitle, "list"),
            Get(subtitle, "tracks"),
        ];
        foreach (var cand in candidates)
        {
            if (cand is not JsonArray array)
            {
                continue;
            }

            return
            [
                .. array
                    .Select(t => new SubtitleTrack
                    {
                        Lan = ToJsString(
                            Coalesce(Get(t, "lan"), Get(t, "lang"), Get(t, "language"))
                        ) ?? string.Empty,
                        LanDoc = IsTruthy(Get(t, "lan_doc")) ? ToJsString(Get(t, "lan_doc")) : null,
                        SubtitleUrl = ToJsString(
                            Coalesce(Get(t, "subtitle_url"), Get(t, "subtitleUrl"), Get(t, "url"))
                        ) ?? string.Empty,
                        Id = Num(Get(t, "id")) ?? Num(Get(t, "subtitle_id")),
                        IsAiSubtitle = Bool(Get(t, "is_ai_subtitle"))
                            ?? (Num(Get(t, "ai_type")) is { } ai ? ai > 0 : null),
                    })
                    .Where(t => t.Lan.Length > 0 && t.SubtitleUrl.Length > 0),
            ];
        }

        return [];
    }

    private async Task<List<SubtitleTrack>> FetchPlayerV2Async(
        string url,
        CancellationToken cancellationToken
    )
    {
        var response = await FetchWithTimeoutAsync(
                url,
                JsonHeaders(),
                s_fetchTimeout,
                cancellationToken: cancellationToken
            )
            .ConfigureAwait(false);
        if (!response.Ok)
        {
            return [];
        }

        var json = ReadJson(response);
        return Num(json?["code"]) == 0 ? ParseSubtitleTracks(json) : [];
    }

    private async Task<TranscriptData?> FetchTranscriptAsync(
        double aid,
        double cid,
        string bvid,
        CancellationToken cancellationToken
    )
    {
        try
        {
            // Deterministic API order to minimize drift across repeated extraction:
            // 1) wbi/v2 (most complete), 2) v2 with bvid+cid, 3) v2 with aid+cid.
            var bvidParam = Uri.EscapeDataString(bvid);
            var aidParam = Uri.EscapeDataString(FormatNumber(aid));
            var cidParam = Uri.EscapeDataString(FormatNumber(cid));
            var urlWbi =
                $"https://api.bilibili.com/x/player/wbi/v2?bvid={bvidParam}&aid={aidParam}&cid={cidParam}";
            var urlBvid = $"https://api.bilibili.com/x/player/v2?bvid={bvidParam}&cid={cidParam}";
            var urlAid = $"https://api.bilibili.com/x/player/v2?aid={aidParam}&cid={cidParam}";

            var tracks = await FetchPlayerV2Async(urlWbi, cancellationToken).ConfigureAwait(false);
            if (tracks.Count == 0)
            {
                tracks = await FetchPlayerV2Async(urlBvid, cancellationToken).ConfigureAwait(false);
                if (tracks.Count == 0)
                {
                    tracks = await FetchPlayerV2Async(urlAid, cancellationToken)
                        .ConfigureAwait(false);
                }
            }

            if (tracks.Count == 0)
            {
                return null;
            }

            var picked = PickSubtitleTrack(tracks, Options.Language);
            if (string.IsNullOrEmpty(picked?.SubtitleUrl))
            {
                return null;
            }

            var subtitleUrl = NormalizeSubtitleUrl(picked!.SubtitleUrl);
            if (subtitleUrl == null || !IsAllowedSubtitleHost(subtitleUrl))
            {
                return null;
            }

            // Do not set User-Agent on these requests. It is a forbidden header in
            // browsers, and Firefox extensions send it anyway, which triggers a CORS
            // preflight that the subtitle CDN rejects with 405.
            var subtitleResponse = await FetchWithTimeoutAsync(
                    subtitleUrl.AbsoluteUri,
                    JsonHeaders(),
                    s_fetchTimeout,
                    cancellationToken: cancellationToken
                )
                .ConfigureAwait(false);
            if (!subtitleResponse.Ok)
            {
                return null;
            }

            var transcript = ParseSubtitleJson(ReadJson(subtitleResponse));
            return transcript == null
                ? null
                : new TranscriptData
                {
                    Html = transcript.Html,
                    Text = transcript.Text,
                    LanguageCode = picked.Lan,
                };
        }
        catch (Exception) when (!cancellationToken.IsCancellationRequested)
        {
            return null;
        }
    }

    internal static Uri? NormalizeSubtitleUrl(string url)
    {
        var trimmed = (url ?? string.Empty).Trim();
        if (trimmed.Length == 0)
        {
            return null;
        }

        // Bilibili often returns protocol-relative URLs: //i0.hdslb.com/...
        var normalized = trimmed.StartsWith("//", StringComparison.Ordinal)
            ? $"https:{trimmed}"
            : trimmed;
        if (!Uri.TryCreate(normalized, UriKind.Absolute, out var parsed))
        {
            return null;
        }

        return parsed.Scheme == Uri.UriSchemeHttps ? parsed : null;
    }

    internal static bool IsAllowedSubtitleHost(Uri url)
    {
        var host = url.Host.ToLowerInvariant();
        return host.EndsWith(".hdslb.com", StringComparison.Ordinal)
            || host.EndsWith(".bilibili.com", StringComparison.Ordinal);
    }

    internal static BuiltTranscript? ParseSubtitleJson(JsonNode? json)
    {
        var lines = json?["body"] is JsonArray body ? body : [];
        var cleaned = new List<SubtitleLine>();
        foreach (var l in lines)
        {
            // Reading a property of null throws upstream, which fails the transcript.
            if (l == null)
            {
                throw new JsonException("null line");
            }

            var from = Num(Get(l, "from"));
            var start = from ?? double.NaN;
            var end = Num(Get(l, "to")) ?? from ?? double.NaN;
            var text = (Str(Get(l, "content")) ?? string.Empty).Trim();
            if (!double.IsNaN(start) && !double.IsInfinity(start) && text.Length > 0)
            {
                cleaned.Add(new SubtitleLine(start, end, text));
            }
        }

        if (cleaned.Count == 0)
        {
            return null;
        }

        var segments = GroupSubtitleLines([.. cleaned.OrderBy(l => l.Start)]);
        return DefuddleTranscript.BuildTranscript("bilibili", segments);
    }

    internal static List<TranscriptSegment> GroupSubtitleLines(List<SubtitleLine> lines)
    {
        var groups = new List<TranscriptSegment>();
        var currentStart = lines[0].Start;
        var currentEnd = lines[0].End;
        var currentText = lines[0].Text;

        void Flush()
        {
            var normalized = Regex
                .Replace(currentText, @"\s+", " ", RegexOptions.None, s_regexTimeout)
                .Trim();
            if (normalized.Length == 0)
            {
                return;
            }

            groups.Add(
                new TranscriptSegment
                {
                    Start = Math.Max(0, Math.Floor(currentStart)),
                    Text = normalized,
                    SpeakerChange = groups.Count > 0,
                }
            );
        }

        for (var i = 1; i < lines.Count; i++)
        {
            var line = lines[i];
            var gap = line.Start - currentEnd;
            var span = Math.Max(line.End, line.Start) - currentStart;
            var shouldSplit = gap > TranscriptGroupGapSeconds || span > TranscriptMaxGroupSeconds;
            if (shouldSplit)
            {
                Flush();
                currentStart = line.Start;
                currentEnd = line.End;
                currentText = line.Text;
                continue;
            }

            currentText = ConcatTranscriptText(currentText, line.Text);
            currentEnd = Math.Max(currentEnd, line.End);
        }

        Flush();
        return groups;
    }

    internal static string ConcatTranscriptText(string prev, string next)
    {
        var a = (prev ?? string.Empty).TrimEnd();
        var b = (next ?? string.Empty).TrimStart();
        if (a.Length == 0)
        {
            return b;
        }

        if (b.Length == 0)
        {
            return a;
        }

        // Han characters join without a space. Every other pair is joined with one, Latin letters and digits included.
        return IsHan(a[a.Length - 1]) && IsHan(b[0]) ? a + b : $"{a} {b}";

        static bool IsHan(char c) => c >= '一' && c <= '鿿';
    }

    // JSON helpers. A missing or null property reads as null, like undefined upstream.
    private static JsonNode? Get(JsonNode? node, string key) =>
        node is JsonObject obj ? obj[key] : null;

    private static string? Str(JsonNode? node) =>
        node is JsonValue value && value.TryGetValue<string>(out var text) ? text : null;

    private static double? Num(JsonNode? node) =>
        node is JsonValue value && value.TryGetValue<double>(out var number) ? number : null;

    private static bool? Bool(JsonNode? node) =>
        node is JsonValue value && value.TryGetValue<bool>(out var flag) ? flag : null;

    private static JsonNode? Coalesce(params JsonNode?[] nodes) =>
        nodes.FirstOrDefault(n => n != null);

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

    // JavaScript's String(value) for the JSON values of an API response.
    private static string? ToJsString(JsonNode? node) =>
        node switch
        {
            null => null,
            JsonValue value when value.TryGetValue<string>(out var text) => text,
            JsonValue value when value.TryGetValue<double>(out var number) => FormatNumber(number),
            JsonValue value when value.TryGetValue<bool>(out var flag) => flag ? "true" : "false",
            _ => node.ToJsonString(),
        };

    private static string FormatNumber(double number) =>
        number.ToString("R", CultureInfo.InvariantCulture);

    internal sealed class SubtitleTrack
    {
        public string Lan { get; init; } = string.Empty;

        public string? LanDoc { get; init; }

        public string SubtitleUrl { get; init; } = string.Empty;

        public double? Id { get; init; }

        public bool? IsAiSubtitle { get; init; }
    }

    private sealed record RankedTrack(
        SubtitleTrack Track,
        int PrefScore,
        int AiScore,
        int Lp,
        double Id,
        string Doc,
        string UrlKey,
        int Index
    );

    internal sealed record SubtitleLine(double Start, double End, string Text);
}
