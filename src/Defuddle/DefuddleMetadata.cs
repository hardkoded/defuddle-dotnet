// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

// Ported from defuddle (MIT, Copyright (c) 2025 Steph Ango). See the NOTICE file.

using System.Linq;
using System.Net;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using AngleSharp.Dom;

namespace Defuddle;

/// <summary>The metadata of a page. Maps to <c>DefuddleMetadata</c> in <c>defuddle/src/types.ts</c>.</summary>
internal sealed record DefuddleMetadata(
    string Title,
    string Description,
    string Domain,
    string Favicon,
    string Image,
    string Language,
    string Published,
    string Author,
    string Site,
    IReadOnlyList<JsonNode?> SchemaOrgData
);

/// <summary>Extracts page metadata. Maps to <c>MetadataExtractor</c> in <c>defuddle/src/metadata.ts</c>.</summary>
internal static class MetadataExtractor
{
    private const string Separators = "[|\\-–—/·]";

    private static readonly TimeSpan s_timeout = TimeSpan.FromSeconds(2);

    private static readonly Regex s_placeholderBraces = new("[{}]", RegexOptions.None, s_timeout);

    private static readonly Regex s_placeholderHash = new(
        "^#[a-zA-Z_$][A-Za-z0-9_$]*(\\.[A-Za-z0-9_$]+)+\\z",
        RegexOptions.None,
        s_timeout
    );

    private static readonly Regex s_letterOrDigit = new(
        "[\\p{L}\\p{N}]",
        RegexOptions.None,
        s_timeout
    );

    private static readonly Regex s_allSeparators = new(
        "\\s+" + Separators + "\\s+",
        RegexOptions.None,
        s_timeout
    );

    private static readonly Regex s_strongSeparators = new(
        "\\s+([|/·])\\s+",
        RegexOptions.None,
        s_timeout
    );

    private static readonly Regex s_dashSeparators = new(
        "\\s+[-–—]\\s+",
        RegexOptions.None,
        s_timeout
    );

    private static readonly Regex s_trailingExtension = new(
        "\\.[^.]+\\z",
        RegexOptions.None,
        s_timeout
    );

    private static readonly Regex s_nonAlphanumeric = new(
        "[^a-z0-9]",
        RegexOptions.None,
        s_timeout
    );

    private static readonly Regex s_arrayIndex = new(
        "^\\[\\d+\\]\\z",
        RegexOptions.None,
        s_timeout
    );

    /// <summary>
    /// Extracts the metadata of the page from the meta tags, the schema.org data and the DOM. Maps to <c>MetadataExtractor.extract</c>.
    /// </summary>
    public static DefuddleMetadata Extract(
        IDocument doc,
        IReadOnlyList<JsonNode?> schemaOrgData,
        IReadOnlyList<MetaTagItem> metaTags,
        string? pageUrl
    )
    {
        var domain = string.Empty;

        // Use the same page URL as extraction. about:blank should still allow metadata URL fallbacks.
        var url = new[] { pageUrl, doc.Url }.FirstOrDefault(value =>
            !string.IsNullOrEmpty(value) && value != "about:blank"
        ) ?? string.Empty;

        // If no URL from location, try other sources
        if (url.Length == 0)
        {
            url = FirstNonEmpty(
                () => GetMetaContent(metaTags, "property", "og:url"),
                () => GetMetaContent(metaTags, "property", "twitter:url"),
                () => GetSchemaProperty(schemaOrgData, "url"),
                () => GetSchemaProperty(schemaOrgData, "mainEntityOfPage.url"),
                () => GetSchemaProperty(schemaOrgData, "mainEntity.url"),
                () => GetSchemaProperty(schemaOrgData, "WebSite.url"),
                () =>
                    doc.QuerySelector("link[rel=\"canonical\"]")?.GetAttribute("href")
                    ?? string.Empty
            );
        }

        if (
            url.Length > 0
            && Uri.TryCreate(url, UriKind.Absolute, out var uri)
            && !string.IsNullOrEmpty(uri.Host)
        )
        {
            domain = uri.IdnHost.StartsWith("www.", StringComparison.Ordinal)
                ? uri.IdnHost.Substring(4)
                : uri.IdnHost;
        }

        var siteName = GetSiteName(schemaOrgData, metaTags);
        var (title, detectedSiteName) = CleanTitle(
            GetBestTitle(doc, schemaOrgData, metaTags, domain, siteName),
            siteName
        );
        var author = GetAuthor(doc, schemaOrgData, metaTags);

        // Only use author as site fallback for short single-entity names (personal blogs);
        // multi-author strings with commas are not suitable as site identifiers.
        var authorAsSite = author.Length > 0 && !author.Contains(',') ? author : string.Empty;
        var site = FirstNonEmpty(
            () => siteName,
            () => detectedSiteName,
            () => authorAsSite,
            () => domain
        );

        return new DefuddleMetadata(
            title,
            GetDescription(schemaOrgData, metaTags),
            domain,
            GetFavicon(doc, url, metaTags),
            GetImage(schemaOrgData, metaTags),
            GetLanguage(doc, schemaOrgData, metaTags),
            GetPublished(doc, schemaOrgData, metaTags, url),
            author,
            site,
            schemaOrgData
        );
    }

    /// <summary>Collects the <c>meta</c> tags that have content. Maps to <c>_collectMetaTags</c> in <c>defuddle.ts</c>.</summary>
    public static List<MetaTagItem> CollectMetaTags(IDocument doc)
    {
        var tags = new List<MetaTagItem>();
        foreach (var meta in doc.QuerySelectorAll("meta"))
        {
            var content = meta.GetAttribute("content");
            if (!string.IsNullOrEmpty(content))
            {
                tags.Add(
                    new MetaTagItem(
                        meta.GetAttribute("name"),
                        meta.GetAttribute("property"),
                        content
                    )
                );
            }
        }

        return tags;
    }

