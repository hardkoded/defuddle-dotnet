// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

using System.Globalization;
using System.Text;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using AngleSharp.Dom;

namespace Defuddle;

/// <summary>
/// Extracts an X post or article through the FxTwitter API, falling back to oEmbed. Maps to <c>XOembedExtractor</c> in
/// <c>defuddle/src/extractors/x-oembed.ts</c>.
/// </summary>
internal sealed class XOembedExtractor : BaseExtractor
{
    private static readonly TimeSpan s_fetchTimeout = TimeSpan.FromMilliseconds(4000);

    private static readonly Regex s_statusUrl = new(
        @"/(status|article)/[0-9]+",
        RegexOptions.None,
        TimeSpan.FromSeconds(2)
    );
    private static readonly Regex s_fxTwitterUrl = new(
        @"/([a-zA-Z0-9_][a-zA-Z0-9_]{0,14})/(status|article)/([0-9]+)",
        RegexOptions.None,
        TimeSpan.FromSeconds(2)
    );
    private static readonly Regex s_tag = new(
        @"<[^>]*>",
        RegexOptions.None,
        TimeSpan.FromSeconds(2)
    );

    // The characters of the JavaScript \s class.
    private static readonly Regex s_whitespace = new(
        @"[\s\uFEFF-[\u0085]]+",
        RegexOptions.None,
        TimeSpan.FromSeconds(2)
    );
    private static readonly Regex s_paragraphBreak = new(
        @"\n\n+",
        RegexOptions.None,
        TimeSpan.FromSeconds(2)
    );
    private static readonly Regex s_codeFence = new(
        @"^```([A-Za-z0-9_]*)\n([\s\S]*?)\n?```\z",
        RegexOptions.None,
        TimeSpan.FromSeconds(2)
    );

    public XOembedExtractor(
        IDocument document,
        string url,
        IReadOnlyList<JsonNode?>? schemaOrgData,
        ExtractorOptions? options
    )
        : base(document, url, schemaOrgData, options) { }

    public override bool CanExtract() => false;

    public override ExtractorResult Extract() =>
        new() { Content = string.Empty, ContentHtml = string.Empty };

    public override bool CanExtractAsync() => s_statusUrl.IsMatch(Url);

    public override bool PrefersAsync()
    {
        // If the page DOM already contains rendered tweets, the sync DOM-based
        // TwitterExtractor produces strictly richer output (the full thread plus
        // replies) than oEmbed/FxTwitter, which return only the single main
        // tweet. Defer to the DOM in that case. Only prefer the async network
        // path when there is no rendered tweet content to read, e.g. a
        // server-side fetch of X's JS shell.
        if (Document.QuerySelector("article[data-testid=\"tweet\"]") != null)
        {
            return false;
        }

        // There is no browser window in .NET.
        return true;
    }

    public override async Task<ExtractorResult> ExtractAsync(
        CancellationToken cancellationToken = default
    )
    {
        // Try FxTwitter first. It has full tweet text and media.
        var fxResult = await TryExtractFxTwitterAsync(cancellationToken).ConfigureAwait(false);
        if (fxResult != null)
        {
            return fxResult;
        }

        // Fall back to oEmbed (truncates long tweets but always available)
        return await ExtractOembedAsync(cancellationToken).ConfigureAwait(false);
    }

    private async Task<ExtractorResult> ExtractOembedAsync(CancellationToken cancellationToken)
    {
        var oembedUrl =
            $"https://publish.twitter.com/oembed?url={EncodeUriComponent(Url)}&omit_script=true";
        var data = await FetchJsonAsync(oembedUrl, null, "oEmbed", cancellationToken)
            .ConfigureAwait(false);

        // Parse the oEmbed HTML to extract tweet text
        var div = Document.CreateElement("div");
        div.AppendChild(DefuddleDom.ParseHtml(Document, Str(data["html"]) ?? string.Empty));

        // The oEmbed HTML contains a <blockquote> with <p> tags for text
        // and an <a> tag for the date
        var blockquote = div.QuerySelector("blockquote");
        var paragraphs = blockquote?.QuerySelectorAll("p") ?? Enumerable.Empty<IElement>();
        var tweetText = string.Join(
            "\n",
            paragraphs.Select(p => $"<p>{DefuddleDom.SerializeHtml(p)}</p>")
        );

        var authorUrl = Str(data["author_url"]);
        var handle = !string.IsNullOrEmpty(authorUrl)
            ? $"@{authorUrl!.Split('/').Last()}"
            : string.Empty;

        var contentHtml = DefuddleComments.BuildContentHtml("twitter", tweetText, string.Empty);
        var author = handle.Length > 0 ? handle : Str(data["author_name"]) ?? string.Empty;
        var description = s_whitespace.Replace(
            Truncate(s_tag.Replace(tweetText, string.Empty).TrimJs(), 140),
            " "
        );

        return new ExtractorResult
        {
            Content = contentHtml,
            ContentHtml = contentHtml,
            Variables = new Dictionary<string, string>
            {
                ["title"] = PostTitle(author, "X"),
                ["author"] = author,
                ["site"] = "X (Twitter)",
                ["description"] = description,
            },
        };
    }

