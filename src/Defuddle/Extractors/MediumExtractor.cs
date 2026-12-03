// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using AngleSharp.Dom;

namespace Defuddle;

/// <summary>Extracts Medium articles. Maps to <c>MediumExtractor</c> in <c>defuddle/src/extractors/medium.ts</c>.</summary>
internal sealed class MediumExtractor : BaseExtractor
{
    private static readonly TimeSpan s_timeout = TimeSpan.FromSeconds(2);

    private static readonly HashSet<string> s_uiText =
    [
        "Member-only story",
        "Listen",
        "Share",
        "Top highlight",
        "·",
        "Press enter or click to view image in full size",
    ];

    private static readonly Regex s_dateText = new(
        @"^[A-Za-z0-9_]{3}\s+[0-9]{1,2},\s+[0-9]{4}",
        RegexOptions.None,
        s_timeout
    );
    private static readonly Regex s_agoText = new(
        @"^·\s*[0-9]+\s*[A-Za-z0-9_]+\s*ago\z",
        RegexOptions.None,
        s_timeout
    );
    private static readonly Regex s_readTime = new(
        @"^·?\s*[0-9]+\s*min\s*read\z",
        RegexOptions.None,
        s_timeout
    );
    private static readonly Regex s_noise = new(@"^[^A-Za-z_]+\z", RegexOptions.None, s_timeout);
    private static readonly Regex s_whitespace = new(@"\s+", RegexOptions.None, s_timeout);

    private readonly IElement? _article;

    public MediumExtractor(
        IDocument document,
        string url,
        IReadOnlyList<JsonNode?>? schemaOrgData,
        ExtractorOptions? options
    )
        : base(document, url, schemaOrgData, options)
    {
        _article = document.QuerySelector("article.meteredContent")
            ?? document.QuerySelector("article");
    }

    public override bool CanExtract()
    {
        if (_article == null)
        {
            return false;
        }

        // Verify this is a Medium page
        if (_article.ClassList.Contains("meteredContent"))
        {
            return true;
        }

        var siteName = Document
            .QuerySelector("meta[property=\"og:site_name\"]")
            ?.GetAttribute("content")
            ?? "";
        var appName = Document
            .QuerySelector("meta[property=\"al:android:app_name\"]")
            ?.GetAttribute("content")
            ?? "";
        return siteName == "Medium" || appName == "Medium";
    }

    public override ExtractorResult Extract()
    {
        var title = GetTitle();
        var subtitle = GetSubtitle();
        var author = GetAuthor();
        var publication = GetPublication();

        var description = subtitle.Length > 0 ? subtitle : GetDescription();

        return new ExtractorResult
        {
            // Tell defuddle to run the standard pipeline on the article element
            ContentSelector = "article",
            ExtractedContent = new Dictionary<string, string> { ["publication"] = publication },
            Variables = new Dictionary<string, string>
            {
                ["title"] = title,
                ["author"] = author,
                ["site"] = publication.Length > 0 ? publication : "Medium",
                ["description"] = description,
            },
        };
    }

    public override void PrepareDocument(IDocument document)
    {
        var article = document.QuerySelector("article.meteredContent")
            ?? document.QuerySelector("article");
        if (article != null)
        {
            CleanArticle(article);
        }
    }

    // Removes Medium UI elements before the standard pipeline reads the article.
    private static void CleanArticle(IElement article)
    {
        // Unwrap role="button" containers around images: the pipeline removes [role="button"] elements, which would kill the images
        foreach (var button in article.QuerySelectorAll("figure [role=\"button\"]"))
        {
            button.Replace(button.ChildNodes.ToArray());
        }

        // Also remove role="button" on tooltip containers around author info
        foreach (var element in article.QuerySelectorAll("[role=\"tooltip\"]"))
        {
            element.RemoveAttribute("role");
        }

        // Remove subscription promo banners (links to medium.com/plans)
        foreach (var link in article.QuerySelectorAll("a[href*=\"medium.com/plans\"]"))
        {
            // Remove the closest block-level ancestor that wraps only the promo
            var wrapper = link.Closest("div");
            if (wrapper != null && wrapper != article)
            {
                wrapper.Remove();
            }
            else
            {
                link.Remove();
            }
        }

        // Remove related article previews
        foreach (var element in article.QuerySelectorAll("[data-testid=\"post-preview\"]"))
        {
            element.Remove();
        }

        // Remove engagement buttons
        foreach (
            var element in article.QuerySelectorAll(
                "[data-testid*=\"Clap\"], [data-testid*=\"Bookmark\"], [data-testid*=\"Share\"], [data-testid*=\"Response\"]"
            )
        )
        {
            element.Remove();
        }

        // Remove author photo, name, and read time
        foreach (
            var element in article.QuerySelectorAll(
                "[data-testid=\"authorPhoto\"], [data-testid=\"authorName\"], [data-testid=\"storyReadTime\"]"
            )
        )
        {
            element.Remove();
        }

        // Remove UI text, dates, read-time, and standalone noise
        foreach (var element in article.QuerySelectorAll("p, span, div"))
        {
            var text = element.TextContent.Trim();
            if (text.Length == 0)
            {
                continue;
            }

            if (
                s_uiText.Contains(text)
                || (s_dateText.IsMatch(text) && text.Length < 30)
                || s_agoText.IsMatch(text)
                || s_readTime.IsMatch(text)
            )
            {
                element.Remove();
            }
        }
    }

    private string GetTitle()
    {
        var storyTitle = Document.QuerySelector("[data-testid=\"storyTitle\"]");
        if (storyTitle != null)
        {
            return storyTitle.TextContent.Trim();
        }

        return _article?.QuerySelector("h1")?.TextContent.Trim() ?? "";
    }

    private string GetSubtitle() =>
        Document.QuerySelector(".pw-subtitle-paragraph")?.TextContent.Trim() ?? "";

    private string GetAuthor() =>
        Document.QuerySelector("[data-testid=\"authorName\"]")?.TextContent.Trim() ?? "";

    private string GetPublication()
    {
        var siteName = Document
            .QuerySelector("meta[property=\"og:site_name\"]")
            ?.GetAttribute("content")
            ?? "";
        if (siteName.Length > 0 && siteName != "Medium")
        {
            return siteName;
        }

        foreach (var schema in SchemaOrgData ?? [])
        {
            if (
                (schema as JsonObject)?["publisher"] is JsonObject publisher
                && publisher["name"] is JsonValue name
                && name.TryGetValue<string>(out var publisherName)
                && publisherName.Length > 0
            )
            {
                return publisherName;
            }
        }

        return "";
    }

    private string GetDescription()
    {
        if (_article == null)
        {
            return "";
        }

        // Clean a copy so the description skips UI text without changing the page.
        var article = (IElement)_article.Clone(true);
        CleanArticle(article);
        foreach (var paragraph in article.QuerySelectorAll("p"))
        {
            var text = paragraph.TextContent.Trim();

            // Skip empty, short punctuation-only, or numeric paragraphs
            if (text.Length < 3 || s_noise.IsMatch(text))
            {
                continue;
            }

            return s_whitespace.Replace(text.Length > 140 ? text.Substring(0, 140) : text, " ");
        }

        return "";
    }
}