    /// <summary>Reads the schema.org JSON-LD data of the page. Maps to <c>_extractSchemaOrgData</c> in <c>defuddle.ts</c>.</summary>
    public static List<JsonNode?> ExtractSchemaOrgData(IDocument doc)
    {
        var items = new List<JsonNode?>();
        foreach (var script in doc.QuerySelectorAll("script[type=\"application/ld+json\"]"))
        {
            var json = CleanJson(script.TextContent ?? string.Empty);
            try
            {
                var data = JsonNode.Parse(
                    json,
                    documentOptions: new JsonDocumentOptions { MaxDepth = 64 }
                );
                if (data is JsonObject obj && obj["@graph"] is JsonArray graph)
                {
                    items.AddRange(graph);
                }
                else
                {
                    items.Add(data);
                }
            }
            catch (JsonException)
            {
                // Defuddle logs the error and skips the script.
            }
        }

        return items.Select(DecodeStrings).ToList();
    }

    private static readonly Regex s_authorBy = new("^by\\s+", RegexOptions.IgnoreCase, s_timeout);

    private static readonly Regex s_authorUrl = new(
        "\\(?\\s*https?://\\S+\\s*\\)?",
        RegexOptions.IgnoreCase,
        s_timeout
    );

    private static readonly Regex s_authorAnd = new(
        ",?\\s+and\\s+",
        RegexOptions.IgnoreCase,
        s_timeout
    );

    private static readonly Regex s_authorTrailingSeparator = new(
        "\\s*[-–—|]\\s*\\z",
        RegexOptions.None,
        s_timeout
    );

    private static readonly Regex s_whitespace = new("\\s+", RegexOptions.None, s_timeout);

    private static readonly Regex s_commaName = new("(.*),\\s(.*)", RegexOptions.None, s_timeout);

    private static readonly Regex s_byline = new(
        "^By\\s+([A-Z].+)\\z",
        RegexOptions.IgnoreCase,
        s_timeout
    );

    private static readonly Regex s_httpUrl = new("^https?://", RegexOptions.None, s_timeout);

    private const int MaxAuthorCandidates = 100;

    private const string Months =
        "January|February|March|April|May|June|July|August|September|October|November|December";

    private static readonly Regex s_dayMonthYear = new(
        "\\b([0-9]{1,2})\\s+(" + Months + ")\\s+([0-9]{4})\\b",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant,
        s_timeout
    );

    private static readonly Regex s_monthDayYear = new(
        "\\b(" + Months + ")\\s+([0-9]{1,2}),?\\s+([0-9]{4})\\b",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant,
        s_timeout
    );

    private static readonly Dictionary<string, string> s_monthMap = new(
        StringComparer.OrdinalIgnoreCase
    )
    {
        ["january"] = "01",
        ["february"] = "02",
        ["march"] = "03",
        ["april"] = "04",
        ["may"] = "05",
        ["june"] = "06",
        ["july"] = "07",
        ["august"] = "08",
        ["september"] = "09",
        ["october"] = "10",
        ["november"] = "11",
        ["december"] = "12",
    };

    private static string FirstNonEmpty(params Func<string>[] thunks)
    {
        foreach (var thunk in thunks)
        {
            var v = thunk();
            if (!string.IsNullOrEmpty(v))
            {
                return v;
            }
        }

        return string.Empty;
    }

    private static List<string> DistinctInOrder(IEnumerable<string> values) =>
        values.Distinct(StringComparer.Ordinal).ToList();

