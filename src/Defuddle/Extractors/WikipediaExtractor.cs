// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using AngleSharp.Dom;

namespace Defuddle;

/// <summary>Extracts Wikipedia articles. Maps to <c>WikipediaExtractor</c> in <c>defuddle/src/extractors/wikipedia.ts</c>.</summary>
internal sealed class WikipediaExtractor(
    IDocument document,
    string url,
    IReadOnlyList<JsonNode?>? schemaOrgData,
    ExtractorOptions? options
) : BaseExtractor(document, url, schemaOrgData, options)
{
    private static readonly Regex s_titleSuffix = new(
        @"\s*[-–—]\s*Wikipedia\s*\z",
        RegexOptions.ECMAScript,
        TimeSpan.FromSeconds(2)
    );

    public override bool CanExtract() => Document.QuerySelector("#mw-content-text") != null;

    public override ExtractorResult Extract()
    {
        var ogTitle = Document.QuerySelector("meta[property=\"og:title\"]")?.GetAttribute("content")
            ?? "";
        var title = s_titleSuffix.Replace(ogTitle, "");
        if (title.Length == 0)
        {
            title = ogTitle;
        }

        return new ExtractorResult
        {
            ContentSelector = "#mw-content-text",
            Variables = new Dictionary<string, string>
            {
                ["title"] = title,
                ["author"] = "Wikipedia",
                ["site"] = "Wikipedia",
            },
        };
    }
}
