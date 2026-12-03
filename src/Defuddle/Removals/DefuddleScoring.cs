// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

// Ported from defuddle (MIT, Copyright (c) 2025 Steph Ango). See the NOTICE file.

using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using AngleSharp.Dom;

namespace Defuddle;

/// <summary>Scores elements to find the main content and to remove non-content blocks. Maps to <c>ContentScorer</c> in <c>defuddle/src/removals/scoring.ts</c>.</summary>
internal static class ContentScorer
{
    private static readonly string[] s_contentIndicators =
    [
        "admonition",
        "article",
        "content",
        "entry",
        "image",
        "img",
        "font",
        "figure",
        "figcaption",
        "pre",
        "main",
        "post",
        "story",
        "table",
    ];

    // Text content to test against
    private static readonly string[] s_navigationIndicators =
    [
        "advertisement",
        "all rights reserved",
        "banner",
        "cookie",
        "comments",
        "copyright",
        "follow me",
        "follow us",
        "footer",
        "header",
        "homepage",
        "login",
        "menu",
        "more articles",
        "more like this",
        "most read",
        "nav",
        "navigation",
        "newsletter",
        "popular",
        "privacy",
        "recommended",
        "register",
        "related",
        "responses",
        "share",
        "sidebar",
        "sign in",
        "sign up",
        "signup",
        "social",
        "sponsored",
        "subscribe",
        "terms",
        "trending",
    ];

    // Classes that indicate non-content. These elements are not removed, but lower the score.
    private static readonly string[] s_nonContentPatterns =
    [
        "advert",
        "ad-",
        "ads",
        "banner",
        "cookie",
        "copyright",
        "footer",
        "header",
        "homepage",
        "menu",
        "nav",
        "newsletter",
        "popular",
        "privacy",
        "recommended",
        "related",
        "rights",
        "share",
        "sidebar",
        "social",
        "sponsored",
        "subscribe",
        "terms",
        "trending",
        "widget",
    ];

    // Social media profile URL pattern, used to detect author bios.
    private static readonly Regex s_socialProfilePattern = DefuddleJsRegex.Create(
        @"\b(linkedin\.com\/(in|company)\/|twitter\.com\/(?!intent\b)\w|x\.com\/(?!intent\b)\w|facebook\.com\/(?!share\b)\w|instagram\.com\/\w|threads\.net\/\w|mastodon\.\w)",
        RegexOptions.IgnoreCase
    );

    // Date pattern for detecting standalone bylines. No leading \b because textContent can concatenate adjacent elements without whitespace.
    private static readonly Regex s_datePattern = DefuddleJsRegex.Create(
        @"(?:(?:Jan|Feb|Mar|Apr|May|Jun|Jul|Aug|Sep|Oct|Nov|Dec)[a-z]*\s+\d{1,2}|\d{1,2}(?:st|nd|rd|th)?\s+(?:Jan|Feb|Mar|Apr|May|Jun|Jul|Aug|Sep|Oct|Nov|Dec)[a-z]*)",
        RegexOptions.IgnoreCase
    );

    // Author attribution pattern: case-sensitive "By" + capitalized name.
    private static readonly Regex s_bylinePattern = DefuddleJsRegex.Create(@"\bBy\s+[A-Z]");

    // Pre-compiled navigation indicator regexes for ScoreNonContentBlock.
    private static readonly Regex[] s_navigationIndicatorRegexes = s_navigationIndicators
        .Select(indicator => DefuddleJsRegex.Create(@"\b" + indicator.Replace(" ", @"\s+") + @"\b"))
        .ToArray();

    // Single combined regex for heading text matching in IsLikelyContent.
    private static readonly Regex s_navigationHeadingPattern = DefuddleJsRegex.Create(
        string.Join("|", s_navigationIndicators.Select(i => i.Replace(" ", @"\s+"))),
        RegexOptions.IgnoreCase
    );

    // Table of contents heading labels, excluded from heading wrapper protection.
    private static readonly Regex s_tocHeadingPattern = DefuddleJsRegex.Create(
        @"^(?:table of )?contents\z|^on this page\z|^in this (?:article|guide|post)\z",
        RegexOptions.IgnoreCase
    );