    private static string GetAuthor(
        IDocument doc,
        IReadOnlyList<JsonNode?> schemaOrgData,
        IReadOnlyList<MetaTagItem> metaTags
    )
    {
        // Meta tags - typically expect a single string, possibly comma-separated
        var authorsString = FirstValid([
            () => GetMetaContent(metaTags, "name", "sailthru.author"),
            () => GetMetaContent(metaTags, "property", "article:author"),
            () => GetMetaContent(metaTags, "property", "author"),
            () => GetMetaContent(metaTags, "name", "author"),
            () => GetMetaContent(metaTags, "name", "byl"),
            () => GetMetaContent(metaTags, "name", "authorList"),
        ]);
        if (authorsString.Length > 0)
        {
            var cleaned = CleanAuthorString(authorsString);
            if (cleaned.Length > 0)
            {
                return cleaned;
            }
        }

        // Conventions for research paper meta tags
        var authorsStrings = GetMetaContents(metaTags, "name", "citation_author")
            .Where(s => !IsPlaceholderValue(s))
            .ToList();
        if (authorsStrings.Count == 0)
        {
            authorsStrings = GetMetaContents(metaTags, "property", "dc.creator")
                .Where(s => !IsPlaceholderValue(s))
                .ToList();
        }

        if (authorsStrings.Count > 0)
        {
            return string.Join(
                ", ",
                authorsStrings.Select(s =>
                {
                    if (!s.Contains(','))
                    {
                        return s.Trim();
                    }

                    var parts = s_commaName.Match(s);
                    return parts.Success
                        ? parts.Groups[2].Value + " " + parts.Groups[1].Value
                        : s.Trim();
                })
            );
        }

        // 2. Schema.org data - deduplicate if it's a list
        var schemaAuthors = FirstNonEmpty(
            () => GetSchemaProperty(schemaOrgData, "author.name"),
            () => GetSchemaProperty(schemaOrgData, "author.[].name")
        );
        if (schemaAuthors.Length > 0)
        {
            var parts = schemaAuthors
                .Split(',')
                .Select(part => part.Trim().TrimEnd(',').Trim())
                .Where(part => part.Length > 0 && !IsPlaceholderValue(part))
                .ToList();
            if (parts.Count > 0)
            {
                return string.Join(", ", DistinctInOrder(parts).Take(10));
            }
        }

        // 3. DOM elements

        // Short-circuit on rel="author": running before `.author` stops a container
        // that wraps a bio from contributing bio text to the collection below.
        var relAuthorEls = doc.QuerySelectorAll("a[rel~=\"author\"], address[rel~=\"author\"]");
        if (relAuthorEls.Length > 0 && relAuthorEls.Length <= 3)
        {
            var relNames = new List<string>();
            foreach (var el in relAuthorEls)
            {
                var text = GetVisibleText(el);
                var lower = text.ToLowerInvariant();
                if (
                    text.Length > 0
                    && text.Length < 100
                    && lower != "author"
                    && lower != "authors"
                    && !IsPlaceholderValue(text)
                )
                {
                    relNames.Add(text);
                }
            }

            var uniqueRelNames = DistinctInOrder(relNames);
            if (uniqueRelNames.Count > 0)
            {
                return string.Join(", ", uniqueRelNames);
            }
        }

        var collectedAuthorsFromDom = new List<string>();

        // maxMatches: skip ambiguous selectors with too many matches (e.g. testimonials, comments, contributor lists)
        var domAuthorSelectors = new (string Selector, int? MaxMatches)[]
        {
            ("[itemprop=\"author\"]", null),
            (".author", 3),
            ("[href*=\"/author/\"]", 3),
            (".authors a", 3),
        };

        foreach (var (selector, maxMatches) in domAuthorSelectors)
        {
            var matches = doc.QuerySelectorAll(selector);
            if (maxMatches is { } max && matches.Length > max)
            {
                continue;
            }

            foreach (var el in matches)
            {
                var value = GetAuthorName(el);
                if (value.Length == 0)
                {
                    continue;
                }

                foreach (var namePart in value.Split(','))
                {
                    var cleanedName = s_whitespace
                        .Replace(namePart, " ")
                        .Trim()
                        .TrimEnd(',')
                        .Trim();
                    var lowerCleanedName = cleanedName.ToLowerInvariant();
                    if (
                        cleanedName.Length > 0
                        && lowerCleanedName != "author"
                        && lowerCleanedName != "authors"
                        && !IsPlaceholderValue(cleanedName)
                    )
                    {
                        collectedAuthorsFromDom.Add(cleanedName);
                    }
                }
            }
        }

        if (collectedAuthorsFromDom.Count > 0)
        {
            // .NET-only bound: the superstring filter below is quadratic, so cap the candidates first.
            // Only the first 10 names are returned; 100 candidates keeps the output of ordinary pages.
            var uniqueAuthors = DistinctInOrder(
                    collectedAuthorsFromDom
                        .Select(name => name.Trim())
                        .Where(name => name.Length > 0)
                )
                .Take(MaxAuthorCandidates)
                .ToList();

            // Remove entries that are superstrings of a shorter entry already present
            if (uniqueAuthors.Count > 1)
            {
                var all = uniqueAuthors;
                uniqueAuthors = all.Where(a =>
                        !all.Any(b => b != a && a.Contains(b, StringComparison.Ordinal))
                    )
                    .ToList();
            }

            if (uniqueAuthors.Count > 0)
            {
                return string.Join(", ", uniqueAuthors.Take(10));
            }
        }

        // 4. Author near article heading (byline patterns and date-adjacent names)
        var h1 = doc.QuerySelector("h1");
        if (h1 != null)
        {
            // Check siblings of h1 for date-adjacent author names
            var sibling = DefuddleDom.NextElementSibling(h1);
            for (var i = 0; i < 3 && sibling != null; i++)
            {
                var siblingText = sibling.TextContent?.Trim() ?? string.Empty;

                // Check both combined text and individual children
                var childEls = sibling.QuerySelectorAll("p, time").ToList();
                var hasDateChild = childEls.Any(el =>
                    ParseDateText(el.TextContent?.Trim() ?? string.Empty).Length > 0
                );
                var hasSiblingDate = ParseDateText(siblingText).Length > 0 || hasDateChild;
                if (hasSiblingDate)
                {
                    var links = sibling.QuerySelectorAll("a");

                    // Only treat the link as an author if there is exactly one -
                    // multiple links indicate category/tag lists, not a byline.
                    if (links.Length == 1)
                    {
                        var linkText = (links[0].TextContent?.Trim() ?? string.Empty).Replace(
                            ' ',
                            ' '
                        );
                        if (
                            linkText.Length > 0
                            && linkText.Length < 100
                            && ParseDateText(linkText).Length == 0
                        )
                        {
                            return linkText;
                        }
                    }

                    // Check for plain-text author in a non-date <p> child.
                    // Guard: the date must be in a <p>/<time> child (not just anywhere in the
                    // combined text), and the sibling must be a short metadata-only block
                    // (< 300 chars) to avoid treating article sections as author bylines.
                    if (hasDateChild && siblingText.Length < 300)
                    {
                        foreach (var p in childEls)
                        {
                            if (p.TagName != "P")
                            {
                                continue;
                            }

                            var pText = (p.TextContent?.Trim() ?? string.Empty).Replace(' ', ' ');
                            if (
                                pText.Length > 0
                                && pText.Length < 150
                                && ParseDateText(pText).Length == 0
                            )
                            {
                                return pText;
                            }
                        }
                    }
                }

                sibling = DefuddleDom.NextElementSibling(sibling);
            }

            // Search for "By ..." bylines near h1: check siblings of h1
            // and siblings of its ancestor containers (up to 3 levels)
            var bylineScope = (IElement?)h1;
            for (var depth = 0; depth < 3 && bylineScope != null; depth++)
            {
                // Check a few siblings before
                var bylineCandidate = DefuddleDom.PreviousElementSibling(bylineScope);
                for (var i = 0; i < 3 && bylineCandidate != null; i++)
                {
                    var bylineResult = ExtractByline(bylineCandidate);
                    if (bylineResult != null)
                    {
                        return bylineResult;
                    }

                    bylineCandidate = DefuddleDom.PreviousElementSibling(bylineCandidate);
                }

                // Check a few siblings after
                bylineCandidate = DefuddleDom.NextElementSibling(bylineScope);
                for (var i = 0; i < 3 && bylineCandidate != null; i++)
                {
                    var bylineResult = ExtractByline(bylineCandidate);
                    if (bylineResult != null)
                    {
                        return bylineResult;
                    }

                    bylineCandidate = DefuddleDom.NextElementSibling(bylineCandidate);
                }

                bylineScope = bylineScope.ParentElement;
            }
        }

        return string.Empty;
    }

