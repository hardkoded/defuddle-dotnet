// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using AngleSharp.Dom;

namespace Defuddle;

/// <summary>Extracts New York Times articles from the preloaded data. Maps to <c>NytimesExtractor</c> in <c>defuddle/src/extractors/nytimes.ts</c>.</summary>
internal sealed class NytimesExtractor : BaseExtractor
{
    private const string InjectedAttr = "data-defuddle-nyt";

    private static readonly TimeSpan s_timeout = TimeSpan.FromSeconds(2);

    private static readonly Regex s_preloadedData = new(
        @"window\.__preloadedData\s*=\s*({[\s\S]+})\s*;?\s*\z",
        RegexOptions.ECMAScript,
        s_timeout
    );
    private static readonly Regex s_undefined = new(
        @"(?<=:)undefined(?=[,}\]])",
        RegexOptions.None,
        s_timeout
    );

    private readonly JsonObject? _preloadedData;
    private readonly string? _contentSelector;

    public NytimesExtractor(
        IDocument document,
        string url,
        IReadOnlyList<JsonNode?>? schemaOrgData,
        ExtractorOptions? options
    )
        : base(document, url, schemaOrgData, options)
    {
        _preloadedData = ExtractPreloadData();
        if (_preloadedData != null)
        {
            var body = FirstTruthy(_preloadedData["sprinkledBody"], _preloadedData["body"]);
            if (body?["content"] is JsonArray { Count: > 0 } content)
            {
                // Inject rendered content into the document for the pipeline
                var existing = document.QuerySelector($"[{InjectedAttr}]");
                if (existing == null)
                {
                    var wrapper = document.CreateElement("div");
                    wrapper.SetAttribute(InjectedAttr, "");
                    wrapper.AppendChild(DefuddleDom.ParseHtml(document, RenderBlocks(content)));
                    document.Body!.AppendChild(wrapper);
                }

                _contentSelector = $"[{InjectedAttr}]";
            }
        }
    }

    public override bool CanExtract() => _contentSelector != null;

    public override ExtractorResult Extract()
    {
        var article = _preloadedData!;
        var title = GetString(article["headline"]?["default"]);
        var authors = string.Join(
            ", ",
            ((article["bylines"] as JsonArray)?.FirstOrDefault()?["creators"] as JsonArray ?? [])
                .Select(creator => GetString(creator?["displayName"]))
                .Where(name => name.Length > 0)
        );
        var published = GetString(article["firstPublished"]);
        var description = GetString(article["summary"]);

        return new ExtractorResult
        {
            ContentSelector = _contentSelector,
            Variables = new Dictionary<string, string>
            {
                ["title"] = title,
                ["author"] = authors,
                ["published"] = published,
                ["description"] = description,
            },
        };
    }

    private static string GetString(JsonNode? node) =>
        node is JsonValue value && value.TryGetValue<string>(out var text) ? text : "";

    // JavaScript's || on two objects: the first one that is present.
    private static JsonNode? FirstTruthy(JsonNode? first, JsonNode? second) => first ?? second;

    private JsonObject? ExtractPreloadData()
    {
        foreach (var script in Document.QuerySelectorAll("script:not([src])"))
        {
            var text = script.TextContent;
            if (!text.Contains("window.__preloadedData", StringComparison.Ordinal))
            {
                continue;
            }

            var match = s_preloadedData.Match(text);
            if (!match.Success)
            {
                continue;
            }

            try
            {
                // NYT JSON contains JS `undefined` values: replace with null
                var raw = s_undefined.Replace(match.Groups[1].Value, "null");
                var data = JsonNode.Parse(raw);
                return data?["initialData"]?["data"]?["article"] as JsonObject;
            }
            catch (JsonException)
            {
                return null;
            }
        }

        return null;
    }