    private async Task<ExtractorResult?> TryExtractFxTwitterAsync(
        CancellationToken cancellationToken
    )
    {
        var match = s_fxTwitterUrl.Match(Url);
        if (!match.Success)
        {
            return null;
        }

        try
        {
            var data = await FetchFxTwitterAsync(
                    match.Groups[1].Value,
                    match.Groups[3].Value,
                    cancellationToken
                )
                .ConfigureAwait(false);

            // If it's an article, use the rich article renderer
            if (data["tweet"]?["article"] is JsonObject)
            {
                return BuildArticleResult(data);
            }

            // Otherwise use the full tweet text from FxTwitter
            if (!string.IsNullOrEmpty(Str(data["tweet"]?["text"])))
            {
                return BuildTweetResult(data);
            }

            return null;
        }
        // A timed out fetch falls back to oEmbed; a cancellation by the caller surfaces.
        catch (Exception exception)
            when (exception is not OutOfMemoryException
                && !cancellationToken.IsCancellationRequested
            )
        {
            return null;
        }
    }

    private Task<JsonNode> FetchFxTwitterAsync(
        string username,
        string id,
        CancellationToken cancellationToken
    )
    {
        var apiUrl = $"https://api.fxtwitter.com/{username}/status/{id}";
        var headers = new HeaderCollection();
        headers.Add("User-Agent", "Mozilla/5.0 (compatible; Defuddle/1.0; +https://defuddle.md)");
        return FetchJsonAsync(apiUrl, headers, "FxTwitter API", cancellationToken);
    }

    private async Task<JsonNode> FetchJsonAsync(
        string url,
        HeaderCollection? headers,
        string name,
        CancellationToken cancellationToken
    )
    {
        var response = await FetchWithTimeoutAsync(
                url,
                headers ?? new HeaderCollection(),
                s_fetchTimeout,
                cancellationToken: cancellationToken
            )
            .ConfigureAwait(false);
        if (!response.Ok)
        {
            throw new InvalidOperationException($"{name} request failed: {response.Status}");
        }

        return JsonNode.Parse(response.Body ?? [])
            ?? throw new InvalidOperationException($"{name} returned no data");
    }

    private static string? ToDateString(string? dateStr)
    {
        if (string.IsNullOrEmpty(dateStr))
        {
            return null;
        }

        // FxTwitter sends "Mon Mar 02 10:00:00 +0000 2026", which new Date reads and DateTimeOffset.TryParse does not.
        if (
            DateTimeOffset.TryParseExact(
                dateStr,
                "ddd MMM dd HH:mm:ss zzz yyyy",
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out var date
            )
        )
        {
            return date.UtcDateTime.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        }

        try
        {
            return DefuddleDom.ToIsoDateString(dateStr!);
        }
        catch (FormatException)
        {
            return null;
        }
    }

    private ExtractorResult BuildArticleResult(JsonNode data)
    {
        var article = data["tweet"]!["article"]!;
        var blocks = article["content"]!["blocks"]!.AsArray();
        var entityMap = article["content"]!["entityMap"]!.AsArray();
        var mediaEntities = article["media_entities"] as JsonArray;

        var contentHtml = RenderArticle(blocks, entityMap, article["cover_media"], mediaEntities);
        var handle = $"@{Str(data["tweet"]!["author"]!["screen_name"])}";
        var published = ToDateString(Str(article["created_at"]))
            ?? ToDateString(Str(data["tweet"]!["created_at"]));

        var variables = new Dictionary<string, string>
        {
            ["title"] = Str(article["title"]) ?? string.Empty,
            ["author"] = handle,
            ["site"] = "X (Twitter)",
            ["description"] = Str(article["preview_text"]) ?? string.Empty,
        };
        if (!string.IsNullOrEmpty(published))
        {
            variables["published"] = published!;
        }

        return new ExtractorResult
        {
            Content = contentHtml,
            ContentHtml = contentHtml,
            Variables = variables,
        };
    }