    private static string? ExtractByline(IElement el)
    {
        // Check the element itself and its direct children for "By ..." text
        var candidates = new List<IElement> { el };
        candidates.AddRange(el.QuerySelectorAll("p, span, address"));
        foreach (var candidate in candidates)
        {
            var text = (candidate.TextContent?.Trim() ?? string.Empty).Replace(' ', ' ');
            if (text.Length > 0 && text.Length < 50)
            {
                var bylineMatch = s_byline.Match(text);
                if (bylineMatch.Success)
                {
                    return bylineMatch.Groups[1].Value.Trim();
                }
            }
        }

        return null;
    }

    private static string CleanAuthorString(string s)
    {
        // Strip "By " prefix
        s = s_authorBy.Replace(s, string.Empty, 1);

        // Remove URLs (including surrounding parentheses if the URL is wrapped in them)
        s = s_authorUrl.Replace(s, string.Empty);

        // Normalize " and " to comma separator for consistent formatting
        s = s_authorAnd.Replace(s, ", ");

        // Clean up leftover separators and whitespace
        s = s_authorTrailingSeparator.Replace(s, string.Empty);
        return s.Trim();
    }

    private static string GetDescription(
        IReadOnlyList<JsonNode?> schemaOrgData,
        IReadOnlyList<MetaTagItem> metaTags
    ) =>
        FirstValid([
            () => GetMetaContent(metaTags, "name", "description"),
            () => GetMetaContent(metaTags, "property", "description"),
            () => GetMetaContent(metaTags, "property", "og:description"),
            () => GetSchemaProperty(schemaOrgData, "description"),
            () => GetMetaContent(metaTags, "name", "twitter:description"),
            () => GetMetaContent(metaTags, "name", "sailthru.description"),
        ]);

    private static string GetImage(
        IReadOnlyList<JsonNode?> schemaOrgData,
        IReadOnlyList<MetaTagItem> metaTags
    ) =>
        FirstNonEmpty(
            () => GetMetaContent(metaTags, "property", "og:image"),
            () => GetMetaContent(metaTags, "name", "twitter:image"),
            () => GetSchemaProperty(schemaOrgData, "image.url"),
            () => GetMetaContent(metaTags, "name", "sailthru.image.full")
        );

    private static string GetLanguage(
        IDocument doc,
        IReadOnlyList<JsonNode?> schemaOrgData,
        IReadOnlyList<MetaTagItem> metaTags
    )
    {
        // 1. <html lang="...">
        var htmlLang = doc.DocumentElement?.GetAttribute("lang")?.Trim();
        if (!string.IsNullOrEmpty(htmlLang))
        {
            return NormalizeLangCode(htmlLang!);
        }

        // 2. Content-Language meta tag
        var contentLang = FirstNonEmpty(
            () => GetMetaContent(metaTags, "name", "content-language"),
            () => GetMetaContent(metaTags, "property", "og:locale")
        );
        if (contentLang.Length > 0)
        {
            return NormalizeLangCode(contentLang);
        }

        // 3. http-equiv Content-Language
        var httpEquivLang = doc.QuerySelector("meta[http-equiv=\"Content-Language\" i]")
            ?.GetAttribute("content")
            ?.Trim();
        if (!string.IsNullOrEmpty(httpEquivLang))
        {
            return NormalizeLangCode(httpEquivLang!);
        }

        // 4. Schema.org
        var schemaLang = GetSchemaProperty(schemaOrgData, "inLanguage");
        return schemaLang.Length > 0 ? NormalizeLangCode(schemaLang) : string.Empty;
    }

    // Normalize language codes to BCP 47 format (e.g. en_US -> en-US).
    private static string NormalizeLangCode(string code) => code.Replace('_', '-');