    // Date pattern for content scoring (extended with year).
    private static readonly Regex s_contentDatePattern = DefuddleJsRegex.Create(
        @"\b(?:(?:Jan|Feb|Mar|Apr|May|Jun|Jul|Aug|Sep|Oct|Nov|Dec)[a-z]*\s+\d{1,2},?\s+\d{4}|\d{1,2}(?:st|nd|rd|th)?\s+(?:Jan|Feb|Mar|Apr|May|Jun|Jul|Aug|Sep|Oct|Nov|Dec)[a-z]*,?\s+\d{4})\b",
        RegexOptions.IgnoreCase
    );

    // Author attribution pattern for content scoring.
    private static readonly Regex s_contentAuthorPattern = DefuddleJsRegex.Create(
        @"\b(?:by|written by|author:)\s+[A-Za-z\s]+\b",
        RegexOptions.IgnoreCase
    );

    private static readonly Regex s_endPunctuation = DefuddleJsRegex.Create(@"[.?!]");

    /// <summary>Counts words. Each CJK character counts as one word. Maps to <c>countWords</c> in <c>utils.ts</c>.</summary>
    public static int CountWords(string? text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return 0;
        }

        var cjkCount = 0;
        var wordCount = 0;
        var inWord = false;
        foreach (var code in text!)
        {
            if (
                (code >= 0x3040 && code <= 0x309f) // Hiragana
                || (code >= 0x30a0 && code <= 0x30ff) // Katakana
                || (code >= 0x3400 && code <= 0x4dbf) // CJK Extension A
                || (code >= 0x4e00 && code <= 0x9fff) // CJK Unified Ideographs
                || (code >= 0xf900 && code <= 0xfaff) // CJK Compatibility Ideographs
                || (code >= 0xac00 && code <= 0xd7af) // Korean Hangul
            )
            {
                cjkCount++;
                inWord = false;
            }
            else if (code <= 32)
            {
                inWord = false;
            }
            else if (!inWord)
            {
                wordCount++;
                inWord = true;
            }
        }

