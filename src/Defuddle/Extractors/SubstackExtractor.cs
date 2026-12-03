// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using AngleSharp.Dom;

namespace Defuddle;

/// <summary>Extracts Substack posts and notes. Maps to <c>SubstackExtractor</c> in <c>defuddle/src/extractors/substack.ts</c>.</summary>
internal sealed class SubstackExtractor : BaseExtractor
{
    private const string InjectedAttr = "data-defuddle-substack-post";

    private static readonly TimeSpan s_timeout = TimeSpan.FromSeconds(2);

    private static readonly Regex s_noteAuthorSuffix = new(
        @"\s*\(@[^)]+\)\s*\z",
        RegexOptions.None,
        s_timeout
    );
    private static readonly Regex s_caseBoundary = new(
        @"([a-z])([A-Z])",
        RegexOptions.None,
        s_timeout
    );
    private static readonly Regex s_bylineDate = new(
        @"\b(Jan|Feb|Mar|Apr|May|Jun|Jul|Aug|Sep|Oct|Nov|Dec)\s+([0-9]{1,2}),?\s+([0-9]{4})\b",
        RegexOptions.None,
        s_timeout
    );
    private static readonly Regex s_srcsetEntry = new(
        @"(.+?)\s+([0-9]+(?:\.[0-9]+)?)w",
        RegexOptions.None,
        s_timeout
    );
    private static readonly Regex s_leadingComma = new(@"^,\s*", RegexOptions.None, s_timeout);
    private static readonly Regex s_widthParam = new(@",w_[0-9]+", RegexOptions.None, s_timeout);
    private static readonly Regex s_cropParam = new(
        @",c_[A-Za-z0-9_]+",
        RegexOptions.None,
        s_timeout
    );

    private static readonly Dictionary<string, string> s_months = new()
    {
        ["Jan"] = "01",
        ["Feb"] = "02",
        ["Mar"] = "03",
        ["Apr"] = "04",
        ["May"] = "05",
        ["Jun"] = "06",
        ["Jul"] = "07",
        ["Aug"] = "08",
        ["Sep"] = "09",
        ["Oct"] = "10",
        ["Nov"] = "11",
        ["Dec"] = "12",
    };

    private readonly IElement? _noteText;
    private readonly IElement? _noteImage;
    private readonly JsonObject? _postData;
    private readonly string? _postContentSelector;
    private readonly string _injectedHtml = "";

    public SubstackExtractor(
        IDocument document,
        string url,
        IReadOnlyList<JsonNode?>? schemaOrgData,
        ExtractorOptions? options
    )
        : base(document, url, schemaOrgData, options)
    {
        // Check for rendered post body first (browser/extension context, after React hydration)
        if (document.QuerySelector("div.body.markup") != null)
        {
            _postData = ExtractPreloadData(); // metadata only
            _postContentSelector = "div.body.markup";
            return;
        }

        // Fall back to window._preloads script (SSR/curl/worker context)
        _postData = ExtractPreloadData();
        if (GetString(_postData?["body_html"]).Length > 0)
        {
            _injectedHtml = GetString(_postData!["body_html"]);
            _postContentSelector = $"[{InjectedAttr}]";
            return;
        }

        // Fall back to Notes extraction (ProseMirror editor div)
        // On permalink note pages, the main note is inside a feedPermalinkUnit container.
        // Other ProseMirror elements on the page belong to feed recommendations.
        var permalinkUnit = document.QuerySelector("[class*=\"feedPermalinkUnit\"]");
        _noteText = (
            permalinkUnit != null
                ? permalinkUnit.QuerySelector("div.ProseMirror.FeedProseMirror")
                : document.QuerySelector("div.ProseMirror.FeedProseMirror")
        );
        if (_noteText != null)
        {
            var feedCommentBody = _noteText.Closest(
                "[class*=\"feedCommentBody\"]:not([class*=\"feedCommentBodyInner\"])"
            );
            if (feedCommentBody != null)
            {
                // imageGrid can be a sibling of feedCommentBody or of its parent wrapper
                foreach (
                    var candidate in new[]
                    {
                        DefuddleDom.NextElementSibling(feedCommentBody),
                        feedCommentBody.ParentElement is { } parent
                            ? DefuddleDom.NextElementSibling(parent)
                            : null,
                    }
                )
                {
                    if (
                        candidate != null
                        && (candidate.GetAttribute("class") ?? "").Contains(
                            "imageGrid",
                            StringComparison.Ordinal
                        )
                    )
                    {
                        _noteImage = candidate;
                        break;
                    }
                }
            }
        }
    }

    public override bool CanExtract() => _postContentSelector != null || _noteText != null;

    public override void PrepareDocument(IDocument document) =>
        AppendWrapper(document, InjectedAttr, _injectedHtml);

    public override ExtractorResult Extract() =>
        _postContentSelector != null ? ExtractPost() : ExtractNote();

    private static string GetString(JsonNode? node) =>
        node is JsonValue value && value.TryGetValue<string>(out var text) ? text : "";

    private static string FirstNonEmpty(params string[] values) =>
        values.FirstOrDefault(value => value.Length > 0) ?? "";

    private string Meta(string property) =>
        Document.QuerySelector($"meta[property=\"{property}\"]")?.GetAttribute("content") ?? "";