    private static string GetFavicon(
        IDocument doc,
        string baseUrl,
        IReadOnlyList<MetaTagItem> metaTags
    )
    {
        var iconFromMeta = GetMetaContent(metaTags, "property", "og:image:favicon");
        if (iconFromMeta.Length > 0)
        {
            return iconFromMeta;
        }

        var iconLink = doc.QuerySelector("link[rel='icon']")?.GetAttribute("href");
        if (!string.IsNullOrEmpty(iconLink))
        {
            return iconLink!;
        }

        var shortcutLink = doc.QuerySelector("link[rel='shortcut icon']")?.GetAttribute("href");
        if (!string.IsNullOrEmpty(shortcutLink))
        {
            return shortcutLink!;
        }

        // Only try to construct favicon URL if we have a valid HTTP base URL
        if (
            baseUrl.Length > 0
            && s_httpUrl.IsMatch(baseUrl)
            && Uri.TryCreate(baseUrl, UriKind.Absolute, out var baseUri)
            && Uri.TryCreate(baseUri, "/favicon.ico", out var favicon)
        )
        {
            return favicon.AbsoluteUri;
        }

        return string.Empty;
    }

    private static string GetPublished(
        IDocument doc,
        IReadOnlyList<JsonNode?> schemaOrgData,
        IReadOnlyList<MetaTagItem> metaTags,
        string url
    )
    {
        var result = FirstValid([
            () => GetSchemaProperty(schemaOrgData, "datePublished"),
            () => GetMetaContent(metaTags, "name", "publishDate"),
            () => GetMetaContent(metaTags, "property", "article:published_time"),
            () =>
                doc.QuerySelector("abbr[itemprop=\"datePublished\"]")?.GetAttribute("title")?.Trim()
                ?? string.Empty,
            () => GetTimeElement(doc, url),
            () => GetMetaContent(metaTags, "name", "sailthru.date"),
        ]);
        if (result.Length > 0)
        {
            return result;
        }

        // Look for date text near the article heading. Scan both directions:
        // many layouts put the date in a byline below the <h1>, but others (e.g.
        // openai.com) place it in a header block immediately above the title.
        var h1 = doc.QuerySelector("h1");
        if (h1 != null)
        {
            static string Scan(IElement? start, Func<IElement, IElement?> step, bool childrenOnly)
            {
                var sibling = start;
                for (var i = 0; i < 3 && sibling != null; i++)
                {
                    // Check individual children first
                    foreach (var child in sibling.QuerySelectorAll("p, time"))
                    {
                        var parsed = ParseDateText(child.TextContent?.Trim() ?? string.Empty);
                        if (parsed.Length > 0)
                        {
                            return parsed;
                        }
                    }

                    // Above the title, only trust dates in explicit <p>/<time> elements:
                    // header blocks there mix in breadcrumbs/categories whose loose text
                    // (e.g. "Blog | March 1, 2026") is navigation, not the article's date.
                    if (!childrenOnly)
                    {
                        var parsed = ParseDateText(sibling.TextContent?.Trim() ?? string.Empty);
                        if (parsed.Length > 0)
                        {
                            return parsed;
                        }
                    }

                    sibling = step(sibling);
                }

                return string.Empty;
            }

            var found = FirstValid([
                () =>
                    Scan(
                        DefuddleDom.NextElementSibling(h1),
                        el => DefuddleDom.NextElementSibling(el),
                        false
                    ),
                () =>
                    Scan(
                        DefuddleDom.PreviousElementSibling(h1),
                        el => DefuddleDom.PreviousElementSibling(el),
                        true
                    ),
            ]);
            if (found.Length > 0)
            {
                return found;
            }
        }

        return string.Empty;
    }

    private static string GetTimeElement(IDocument doc, string url)
    {
        // Skip <time> elements that belong to a link pointing at a different page -
        // related/suggested-post cards wrap their own date in an <a>, and that date is
        // not the current article's (see defuddle #295, openai.com blog).
        foreach (var element in doc.QuerySelectorAll("time"))
        {
            if (IsLinkedToOtherPage(element, url))
            {
                continue;
            }

            var datetime = element.GetAttribute("datetime")?.Trim();
            var content = !string.IsNullOrEmpty(datetime)
                ? datetime!
                : element.TextContent?.Trim() ?? string.Empty;
            if (content.Length > 0)
            {
                return content;
            }
        }

        return string.Empty;
    }

    // True when `el` sits inside an <a> linking to another page on the SAME site -
    // i.e. a related/suggested-post card whose date is not the current article's.
    // Links to the same page (self/permalink, in-page anchor) and links to external sites
    // (e.g. an article date that links to its social-media thread) are kept,
    // since those still describe the current article.
    private static bool IsLinkedToOtherPage(IElement el, string pageUrl)
    {
        if (pageUrl.Length == 0)
        {
            return false;
        }

        var anchor = el.Closest("a[href]");
        if (anchor == null)
        {
            return false;
        }

        var href = anchor.GetAttribute("href")?.Trim() ?? string.Empty;
        if (href.Length == 0 || href.StartsWith("#", StringComparison.Ordinal))
        {
            return false;
        }

        if (
            !Uri.TryCreate(pageUrl, UriKind.Absolute, out var current)
            || !Uri.TryCreate(current, href, out var target)
        )
        {
            return false;
        }

        // external link - keep
        if (
            target.Scheme != current.Scheme
            || target.Host != current.Host
            || target.Port != current.Port
        )
        {
            return false;
        }

        static string Norm(string path) => path.TrimEnd('/');
        return Norm(target.AbsolutePath) != Norm(current.AbsolutePath);
    }

    /// <summary>Parses a date such as "26 February 2025" or "February 26, 2025" to an ISO string, or returns an empty string.
    /// Maps to <c>parseDateText</c> in <c>metadata.ts</c>.</summary>
    internal static string ParseDateText(string text)
    {
        // "26 February 2025" or "Wednesday, 26 February 2025"
        var match = s_dayMonthYear.Match(text);
        if (match.Success)
        {
            var day = match.Groups[1].Value.PadLeft(2, '0');
            var month = s_monthMap[match.Groups[2].Value];
            return $"{match.Groups[3].Value}-{month}-{day}T00:00:00+00:00";
        }

        // "February 26, 2025" or "June 5, 2023"
        match = s_monthDayYear.Match(text);
        if (match.Success)
        {
            var month = s_monthMap[match.Groups[1].Value];
            var day = match.Groups[2].Value.PadLeft(2, '0');
            return $"{match.Groups[3].Value}-{month}-{day}T00:00:00+00:00";
        }

        return string.Empty;
    }