        return cjkCount + wordCount;
    }

    public static double ScoreElement(IElement element)
    {
        double score = 0;

        // Text density
        var text = element.TextContent ?? string.Empty;
        var words = CountWords(text);
        score += words;

        // Paragraph ratio
        var paragraphs = element.GetElementsByTagName("p").Length;
        score += paragraphs * 10;

        // Comma counting: prose text has commas, navigation doesn't
        score += CountCommas(text);

        // Image ratio (penalize high image density)
        var images = element.GetElementsByTagName("img").Length;
        var imageDensity = (double)images / (words == 0 ? 1 : words);
        score -= imageDensity * 3;

        // Position bonus (center/right elements)
        var style = element.GetAttribute("style") ?? string.Empty;
        var align = element.GetAttribute("align") ?? string.Empty;
        var isRightSide =
            style.Contains("float: right", StringComparison.Ordinal)
            || style.Contains("text-align: right", StringComparison.Ordinal)
            || align == "right";
        if (isRightSide)
        {
            score += 5;
        }

        // Content indicators
        if (s_contentDatePattern.IsMatch(text))
        {
            score += 10;
        }

        if (s_contentAuthorPattern.IsMatch(text))
        {
            score += 10;
        }

        // Check for common content classes/attributes
        var className = GetClassName(element).ToLowerInvariant();
        if (
            className.Contains("content", StringComparison.Ordinal)
            || className.Contains("article", StringComparison.Ordinal)
            || className.Contains("post", StringComparison.Ordinal)
        )
        {
            score += 15;
        }

        // Check for footnotes/references
        if (element.QuerySelector(DefuddleConstants.FootnoteInlineReferencesJoined) != null)
        {
            score += 10;
        }

        if (element.QuerySelector(DefuddleConstants.FootnoteListSelectorsJoined) != null)
        {
            score += 10;
        }

        // Check for nested tables (penalize)
        score -= element.GetElementsByTagName("table").Length * 5;

        // Additional scoring for table cells
        if (element.LocalName == "td")
        {
            // Table cells get a bonus for being in the main content area
            var parentTable = element.Closest("table");
            if (parentTable != null)
            {
                // Only favor cells in tables that look like old-style content layouts
                var tableWidth = ParseInt(parentTable.GetAttribute("width"));
                var tableAlign = parentTable.GetAttribute("align") ?? string.Empty;
                var tableClass = GetClassName(parentTable).ToLowerInvariant();
                var isTableLayout =
                    tableWidth > 400 // Common width for main content tables
                    || tableAlign == "center"
                    || tableClass.Contains("content", StringComparison.Ordinal)
                    || tableClass.Contains("article", StringComparison.Ordinal);

                if (isTableLayout)
                {
                    // Additional checks to ensure this is likely the main content cell
                    var allCells = parentTable.GetElementsByTagName("td").ToList();
                    var cellIndex = allCells.IndexOf(element);
                    var isCenterCell = cellIndex > 0 && cellIndex < allCells.Count - 1;
                    if (isCenterCell)
                    {
                        score += 10;
                    }
                }
            }
        }

        // Link density as a multiplier. It scales the score down proportionally rather than
        // applying a fixed penalty. Capped at a 0.5 reduction to avoid over-penalizing
        // link-heavy content like blog index pages.
        var linkTextLength = 0;
        foreach (var link in element.GetElementsByTagName("a"))
        {
            linkTextLength += (link.TextContent ?? string.Empty).Length;
        }

        var textLength = text.Length == 0 ? 1 : text.Length;
        var linkDensity = Math.Min((double)linkTextLength / textLength, 0.5);
        score *= 1 - linkDensity;

        return score;
    }

    public static IElement? FindBestElement(IEnumerable<IElement> elements, double minScore = 50)
    {
        IElement? bestElement = null;
        double bestScore = 0;
        foreach (var element in elements)
        {
            var score = ScoreElement(element);
            if (score > bestScore)
            {
                bestScore = score;
                bestElement = element;
            }
        }

        return bestScore > minScore ? bestElement : null;
    }

    /// <summary>Scores blocks based on their content and structure and removes those that are likely not content.</summary>
    public static void ScoreAndRemove(
        IDocument document,
        IElement? mainContent,
        List<DebugRemoval>? debugRemovals = null
    )
    {
        // Track all elements to be removed
        var elementsToRemove = new List<(IElement Element, double Score)>();
        var blockElements = document.QuerySelectorAll(DefuddleConstants.BlockElementsSelector);

        foreach (var element in blockElements)
        {
            // Skip ancestors of mainContent to avoid disconnecting it
            if (mainContent != null && element.Contains(mainContent))
            {
                continue;
            }

            // Skip elements inside code blocks: they are code structure, not page navigation
            if (element.Closest("pre") != null)
            {
                continue;
            }

            // Skip elements inside defuddle extractor output
            if (element.Closest("[data-defuddle]") != null)
            {
                continue;
            }

            // Skip elements inside table cells: a cell's content is structural, not a
            // standalone navigation block, and removing individual cells leaves the table malformed.
            if (element.Closest("td, th") != null)
            {
                continue;
            }

            // Skip elements that are likely to be content
            if (IsLikelyContent(element))
            {
                continue;
            }

            // If the score is below the threshold, mark for removal
            var score = ScoreNonContentBlock(element);
            if (score < 0)
            {
                elementsToRemove.Add((element, score));
            }
        }

        // Remove all collected elements in a single pass
        foreach (var (element, score) in elementsToRemove)
        {
            debugRemovals?.Add(
                new DebugRemoval
                {
                    Step = "scoreAndRemove",
                    Reason = "score: " + score.ToString(CultureInfo.InvariantCulture),
                    Text = DefuddleDom.TextPreview(element),
                }
            );
            element.Remove();
        }
    }

    /// <summary>Determines if an element is likely to be content based on its structure and attributes.</summary>
    public static bool IsLikelyContent(IElement element)
    {
        // Check if the element has a role that indicates content
        var role = element.GetAttribute("role");
        if (role is "article" or "main" or "contentinfo")
        {
            return true;
        }

        // Check if the element has a class or id that indicates content
        var className = GetClassName(element).ToLowerInvariant();
        var id = element.Id?.ToLowerInvariant() ?? string.Empty;
        foreach (var indicator in s_contentIndicators)
        {
            if (
                className.Contains(indicator, StringComparison.Ordinal)
                || id.Contains(indicator, StringComparison.Ordinal)
            )
            {
                return true;
            }
        }

        // Elements containing code blocks, tables, or figures are likely content
        if (element.QuerySelector("pre, table, figure, picture") != null)
        {
            return true;
        }

        var text = element.TextContent ?? string.Empty;
        var words = CountWords(text);

        // Heading wrappers: elements whose only content is a heading tag (common in page
        // builders like Elementor). Exclude navigation headings and ToC labels.
        var headingChild = element.QuerySelector("h1, h2, h3, h4, h5, h6");
        if (headingChild != null)
        {
            var headingText = (headingChild.TextContent ?? string.Empty).TrimJs();
            if (headingText.Length > 0 && headingText == text.TrimJs())
            {
                var headingLower = headingText.ToLowerInvariant();
                if (
                    !s_navigationHeadingPattern.IsMatch(headingLower)
                    && !s_tocHeadingPattern.IsMatch(headingLower)
                )
                {
                    return true;
                }
            }
        }

        // Check for headings that signal non-content sections (e.g. "Related articles")
        // even if the element has enough text/paragraphs to otherwise look like content.
        // Skip very large elements (1000+ words) as they are likely page-level wrappers.
        // Also skip elements that contain a non-navigation <h1>: the page title marks an article
        // wrapper, and a "Comments" or "Related" subsection inside it is scored as its own block.
        // Otherwise a short article body is removed together with its trailing comments section.
        if (words < 1000)
        {
            var hasNavigationHeading = false;
            var hasTitleHeading = false;
            foreach (var heading in element.QuerySelectorAll("h1, h2, h3, h4, h5, h6"))
            {
                var headingText = heading.TextContent.ToLowerInvariant().TrimJs();
                if (s_navigationHeadingPattern.IsMatch(headingText))
                {
                    hasNavigationHeading = true;
                }
                else if (headingText.Length > 0 && heading.LocalName == "h1")
                {
                    hasTitleHeading = true;
                }
            }

            if (hasTitleHeading)
            {
                hasNavigationHeading = false;
            }

            if (hasNavigationHeading)
            {
                if (words < 200)
                {
                    return false;
                }

                // Larger sections (e.g. card grids) are also non-content if they have high link density
                var linkCount = element.GetElementsByTagName("a").Length;
                var linkDensity = (double)linkCount / (words == 0 ? 1 : words);
                if (linkDensity > 0.2)
                {
                    return false;
                }
            }
        }

        // Article card listing detection
        if (IsCardGrid(element, words))
        {
            return false;
        }

        // Small elements containing social media profile links are likely author bios or social widgets.
        if (words < 80 && HasSocialProfileLink(element))
        {
            return false;
        }

        var paragraphs = element.GetElementsByTagName("p").Length;
        var listItems = element.GetElementsByTagName("li").Length;
        var contentBlocks = paragraphs + listItems;

        // If the element has a significant amount of text and paragraphs/list items, it's likely content
        if (words > 50 && contentBlocks > 1)
        {
            return true;
        }

        // Check for elements with significant text content, even if they don't have many paragraphs
        if (words > 100)
        {
            return true;
        }

        // Check for elements with text content and some paragraphs/list items
        if (words > 30 && contentBlocks > 0)
        {
            return true;
        }

        // Prose text with sentence-ending punctuation and low link density is likely content
        // even without <p> tags (e.g. transcript segments using divs/spans)
        if (words >= 10 && s_endPunctuation.IsMatch(text))
        {
            var linkCount = element.GetElementsByTagName("a").Length;
            var linkDensity = (double)linkCount / words;
            if (linkDensity < 0.1)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Scores a block element based on various criteria to determine if it's likely not content.
    /// Returns a negative score if the element is likely not content, a positive score if it is.
    /// </summary>
    public static double ScoreNonContentBlock(IElement element)
    {
        // Skip footnote list elements and their descendants
        try
        {
            if (
                element.Matches(DefuddleConstants.FootnoteListSelectorsJoined)
                || element.QuerySelector(DefuddleConstants.FootnoteListSelectorsJoined) != null
                || element.Closest(DefuddleConstants.FootnoteListSelectorsJoined) != null
            )
            {
                return 0;
            }
        }
        catch (DomException) { }

        double score = 0;

        var text = element.TextContent ?? string.Empty;
        var words = CountWords(text);

        // Skip very small elements
        if (words < 3)
        {
            return 0;
        }

        // Comma counting: prose has commas, navigation/boilerplate doesn't.
        score += CountCommas(text);

        var textLower = text.ToLowerInvariant();
        var indicatorMatches = 0;
        foreach (var regex in s_navigationIndicatorRegexes)
        {
            if (regex.IsMatch(textLower))
            {
                indicatorMatches++;
            }
        }

        score -= indicatorMatches * 10;

        // Check for high link density (navigation)
        var linkElements = element.GetElementsByTagName("a");
        var links = linkElements.Length;
        var linkDensity = (double)links / (words == 0 ? 1 : words);
        if (linkDensity > 0.5)
        {
            score -= 15;
        }

        // Check for high link text ratio (e.g. card groups, nav sections).
        // Requires multiple links to avoid penalizing content paragraphs wrapped in a single link.
        if (links > 1 && words < 80)
        {
            var linkTextLength = 0;
            foreach (var link in linkElements)
            {
                linkTextLength += (link.TextContent ?? string.Empty).Length;
            }

            var totalTextLength = text.Length;
            if (totalTextLength > 0 && (double)linkTextLength / totalTextLength > 0.8)
            {
                score -= 15;
            }
        }

        // Check for list structure (navigation)
        var lists =
            element.GetElementsByTagName("ul").Length + element.GetElementsByTagName("ol").Length;
        if (lists > 0 && links > lists * 3)
        {
            score -= 10;
        }

        // Check for social media profile links (author bios, social widgets)
        if (words < 80 && HasSocialProfileLink(element))
        {
            score -= 15;
        }

        // Penalize very small blocks that look like standalone author bylines with dates,
        // e.g. "By Author Name · March 4, 2026".
        if (words < 15 && s_bylinePattern.IsMatch(text) && s_datePattern.IsMatch(text))
        {
            score -= 10;
        }

        // Penalize blocks that look like article card grids
        if (IsCardGrid(element, words))
        {
            score -= 15;
        }

        // Check for specific class patterns that indicate non-content
        var className = GetClassName(element).ToLowerInvariant();
        var id = element.Id?.ToLowerInvariant() ?? string.Empty;
        foreach (var pattern in s_nonContentPatterns)
        {
            if (
                className.Contains(pattern, StringComparison.Ordinal)
                || id.Contains(pattern, StringComparison.Ordinal)
            )
            {
                score -= 8;
            }
        }

        return score;
    }

    /// <summary>Detects article card grids: blocks with 3+ headings and 2+ images but very little prose per heading.</summary>
    public static bool IsCardGrid(IElement element, int words)
    {
        if (words < 3 || words >= 500)
        {
            return false;
        }

        var headings = element.QuerySelectorAll("h2, h3, h4");
        if (headings.Length < 3)
        {
            return false;
        }

        if (element.QuerySelectorAll("img").Length < 2)
        {
            return false;
        }

        var headingWordCount = 0;
        foreach (var heading in headings)
        {
            headingWordCount += CountWords(heading.TextContent);
        }

        var prosePerHeading = (double)(words - headingWordCount) / headings.Length;
        return prosePerHeading < 20;
    }

    public static string GetClassName(IElement element)
    {
        return element.GetAttribute("class") ?? string.Empty;
    }

    private static bool HasSocialProfileLink(IElement element)
    {
        foreach (var link in element.GetElementsByTagName("a"))
        {
            var href = (link.GetAttribute("href") ?? string.Empty).ToLowerInvariant();
            if (s_socialProfilePattern.IsMatch(href))
            {
                return true;
            }
        }

        return false;
    }

    private static int CountCommas(string text)
    {
        var commas = 0;
        foreach (var c in text)
        {
            if (c == ',')
            {
                commas++;
            }
        }

        return commas;
    }

    // Mirrors JavaScript parseInt for the leading digits of an attribute value.
    private static int ParseInt(string? value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return 0;
        }

        var trimmed = value!.TrimJs();
        var end = 0;
        while (end < trimmed.Length && trimmed[end] >= '0' && trimmed[end] <= '9')
        {
            end++;
        }

        return
            end > 0
            && int.TryParse(
                trimmed.Substring(0, end),
                NumberStyles.None,
                CultureInfo.InvariantCulture,
                out var result
            )
            ? result
            : 0;
    }
}