    private ExtractorResult BuildTweetResult(JsonNode data)
    {
        var tweet = data["tweet"]!;
        var handle = $"@{Str(tweet["author"]!["screen_name"])}";
        var postContent = RenderTweet(tweet);
        var contentHtml = DefuddleComments.BuildContentHtml("twitter", postContent, string.Empty);
        var published = ToDateString(Str(tweet["created_at"]));
        var description = s_whitespace.Replace(
            Truncate((Str(tweet["text"]) ?? string.Empty).TrimJs(), 140),
            " "
        );

        var variables = new Dictionary<string, string>
        {
            ["title"] = PostTitle(handle, "X"),
            ["author"] = handle,
            ["site"] = "X (Twitter)",
            ["description"] = description,
        };
        if (!string.IsNullOrEmpty(published))
        {
            variables["published"] = published!;
        }

        return new ExtractorResult
        {
            Content = contentHtml,
            ContentHtml = contentHtml,
            Variables = variables,
        };
    }

    /// <summary>
    /// Converts a Unicode code-point index to a UTF-16 code-unit offset. FxTwitter facet indices count code points (emoji = 1)
    /// but .NET string operations use UTF-16 code units where surrogate-pair emoji count as 2.
    /// </summary>
    private static int CodePointToUtf16Index(string text, int codePointIndex)
    {
        var utf16Index = 0;
        var cpCount = 0;
        while (utf16Index < text.Length)
        {
            if (cpCount >= codePointIndex)
            {
                break;
            }

            utf16Index +=
                char.IsHighSurrogate(text[utf16Index])
                && utf16Index + 1 < text.Length
                && char.IsLowSurrogate(text[utf16Index + 1])
                    ? 2
                    : 1;
            cpCount += 1;
        }

        return utf16Index;
    }

    /// <summary>
    /// Adjusts FxTwitter facet indices from code-point space to UTF-16 code-unit space so they match string offsets. When the
    /// text contains no surrogate pairs the indices are unchanged.
    /// </summary>
    private static List<Facet> AdjustFacetIndicesToUtf16(string text, List<Facet> facets)
    {
        if (facets.Count == 0)
        {
            return facets;
        }

        // Fast path: no surrogate pairs means code points == UTF-16 code units
        if (!text.Any(char.IsHighSurrogate))
        {
            return facets;
        }

        return
        [
            .. facets.Select(facet => new Facet(
                facet.Type,
                CodePointToUtf16Index(text, facet.Start),
                CodePointToUtf16Index(text, facet.End),
                facet.Text,
                facet.Original
            )),
        ];
    }

    private string RenderTweet(JsonNode tweet)
    {
        var text = Str(tweet["raw_text"]?["text"]) is { Length: > 0 } raw
            ? raw
            : Str(tweet["text"]) ?? string.Empty;

        // Filter out media facets. FxTwitter already strips pic.twitter.com
        // links from the text, so media facet indices are stale
        var rawFacets = (tweet["raw_text"]?["facets"] as JsonArray ?? [])
            .Where(f => f != null && Str(f["type"]) != "media")
            .Select(f => new Facet(
                Str(f!["type"]) ?? string.Empty,
                Int(f["indices"]?[0]),
                Int(f["indices"]?[1]),
                Str(f["text"]),
                Str(f["original"])
            ))
            .ToList();

        // Adjust facet indices from code-point to UTF-16 space. FxTwitter
        // counts emoji as single code points but .NET uses surrogate
        // pairs (2 UTF-16 code units per emoji).
        var facets = AdjustFacetIndicesToUtf16(text, rawFacets);

        // Split text into paragraphs on double newlines
        var paragraphs = s_paragraphBreak.Split(text);
        var offset = 0;
        var htmlParts = new List<string>();

        foreach (var para in paragraphs)
        {
            var paraStart = text.IndexOf(para, offset, StringComparison.Ordinal);
            var paraEnd = paraStart + para.Length;
            offset = paraEnd;

            // Check if this paragraph is a blockquote (starts with >)
            var trimmedStart = para.TrimStart();
            var isBlockquote = trimmedStart.StartsWith(">", StringComparison.Ordinal);
            var afterMarker = isBlockquote ? trimmedStart.Substring(1) : string.Empty;
            var paraText = isBlockquote ? afterMarker.TrimStart() : para;
            var paraTextStart = isBlockquote
                ? paraStart
                    + (para.Length - trimmedStart.Length)
                    + 1
                    + (afterMarker.Length - afterMarker.TrimStart().Length)
                : paraStart;

            // Apply facets within this paragraph
            var rendered = ApplyFacets(paraText, paraTextStart, paraEnd, facets);

            // Handle line breaks within paragraph
            var withBreaks = rendered.Replace("\n", "<br>");

            if (isBlockquote)
            {
                htmlParts.Add($"<blockquote><p>{withBreaks}</p></blockquote>");
            }
            else if (withBreaks.Trim().Length > 0)
            {
                htmlParts.Add($"<p>{withBreaks}</p>");
            }
        }

        // Append media images
        if (tweet["media"]?["photos"] is JsonArray photos)
        {
            foreach (var photo in photos)
            {
                htmlParts.Add(
                    $"<img src=\"{DefuddleDom.EscapeHtml(Str(photo!["url"]) ?? string.Empty)}\" alt=\"\">"
                );
            }
        }

        return string.Join("\n", htmlParts);
    }