    private static string GetVisibleText(IElement el)
    {
        var clone = (IElement)el.Clone(true);
        foreach (var s in clone.QuerySelectorAll("script, style, noscript").ToList())
        {
            s.Remove();
        }

        return s_whitespace.Replace(clone.TextContent ?? string.Empty, " ").Trim();
    }

    // Author cards often wrap name + role + avatar in one element.
    // Clone once, strip non-visible content, then prefer a short child
    // over the full (potentially concatenated) text.
    private static string GetAuthorName(IElement el)
    {
        var clone = (IElement)el.Clone(true);
        foreach (var s in clone.QuerySelectorAll("script, style, noscript").ToList())
        {
            s.Remove();
        }

        var text = s_whitespace.Replace(clone.TextContent ?? string.Empty, " ").Trim();
        if (text.Length == 0)
        {
            return string.Empty;
        }

        foreach (var child in clone.QuerySelectorAll("span, a, p"))
        {
            var childText = s_whitespace.Replace(child.TextContent ?? string.Empty, " ").Trim();
            if (childText.Length >= 2 && childText.Length <= 50 && childText != text)
            {
                return childText;
            }
        }

        return text.Length <= 100 ? text : string.Empty;
    }

    private static string CleanJson(string text)
    {
        text = Regex.Replace(
            text,
            "/\\*[\\s\\S]*?\\*/|^\\s*//.*$",
            string.Empty,
            RegexOptions.Multiline,
            s_timeout
        );
        text = Regex.Replace(
            text,
            "^\\s*<!\\[CDATA\\[([\\s\\S]*?)\\]\\]>\\s*\\z",
            "$1",
            RegexOptions.None,
            s_timeout
        );
        text = Regex.Replace(
            text,
            "^\\s*(\\*/|/\\*)\\s*|\\s*(\\*/|/\\*)\\s*\\z",
            string.Empty,
            RegexOptions.None,
            s_timeout
        );
        return text.Trim();
    }

    private static JsonNode? DecodeStrings(JsonNode? item)
    {
        switch (item)
        {
            case JsonValue value when value.TryGetValue<string>(out var text):
                return JsonValue.Create(WebUtility.HtmlDecode(text));
            case JsonArray array:
                var decodedArray = new JsonArray();
                foreach (var element in array)
                {
                    decodedArray.Add(DecodeStrings(element));
                }

                return decodedArray;
            case JsonObject obj:
                var decodedObject = new JsonObject();
                foreach (var property in obj)
                {
                    decodedObject[property.Key] = DecodeStrings(property.Value);
                }

                return decodedObject;
            default:
                return item?.DeepClone();
        }
    }

    // Returns true if the string is not a usable metadata value: an unresolved template literal (e.g. "#author.fullName",
    // "{{title}}") or a placeholder with no letters or digits (e.g. ". .", "-", "_") that some CMSes emit for an empty field.
    // A leading hashtag alone is real text ("#TidyTuesday week 12").
    private static bool IsPlaceholderValue(string s) =>
        s_placeholderBraces.IsMatch(s)
        || s_placeholderHash.IsMatch(s)
        || !s_letterOrDigit.IsMatch(s);

    // Returns the first candidate that is not empty and not a placeholder.
    // Takes functions so that expensive sources are only evaluated until the first usable value is found.
    private static string FirstValid(IEnumerable<Func<string>> thunks)
    {
        foreach (var thunk in thunks)
        {
            var v = thunk();
            if (!string.IsNullOrEmpty(v) && !IsPlaceholderValue(v))
            {
                return v;
            }
        }

        return string.Empty;
    }

    private static string GetSiteName(
        IReadOnlyList<JsonNode?> schemaOrgData,
        IReadOnlyList<MetaTagItem> metaTags
    )
    {
        var candidate = FirstValid([
            () => GetSchemaProperty(schemaOrgData, "publisher.name"),
            () => GetMetaContent(metaTags, "property", "og:site_name"),
            () => GetMetaContent(metaTags, "name", "og:site_name"),
            () => GetSchemaProperty(schemaOrgData, "WebSite.name"),
            () => GetSchemaProperty(schemaOrgData, "sourceOrganization.name"),
            () => GetMetaContent(metaTags, "name", "copyright"),
            () => GetSchemaProperty(schemaOrgData, "copyrightHolder.name"),
            () => GetSchemaProperty(schemaOrgData, "isPartOf.name"),
            () => GetMetaContent(metaTags, "name", "application-name"),
        ]);

        // Reject candidates that are too long to be a real site name: some pages set og:site_name to the full page title.
        return candidate.Length > 0 && ContentScorer.CountWords(candidate) > 6
            ? string.Empty
            : candidate;
    }