    private ExtractorResult ExtractPost()
    {
        var title = FirstNonEmpty(GetString(_postData?["title"]), Meta("og:title"));
        var description = FirstNonEmpty(GetString(_postData?["subtitle"]), Meta("og:description"));
        var byline = (_postData?["publishedBylines"] as JsonArray)?.FirstOrDefault() as JsonObject;
        var author = FirstNonEmpty(
            GetString(byline?["name"]),
            Document.QuerySelector("a[href*=\"substack.com/@\"]")?.TextContent.Trim() ?? ""
        );
        var published = FirstNonEmpty(GetString(_postData?["post_date"]), ParseDateFromByline());

        return new ExtractorResult
        {
            ContentSelector = _postContentSelector,
            Variables = new Dictionary<string, string>
            {
                ["title"] = title,
                ["author"] = author,
                ["site"] = "Substack",
                ["description"] = description,
                ["published"] = published,
            },
        };
    }

    private ExtractorResult ExtractNote()
    {
        var textHtml = _noteText!.OuterHtml;
        var imageHtml = BuildImageHtml();
        var content = imageHtml.Length > 0 ? $"{textHtml}\n{imageHtml}" : textHtml;

        var title = Meta("og:title");
        var description = Meta("og:description");
        var author = s_noteAuthorSuffix.Replace(title, "").Trim();

        return new ExtractorResult
        {
            Content = content,
            ContentHtml = content,
            Variables = new Dictionary<string, string>
            {
                ["title"] = title,
                ["author"] = author,
                ["site"] = "Substack",
                ["description"] = description,
            },
        };
    }

    private string ParseDateFromByline()
    {
        var byline = Document.QuerySelector("[class*=\"byline-wrapper\"]");
        if (byline == null)
        {
            return "";
        }

        // textContent runs adjacent words together (for example "ZhutovFeb"): insert a space at case boundaries
        var text = s_caseBoundary.Replace(byline.TextContent.Trim(), "$1 $2");

        // Match "Feb 24, 2026" style (Substack uses abbreviated month names in the UI)
        var match = s_bylineDate.Match(text);
        if (match.Success)
        {
            var month = s_months[match.Groups[1].Value];
            var day = match.Groups[2].Value.PadLeft(2, '0');
            return $"{match.Groups[3].Value}-{month}-{day}T00:00:00+00:00";
        }

        return "";
    }

    private JsonObject? ExtractPreloadsJson()
    {
        var script = Document.QuerySelector("script#preloads-json");
        if (string.IsNullOrEmpty(script?.TextContent))
        {
            return null;
        }

        try
        {
            var data = JsonNode.Parse(script!.TextContent) as JsonObject;
            var post = data?["post"] ?? (data?["feedData"] as JsonObject)?["initialPost"]?["post"];
            return post is JsonObject found && GetString(found["body_html"]).Length > 0
                ? found
                : null;
        }
        catch (Exception exception)
            when (exception is JsonException or InvalidOperationException or ArgumentException)
        {
            // ignore parse errors
            return null;
        }
    }

    private JsonObject? ExtractPreloadData()
    {
        if (ExtractPreloadsJson() is { } preloaded)
        {
            return preloaded;
        }

        foreach (var script in Document.QuerySelectorAll("script"))
        {
            var text = script.TextContent;
            if (
                !text.Contains("window._preloads", StringComparison.Ordinal)
                || !text.Contains("body_html", StringComparison.Ordinal)
            )
            {
                continue;
            }

            const string marker = "JSON.parse(\"";
            var jsonParseIdx = text.IndexOf(marker, StringComparison.Ordinal);
            if (jsonParseIdx == -1)
            {
                continue;
            }

            var startIdx = jsonParseIdx + marker.Length;
            var i = startIdx;
            while (i < text.Length)
            {
                if (text[i] == '\\')
                {
                    i += 2;
                }
                else if (text[i] == '"')
                {
                    break;
                }
                else
                {
                    i++;
                }
            }

            try
            {
                var innerStr = text.Substring(startIdx, Math.Min(i, text.Length) - startIdx);
                var jsonString = JsonNode.Parse("\"" + innerStr + "\"")!.GetValue<string>();
                var data = JsonNode.Parse(jsonString);
                if (
                    data?["feedData"]?["initialPost"]?["post"] is JsonObject post
                    && GetString(post["body_html"]).Length > 0
                )
                {
                    return post;
                }
            }
            catch (Exception exception)
                when (exception is JsonException or InvalidOperationException)
            {
                // ignore parse errors
            }
        }

        return null;
    }

    private string BuildImageHtml()
    {
        if (_noteImage == null)
        {
            return "";
        }

        var ogImage = Meta("og:image");
        if (ogImage.Length > 0)
        {
            return $"<img src=\"{DefuddleDom.EscapeHtml(ogImage)}\" alt=\"\" />";
        }

        var img = _noteImage.QuerySelector("img");
        if (img == null)
        {
            return "";
        }

        var src = GetLargestSrc(img);
        return src.Length > 0 ? $"<img src=\"{DefuddleDom.EscapeHtml(src)}\" alt=\"\" />" : "";
    }

    private static string GetLargestSrc(IElement img)
    {
        var srcset = img.GetAttribute("srcset") ?? "";
        if (srcset.Length > 0)
        {
            var bestUrl = "";
            double bestWidth = 0;
            var first = true;
            foreach (
                Match match in s_srcsetEntry.Matches(
                    DefuddleDom.ThroughLastSrcsetDescriptor(srcset)
                )
            )
            {
                var url = match.Groups[1].Value.Trim();
                if (!first)
                {
                    url = s_leadingComma.Replace(url, "");
                }

                first = false;
                var width = double.Parse(match.Groups[2].Value, CultureInfo.InvariantCulture);
                if (url.Length > 0 && width > bestWidth)
                {
                    bestWidth = width;
                    bestUrl = url;
                }
            }

            if (bestUrl.Length > 0)
            {
                return s_cropParam.Replace(s_widthParam.Replace(bestUrl, ""), "");
            }
        }

        return img.GetAttribute("src") ?? "";
    }
}