    private static string ApplyMarkers(string text, List<Marker> markers)
    {
        if (markers.Count == 0)
        {
            return DefuddleDom.EscapeHtml(text);
        }

        // A stable sort: by offset, closing tags before opening tags.
        var sorted = markers.OrderBy(m => m.Offset).ThenBy(m => m.IsClose ? 0 : 1).ToList();

        var result = new StringBuilder();
        var pos = 0;
        foreach (var marker in sorted)
        {
            if (marker.Offset > pos)
            {
                result.Append(DefuddleDom.EscapeHtml(Slice(text, pos, marker.Offset)));
            }

            result.Append(marker.Tag);
            pos = marker.Offset;
        }

        if (pos < text.Length)
        {
            result.Append(DefuddleDom.EscapeHtml(text.Substring(pos)));
        }

        return result.ToString();
    }

    private static string ApplyFacets(string text, int textStart, int textEnd, List<Facet> facets)
    {
        var markers = new List<Marker>();

        foreach (var facet in facets)
        {
            if (facet.End <= textStart || facet.Start >= textEnd)
            {
                continue;
            }

            var relStart = Math.Max(0, facet.Start - textStart);
            var relEnd = Math.Min(text.Length, facet.End - textStart);

            if (facet.Type == "italic")
            {
                markers.Add(new Marker(relStart, false, "<em>"));
                markers.Add(new Marker(relEnd, true, "</em>"));
            }
            else if (facet.Type == "mention" && !string.IsNullOrEmpty(facet.Text))
            {
                var url = $"https://x.com/{DefuddleDom.EscapeHtml(facet.Text!)}";
                markers.Add(new Marker(relStart, false, $"<a href=\"{url}\">"));
                markers.Add(new Marker(relEnd, true, "</a>"));
            }
            else if (facet.Type == "url" && !string.IsNullOrEmpty(facet.Original))
            {
                var url = DefuddleDom.EscapeHtml(facet.Original!);
                markers.Add(new Marker(relStart, false, $"<a href=\"{url}\">"));
                markers.Add(new Marker(relEnd, true, "</a>"));
            }
        }

        return ApplyMarkers(text, markers);
    }

    private string RenderArticle(
        JsonArray blocks,
        JsonArray entityMap,
        JsonNode? coverMedia,
        JsonArray? mediaEntities
    )
    {
        var parts = new List<string>();

        // Add cover image if available
        var coverUrl = Str(coverMedia?["media_info"]?["original_img_url"]);
        if (!string.IsNullOrEmpty(coverUrl))
        {
            parts.Add($"<img src=\"{DefuddleDom.EscapeHtml(coverUrl!)}\" alt=\"Cover image\">");
        }

        var i = 0;
        while (i < blocks.Count)
        {
            var block = blocks[i]!;

            if (Str(block["type"]) == "unordered-list-item")
            {
                // Group consecutive list items into a <ul>
                var items = new List<string>();
                while (i < blocks.Count && Str(blocks[i]!["type"]) == "unordered-list-item")
                {
                    items.Add($"<li>{RenderInlineContent(blocks[i]!, entityMap)}</li>");
                    i++;
                }

                parts.Add($"<ul>{string.Join(string.Empty, items)}</ul>");
                continue;
            }

            var html = RenderBlock(block, entityMap, mediaEntities);
            if (html.Length > 0)
            {
                parts.Add(html);
            }

            i++;
        }

        return $"<article class=\"x-article\">{string.Join("\n", parts)}</article>";
    }