    private static string GetBestTitle(
        IDocument doc,
        IReadOnlyList<JsonNode?> schemaOrgData,
        IReadOnlyList<MetaTagItem> metaTags,
        string domain,
        string siteName
    )
    {
        var candidates = new[]
        {
            GetMetaContent(metaTags, "property", "og:title"),
            GetMetaContent(metaTags, "name", "twitter:title"),
            GetSchemaProperty(schemaOrgData, "headline"),
            GetMetaContent(metaTags, "name", "title"),
            GetMetaContent(metaTags, "name", "sailthru.title"),
            doc.QuerySelector("title")?.TextContent?.Trim() ?? string.Empty,
            doc.QuerySelector("h1")?.TextContent?.Trim() ?? string.Empty,
        }
            .Where(c => !string.IsNullOrEmpty(c) && !IsPlaceholderValue(c))
            .ToList();

        if (candidates.Count == 0)
        {
            return string.Empty;
        }

        var authorMeta = GetMetaContent(metaTags, "property", "author");
        if (authorMeta.Length == 0)
        {
            authorMeta = GetMetaContent(metaTags, "name", "author");
        }

        // Pre-normalize identifiers once rather than per candidate
        var authorNorm = authorMeta.Trim().ToLowerInvariant();
        var siteNorm = siteName.Trim().ToLowerInvariant();
        var domainNorm =
            domain.Length > 0
                ? s_nonAlphanumeric.Replace(
                    s_trailingExtension.Replace(domain, string.Empty).ToLowerInvariant(),
                    string.Empty
                )
                : string.Empty;

        // Return the first candidate that is not a site identifier (brand or domain name).
        // Falls back to the first candidate if all are identifiers.
        return candidates.FirstOrDefault(c =>
            !IsSiteIdentifier(c, authorNorm, siteNorm, domainNorm)
        ) ?? candidates[0];
    }

    private static bool IsSiteIdentifier(
        string candidate,
        string authorNorm,
        string siteNorm,
        string domainNorm
    )
    {
        var norm = candidate.Trim().ToLowerInvariant();
        if (authorNorm.Length > 0 && norm == authorNorm)
        {
            return true;
        }

        if (siteNorm.Length > 0 && norm == siteNorm)
        {
            return true;
        }

        return domainNorm.Length > 0 && s_nonAlphanumeric.Replace(norm, string.Empty) == domainNorm;
    }

    private static (string Title, string DetectedSiteName) CleanTitle(string title, string siteName)
    {
        if (title.Length == 0)
        {
            return (title, string.Empty);
        }

        // Try site-name-based removal.
        // Skip if the site name equals the title (broken metadata) or is too long to be a real site name.
        if (
            siteName.Length > 0
            && !string.Equals(siteName, title, StringComparison.OrdinalIgnoreCase)
            && ContentScorer.CountWords(siteName) <= 6
        )
        {
            var siteNameLower = siteName.ToLowerInvariant();

            // First try exact match: "Title | Site Name" or "Site Name | Title"
            var siteNameEscaped = Regex.Escape(siteName);
            var patterns = new[]
            {
                "\\s*" + Separators + "\\s*" + siteNameEscaped + "\\s*\\z",
                "^\\s*" + siteNameEscaped + "\\s*" + Separators + "\\s*",
            };

            foreach (var pattern in patterns)
            {
                var regex = new Regex(
                    pattern,
                    RegexOptions.IgnoreCase | RegexOptions.CultureInvariant,
                    s_timeout
                );
                if (regex.IsMatch(title))
                {
                    return (regex.Replace(title, string.Empty, 1).Trim(), siteName);
                }
            }

            // Fuzzy match: the title may use an abbreviated site name.
            // e.g. og:site_name="MDN Web Docs" but the title ends with "| MDN".
            // Split on all separators and strip trailing or leading segments that are substrings of the known site name.
            var allPositions = s_allSeparators
                .Matches(title)
                .Cast<Match>()
                .Select(m => (m.Index, m.Length))
                .ToList();

            if (allPositions.Count > 0)
            {
                // Try suffix: if the last segment matches the site name, also strip adjacent category segments
                // (e.g. "CORS - HTTP | MDN" → "CORS").
                var lastPos = allPositions[allPositions.Count - 1];
                var lastSegment = title
                    .Substring(lastPos.Index + lastPos.Length)
                    .Trim()
                    .ToLowerInvariant();
                if (lastSegment.Length > 0 && siteNameLower.Contains(lastSegment))
                {
                    // Walk backwards to also strip category breadcrumbs (short segments between the title and the site name)
                    var cutIndex = lastPos.Index;
                    for (var i = allPositions.Count - 2; i >= 0; i--)
                    {
                        var pos = allPositions[i];
                        var segment = title
                            .Substring(pos.Index + pos.Length, cutIndex - (pos.Index + pos.Length))
                            .Trim();
                        if (ContentScorer.CountWords(segment) > 3)
                        {
                            break;
                        }

                        cutIndex = pos.Index;
                    }

                    return (title.Substring(0, cutIndex).Trim(), siteName);
                }

                // Try prefix: if the first segment matches the site name, strip it
                var firstPos = allPositions[0];
                var prefixSegment = title.Substring(0, firstPos.Index).Trim().ToLowerInvariant();
                if (prefixSegment.Length > 0 && siteNameLower.Contains(prefixSegment))
                {
                    // Walk forward to strip adjacent category breadcrumbs
                    var cutIndex = firstPos.Index + firstPos.Length;
                    for (var i = 1; i < allPositions.Count; i++)
                    {
                        var pos = allPositions[i];
                        var segment = title.Substring(cutIndex, pos.Index - cutIndex).Trim();
                        if (ContentScorer.CountWords(segment) > 3)
                        {
                            break;
                        }

                        cutIndex = pos.Index + pos.Length;
                    }

                    return (title.Substring(cutIndex).Trim(), siteName);
                }
            }
        }

        // Heuristic fallback: if the title contains a separator with a short segment on one end (likely a site name)
        // and a longer segment on the other (the article title), strip the short segment.
        // Strong separators (|, /, ·) are unambiguous, so check both suffix and prefix.
        var strongResult = TrySeparatorSplit(
            title,
            s_strongSeparators,
            suffixOnly: false,
            (tW, sW) => sW <= 3 && tW >= 2 && tW >= sW * 2
        );
        if (strongResult is { } strong)
        {
            return strong;
        }

        // Dash separators (-, –, —) are commonly used within titles, so only strip the suffix position with stricter guards
        var dashResult = TrySeparatorSplit(title, s_dashSeparators, suffixOnly: true, (tW, sW) =>
            sW <= 2 && tW >= 2 && tW > sW
        );
        if (dashResult is { } dash)
        {
            return dash;
        }

        return (title.Trim(), string.Empty);
    }