    private static string RenderBlocks(JsonArray blocks)
    {
        var parts = new List<string>();
        foreach (var node in blocks)
        {
            if (node is not JsonObject block)
            {
                continue;
            }

            switch (GetString(block["__typename"]))
            {
                case "ParagraphBlock":
                    parts.Add($"<p>{RenderInlines(block["content"] as JsonArray)}</p>");
                    break;
                case "Heading2Block":
                    parts.Add($"<h2>{RenderInlines(block["content"] as JsonArray)}</h2>");
                    break;
                case "Heading3Block":
                    parts.Add($"<h3>{RenderInlines(block["content"] as JsonArray)}</h3>");
                    break;
                case "Heading4Block":
                    parts.Add($"<h4>{RenderInlines(block["content"] as JsonArray)}</h4>");
                    break;
                case "ImageBlock":
                {
                    if (block["media"] is not JsonObject media)
                    {
                        break;
                    }

                    var src = GetBestImageUrl(media);
                    if (src == null)
                    {
                        break;
                    }

                    var caption = GetString(media["caption"]?["text"]);
                    var altText = GetString(media["altText"]);
                    var alt = EscapeAttr(altText.Length > 0 ? altText : caption);
                    var credit = GetString(media["credit"]);
                    var figcaptionParts = new[] { caption, credit }
                        .Where(part => part.Length > 0)
                        .ToList();
                    if (figcaptionParts.Count > 0)
                    {
                        parts.Add(
                            $"<figure><img src=\"{EscapeAttr(src)}\" alt=\"{alt}\"><figcaption>{EscapeHtml(string.Join(" ", figcaptionParts))}</figcaption></figure>"
                        );
                    }
                    else
                    {
                        parts.Add($"<img src=\"{EscapeAttr(src)}\" alt=\"{alt}\">");
                    }

                    break;
                }

                case "HeaderBasicBlock":
                case "Dropzone":
                    // Skip structural blocks
                    break;
                default:
                    // Handle unknown blocks that have inline content
                    if (block["content"] is JsonArray { Count: > 0 } generic)
                    {
                        parts.Add($"<p>{RenderInlines(generic)}</p>");
                    }

                    break;
            }
        }

        return string.Join("\n", parts);
    }

    private static string RenderInlines(JsonArray? inlines)
    {
        if (inlines == null)
        {
            return "";
        }

        return string.Concat(
            inlines.Select(inline =>
            {
                var text = EscapeHtml(GetString(inline?["text"]));
                if (inline?["formats"] is not JsonArray formats)
                {
                    return text;
                }

                foreach (var format in formats)
                {
                    switch (GetString(format?["__typename"]))
                    {
                        case "BoldFormat":
                            text = $"<strong>{text}</strong>";
                            break;
                        case "ItalicFormat":
                            text = $"<em>{text}</em>";
                            break;
                        case "LinkFormat":
                            var linkUrl = GetString(format?["url"]);
                            if (linkUrl.Length > 0)
                            {
                                text = $"<a href=\"{EscapeAttr(linkUrl)}\">{text}</a>";
                            }

                            break;
                    }
                }

                return text;
            })
        );
    }

    private static string? GetBestImageUrl(JsonObject media)
    {
        if (media["crops"] is not JsonArray { Count: > 0 } crops)
        {
            return null;
        }

        // Prefer superJumbo > jumbo > articleLarge
        foreach (var name in new[] { "superJumbo", "jumbo", "articleLarge" })
        {
            foreach (var crop in crops)
            {
                var rendition = (crop?["renditions"] as JsonArray)?.FirstOrDefault(r =>
                    GetString(r?["name"]) == name
                );
                var renditionUrl = GetString(rendition?["url"]);
                if (renditionUrl.Length > 0)
                {
                    return renditionUrl;
                }
            }
        }

        // Fall back to any rendition with a URL
        foreach (var crop in crops)
        {
            if (crop?["renditions"] is JsonArray { Count: > 0 } renditions)
            {
                var renditionUrl = GetString(renditions[0]?["url"]);
                if (renditionUrl.Length > 0)
                {
                    return renditionUrl;
                }
            }
        }

        return null;
    }

    private static string EscapeHtml(string text) =>
        text.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;");

    private static string EscapeAttr(string text) =>
        text.Replace("&", "&amp;")
            .Replace("\"", "&quot;")
            .Replace("<", "&lt;")
            .Replace(">", "&gt;");
}