    private string RenderBlock(JsonNode block, JsonArray entityMap, JsonArray? mediaEntities)
    {
        var text = Str(block["text"]) ?? string.Empty;
        switch (Str(block["type"]))
        {
            case "unstyled":
                return text.Trim().Length == 0
                    ? string.Empty
                    : $"<p>{RenderInlineContent(block, entityMap)}</p>";
            case "header-two":
                return $"<h2>{RenderInlineContent(block, entityMap)}</h2>";
            case "header-three":
                return $"<h3>{RenderInlineContent(block, entityMap)}</h3>";
            case "atomic":
                return RenderAtomicBlock(block, entityMap, mediaEntities);
            default:
                return text.Trim().Length == 0
                    ? string.Empty
                    : $"<p>{RenderInlineContent(block, entityMap)}</p>";
        }
    }

    private static JsonNode? FindEntity(JsonArray entityMap, JsonNode? key)
    {
        var wanted = Stringify(key);
        return entityMap.FirstOrDefault(e => Stringify(e?["key"]) == wanted)?["value"];
    }

    private string RenderAtomicBlock(JsonNode block, JsonArray entityMap, JsonArray? mediaEntities)
    {
        var entityRanges = block["entityRanges"] as JsonArray;
        if (entityRanges == null || entityRanges.Count == 0)
        {
            return string.Empty;
        }

        var entity = FindEntity(entityMap, entityRanges[0]!["key"]);
        if (entity == null)
        {
            return string.Empty;
        }

        switch (Str(entity["type"]))
        {
            case "MEDIA":
            {
                var mediaItems = entity["data"]?["mediaItems"] as JsonArray ?? [];
                var caption = Str(entity["data"]?["caption"]);
                var hasCaption = !string.IsNullOrEmpty(caption);
                var captionAlt = hasCaption ? DefuddleDom.EscapeHtml(caption!) : string.Empty;
                var images = new List<string>();

                foreach (var item in mediaItems)
                {
                    var mediaId = Stringify(item?["mediaId"]);
                    var mediaEntity = mediaEntities?.FirstOrDefault(e =>
                        Stringify(e?["media_id"]) == mediaId
                    );
                    if (mediaEntity == null)
                    {
                        continue;
                    }

                    var info = mediaEntity["media_info"]!;
                    var typeName = Str(info["__typename"]);
                    var originalImg = Str(info["original_img_url"]);
                    var previewUrl = Str(info["preview_image"]?["original_img_url"]);
                    if (typeName == "ApiImage" && !string.IsNullOrEmpty(originalImg))
                    {
                        images.Add(
                            $"<img src=\"{DefuddleDom.EscapeHtml(originalImg!)}\" alt=\"{captionAlt}\">"
                        );
                    }
                    else if (typeName == "ApiVideo" && !string.IsNullOrEmpty(previewUrl))
                    {
                        var videoUrl = (info["variants"] as JsonArray ?? [])
                            .Where(v =>
                                Str(v?["content_type"]) == "video/mp4" && Int(v?["bit_rate"]) != 0
                            )
                            .OrderByDescending(v => Int(v?["bit_rate"]))
                            .Select(v => Str(v?["url"]))
                            .FirstOrDefault();

                        if (!string.IsNullOrEmpty(videoUrl))
                        {
                            images.Add(
                                $"<video src=\"{DefuddleDom.EscapeHtml(videoUrl!)}\" poster=\"{DefuddleDom.EscapeHtml(previewUrl!)}\" controls></video>"
                            );
                        }
                        else
                        {
                            images.Add(
                                $"<img src=\"{DefuddleDom.EscapeHtml(previewUrl!)}\" alt=\"{captionAlt}\">"
                            );
                        }
                    }
                }

                if (images.Count > 0 && hasCaption)
                {
                    return $"<figure>{string.Join("\n", images)}<figcaption>{DefuddleDom.EscapeHtml(caption!)}</figcaption></figure>";
                }

                if (images.Count > 0)
                {
                    return string.Join("\n", images.Select(img => $"<figure>{img}</figure>"));
                }

                if (hasCaption)
                {
                    return $"<figure><figcaption>{DefuddleDom.EscapeHtml(caption!)}</figcaption></figure>";
                }

                return string.Empty;
            }

            case "MARKDOWN":
            {
                var markdown = Str(entity["data"]?["markdown"]) ?? string.Empty;

                // Strip the wrapping ```...``` fences
                var codeMatch = s_codeFence.Match(markdown);
                if (codeMatch.Success)
                {
                    var lang = codeMatch.Groups[1].Value;
                    var code = codeMatch.Groups[2].Value;
                    var langAttr =
                        lang.Length > 0
                            ? $" class=\"language-{DefuddleDom.EscapeHtml(lang)}\" data-lang=\"{DefuddleDom.EscapeHtml(lang)}\""
                            : string.Empty;
                    return $"<pre><code{langAttr}>{DefuddleDom.EscapeHtml(code)}</code></pre>";
                }

                return $"<pre><code>{DefuddleDom.EscapeHtml(markdown)}</code></pre>";
            }

            default:
                return string.Empty;
        }
    }