    private static (string Title, string DetectedSiteName)? TrySeparatorSplit(
        string title,
        Regex pattern,
        bool suffixOnly,
        Func<int, int, bool> guard
    )
    {
        var positions = pattern
            .Matches(title)
            .Cast<Match>()
            .Select(m => (m.Index, m.Length))
            .ToList();
        if (positions.Count == 0)
        {
            return null;
        }

        // Try suffix: split at last separator
        var last = positions[positions.Count - 1];
        var suffixTitle = title.Substring(0, last.Index).Trim();
        var suffixSite = title.Substring(last.Index + last.Length).Trim();
        if (guard(ContentScorer.CountWords(suffixTitle), ContentScorer.CountWords(suffixSite)))
        {
            return (suffixTitle, suffixSite);
        }

        // Try prefix: split at first separator
        if (!suffixOnly)
        {
            var first = positions[0];
            var prefixSite = title.Substring(0, first.Index).Trim();
            var prefixTitle = title.Substring(first.Index + first.Length).Trim();
            if (guard(ContentScorer.CountWords(prefixTitle), ContentScorer.CountWords(prefixSite)))
            {
                return (prefixTitle, prefixSite);
            }
        }

        return null;
    }

    private static string GetMetaContent(
        IReadOnlyList<MetaTagItem> metaTags,
        string attr,
        string value
    ) => GetMetaContents(metaTags, attr, value).FirstOrDefault() ?? string.Empty;

    private static IEnumerable<string> GetMetaContents(
        IReadOnlyList<MetaTagItem> metaTags,
        string attr,
        string value
    ) =>
        metaTags
            .Where(tag =>
                string.Equals(
                    attr == "name" ? tag.Name : tag.Property,
                    value,
                    StringComparison.OrdinalIgnoreCase
                )
            )
            .Select(tag => tag.Content?.Trim() ?? string.Empty);

    /// <summary>Reads a dotted property path from the schema.org data. Maps to <c>getSchemaProperty</c> in <c>metadata.ts</c>.</summary>
    internal static string GetSchemaProperty(
        IReadOnlyList<JsonNode?> schemaOrgData,
        string property,
        string defaultValue = ""
    )
    {
        if (schemaOrgData.Count == 0)
        {
            return defaultValue;
        }

        var root = new JsonArray();
        foreach (var item in schemaOrgData)
        {
            root.Add(item?.DeepClone());
        }

        var props = property.Split('.');
        var results = SearchSchema(root, props, isExactMatch: true);
        if (results.Count == 0)
        {
            results = SearchSchema(root, props, isExactMatch: false);
        }

        var unique = results.Where(r => r.Length > 0).Distinct(StringComparer.Ordinal).ToList();
        return unique.Count > 0 ? string.Join(", ", unique) : defaultValue;
    }

    private static List<string> SearchSchema(JsonNode? data, string[] props, bool isExactMatch)
    {
        switch (data)
        {
            case JsonValue value:
                return value.TryGetValue<string>(out var text) && props.Length == 0 ? [text] : [];

            case JsonArray array:
                if (props.Length > 0 && s_arrayIndex.IsMatch(props[0]))
                {
                    var index = int.Parse(
                        props[0].Substring(1, props[0].Length - 2),
                        System.Globalization.CultureInfo.InvariantCulture
                    );
                    return index < array.Count && array[index] is { } indexed
                        ? SearchSchema(indexed, props.Skip(1).ToArray(), isExactMatch)
                        : [];
                }

                if (props.Length == 0 && array.All(IsStringOrNumber))
                {
                    return array.Select(item => item!.ToString()).ToList();
                }

                return array.SelectMany(item => SearchSchema(item, props, isExactMatch)).ToList();

            case JsonObject obj:
                var currentProp = props.Length > 0 ? props[0] : string.Empty;
                if (currentProp.Length == 0)
                {
                    return
                        obj["name"] is JsonValue name
                        && name.TryGetValue<string>(out var n)
                        && n.Length > 0
                        ? [n]
                        : [];
                }

                var remaining = props.Skip(1).ToArray();
                if (obj.ContainsKey(currentProp))
                {
                    return SearchSchema(obj[currentProp], remaining, isExactMatch: true);
                }

                if (!isExactMatch)
                {
                    var nested = new List<string>();
                    foreach (var property in obj)
                    {
                        if (property.Value is JsonObject or JsonArray)
                        {
                            nested.AddRange(
                                SearchSchema(property.Value, props, isExactMatch: false)
                            );
                        }
                    }

                    if (nested.Count > 0)
                    {
                        return nested;
                    }
                }

                return [];

            default:
                return [];
        }
    }

    private static bool IsStringOrNumber(JsonNode? node) =>
        node is JsonValue value
        && (
            value.GetValueKind() == JsonValueKind.String
            || value.GetValueKind() == JsonValueKind.Number
        );
}