    private string RenderInlineContent(JsonNode block, JsonArray entityMap)
    {
        var text = Str(block["text"]) ?? string.Empty;
        if (text.Length == 0)
        {
            return string.Empty;
        }

        var markers = new List<Marker>();

        foreach (var range in block["inlineStyleRanges"] as JsonArray ?? [])
        {
            if (Str(range?["style"]) == "Bold")
            {
                var offset = Int(range!["offset"]);
                markers.Add(new Marker(offset, false, "<strong>"));
                markers.Add(new Marker(offset + Int(range["length"]), true, "</strong>"));
            }
        }

        foreach (var range in block["entityRanges"] as JsonArray ?? [])
        {
            var entity = FindEntity(entityMap, range?["key"]);
            var entityUrl = Str(entity?["data"]?["url"]);
            if (Str(entity?["type"]) == "LINK" && !string.IsNullOrEmpty(entityUrl))
            {
                var url = DefuddleDom.EscapeHtml(entityUrl!);
                var offset = Int(range!["offset"]);
                markers.Add(new Marker(offset, false, $"<a href=\"{url}\">"));
                markers.Add(new Marker(offset + Int(range["length"]), true, "</a>"));
            }
        }

        if (block["data"]?["mentions"] is JsonArray mentions)
        {
            foreach (var mention in mentions)
            {
                var url =
                    $"https://x.com/{DefuddleDom.EscapeHtml(Str(mention!["text"]) ?? string.Empty)}";
                markers.Add(new Marker(Int(mention["fromIndex"]), false, $"<a href=\"{url}\">"));
                markers.Add(new Marker(Int(mention["toIndex"]), true, "</a>"));
            }
        }

        if (block["data"]?["urls"] is JsonArray urls)
        {
            foreach (var urlData in urls)
            {
                var url = DefuddleDom.EscapeHtml(Str(urlData!["text"]) ?? string.Empty);
                markers.Add(new Marker(Int(urlData["fromIndex"]), false, $"<a href=\"{url}\">"));
                markers.Add(new Marker(Int(urlData["toIndex"]), true, "</a>"));
            }
        }

        return ApplyMarkers(text, markers);
    }

    // JS string slice: indices clamp to the string.
    private static string Slice(string text, int start, int end)
    {
        start = Math.Min(Math.Max(start, 0), text.Length);
        end = Math.Min(Math.Max(end, start), text.Length);
        return text.Substring(start, end - start);
    }

    private static string Truncate(string text, int length) =>
        text.Length > length ? text.Substring(0, length) : text;

    private static string? Str(JsonNode? node) =>
        node is JsonValue value && value.TryGetValue<string>(out var text) ? text : null;

    private static int Int(JsonNode? node)
    {
        if (node is JsonValue value)
        {
            if (value.TryGetValue<int>(out var i))
            {
                return i;
            }

            if (value.TryGetValue<double>(out var d))
            {
                return (int)d;
            }
        }

        return 0;
    }

    // JS String(value): a string stays as is, a number prints without a fraction.
    private static string Stringify(JsonNode? node) =>
        node switch
        {
            null => "undefined",
            JsonValue value when value.TryGetValue<string>(out var text) => text,
            _ => node.ToJsonString(),
        };

    // JS encodeURIComponent leaves A-Z a-z 0-9 - _ . ! ~ * ' ( ) unescaped.
    private static string EncodeUriComponent(string value) =>
        Uri.EscapeDataString(value)
            .Replace("%21", "!")
            .Replace("%2A", "*")
            .Replace("%27", "'")
            .Replace("%28", "(")
            .Replace("%29", ")");

    private sealed record Facet(string Type, int Start, int End, string? Text, string? Original);

    private sealed record Marker(int Offset, bool IsClose, string Tag);
}
