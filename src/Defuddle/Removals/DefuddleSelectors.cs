// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

using System.Text.RegularExpressions;
using AngleSharp.Dom;

namespace Defuddle;

/// <summary>Removes clutter by selector. Maps to <c>defuddle/src/removals/selectors.ts</c>.</summary>
internal static class DefuddleSelectors
{
    private const string ScreenReaderLinkTextSelector =
        "a [class*=\"sr-only\"], a [class*=\"visually-hidden\"], a [class*=\"screen-reader-text\"]";

    private const string HeadingSelector = "h1, h2, h3, h4, h5, h6";

    private static readonly Regex s_linkAnnotation = DefuddleJsRegex.Create(
        @"^[\s,(–-]*(?:(?:link )?opens in (?:a )?new (?:window|tab)|new (?:window|tab)|external(?: link| site| website)?)[\s).]*\z",
        RegexOptions.IgnoreCase
    );

    private static readonly Regex s_responsiveShow = DefuddleJsRegex.Create(
        @"^(sm|md|lg|xl|2xl|min-\[|max-\[):(?:block|flex|grid|inline|table|contents)"
    );

    private static readonly Regex s_headingTag = DefuddleJsRegex.Create(@"^H[1-6]\z");

    private static readonly Regex s_delimiter = DefuddleJsRegex.Create(@"[\s_\-:.]");

    private static readonly Regex s_levelClass = DefuddleJsRegex.Create(
        @"\blevel\d+\b",
        RegexOptions.IgnoreCase
    );

    // Not an ECMAScript regex: it needs the Unicode categories.
    private static readonly Regex s_nonSlugCharacters = new(
        @"[^\p{L}\p{N}]+",
        RegexOptions.None,
        TimeSpan.FromSeconds(2)
    );

    private static readonly Regex s_arbitraryValue = DefuddleJsRegex.Create(@"\[[^\]]*\]");

    // Pre-compiled individual patterns, only used to name the matched pattern in debug mode.
    private static readonly Lazy<(string Pattern, Regex Regex, Regex Anchored)[]> s_individual =
        new(() =>
            DefuddleConstants
                .PartialSelectors.Select(p =>
                    (
                        p,
                        DefuddleJsRegex.Create(p, RegexOptions.IgnoreCase),
                        DefuddleJsRegex.Create("^(?:" + p + ")\\z", RegexOptions.IgnoreCase)
                    )
                )
                .ToArray()
        );

    public static void RemoveBySelector(
        IDocument document,
        bool removeExact,
        bool removePartial,
        IElement? mainContent,
        bool skipHiddenExactSelectors,
        List<DebugRemoval>? debugRemovals = null
    )
    {
        // Elements to remove, in the order they were found, with the way they matched.
        var toRemove = new List<(IElement Element, bool Exact, string? Selector)>();
        var marked = new HashSet<IElement>();

        // First collect elements matching exact selectors
        if (removeExact)
        {
            foreach (var element in QueryExact(document))
            {
                if (element.Parent == null)
                {
                    continue;
                }

                if (skipHiddenExactSelectors)
                {
                    var hiddenAncestor = element.Closest(DefuddleConstants.HiddenExactSkipSelector);
                    var role = (element.GetAttribute("role") ?? string.Empty).ToLowerInvariant();
                    if (
                        element.Matches(DefuddleConstants.HiddenExactSelector)
                        || (hiddenAncestor != null && role == "dialog")
                    )
                    {
                        continue;
                    }
                }

                // Skip elements inside code blocks (e.g. syntax highlighting spans).
                if (element.Closest("pre, code") != null)
                {
                    continue;
                }

                // Preserve table rows and cells unless hidden or inside a code block table (e.g. Hexo td.gutter)
                if (
                    IsTableCellOrRow(element)
                    && !element.Matches(DefuddleConstants.HiddenExactSelector)
                    && !IsInsideCodeTable(element)
                )
                {
                    continue;
                }

                // Skip elements with responsive show classes (e.g. "hidden sm:flex").
                if (
                    element.Matches(DefuddleConstants.HiddenExactSelector)
                    && HasResponsiveShowClass(DefuddleDom.GetClassName(element))
                )
                {
                    continue;
                }

                if (marked.Add(element))
                {
                    toRemove.Add((element, true, null));
                }
            }
        }

        if (removePartial)
        {
            // Process elements for partial matches
            foreach (
                var element in QueryBoth(
                    document,
                    mainContent,
                    DefuddleConstants.TestAttributesSelector
                )
            )
            {
                // Skip if already marked for removal
                if (marked.Contains(element))
                {
                    continue;
                }

                // Skip elements inside defuddle extractor output (e.g. comment trees)
                if (element.Closest("[data-defuddle]") != null)
                {
                    continue;
                }

                // Skip code elements and elements containing code blocks, where class names
                // indicate language or syntax, not page structure.
                var tag = element.TagName;
                if (
                    tag == "CODE"
                    || tag == "PRE"
                    || element.QuerySelector("pre") != null
                    || element.Closest("code, pre") != null
                )
                {
                    continue;
                }

                // Preserve table rows and cells except in tables holding code (e.g. Hexo td.gutter)
                if (IsTableCellOrRow(element) && !IsInsideCodeTable(element))
                {
                    continue;
                }

                // For headings, only the class is checked. IDs are auto-slugs and data-testid
                // values (e.g. "article-header") cause false positives.
                var isHeading = s_headingTag.IsMatch(tag);

                // Tailwind arbitrary values/variants contain CSS, not element labels. For example,
                // scroll-mt-[var(--article-breadcrumb-height)] does not make a section heading a breadcrumb.
                var className = s_arbitraryValue.Replace(
                    DefuddleDom.GetClassName(element),
                    string.Empty
                );
                var attributes = (
                    isHeading
                        ? className
                        : className
                            + " "
                            + (element.GetAttribute("data-component") ?? string.Empty)
                            + " "
                            + (element.GetAttribute("data-test") ?? string.Empty)
                            + " "
                            + (element.GetAttribute("data-testid") ?? string.Empty)
                            + " "
                            + (element.GetAttribute("data-test-id") ?? string.Empty)
                            + " "
                            + (element.GetAttribute("data-qa") ?? string.Empty)
                            + " "
                            + (element.GetAttribute("data-cy") ?? string.Empty)
                ).ToLowerInvariant();

                // The id is matched separately. A delimited id (e.g. "feedback-form") is substring-matched
                // like the other attributes, but a delimiter-less id is usually a content anchor concatenated
                // from heading words, so it must equal a selector token outright. Headings skip the id
                // entirely (they carry auto-generated slugs), as do inline elements inside paragraphs, which
                // may anchor terms like "term-related-claim".
                var skipId =
                    isHeading
                    || (
                        DefuddleConstants.InlineElements.Contains(tag.ToLowerInvariant())
                        && element.Closest("p") != null
                    );
                var rawId = skipId ? string.Empty : (element.Id ?? string.Empty).ToLowerInvariant();
                var id = IsLevelSectionHeadingId(element, rawId) ? string.Empty : rawId;

                // Skip if nothing to check
                var hasAttributes = attributes.TrimJs().Length > 0;
                if (!hasAttributes && id.Length == 0)
                {
                    continue;
                }

                var attributesMatch =
                    hasAttributes && DefuddleConstants.PartialSelectorsRegex.IsMatch(attributes);
                var idHasDelimiter = id.Length > 0 && s_delimiter.IsMatch(id);
                var idMatch =
                    id.Length > 0
                    && (
                        idHasDelimiter
                            ? DefuddleConstants.PartialSelectorsRegex.IsMatch(id)
                            : DefuddleConstants.PartialSelectorsAnchoredRegex.IsMatch(id)
                    );
                if (!attributesMatch && !idMatch)
                {
                    continue;
                }

                string? matchedPattern = null;
                if (debugRemovals != null)
                {
                    // Substring match when it came from attributes or a delimited id; otherwise the id
                    // matched a whole selector token (anchored).
                    var useSubstring = attributesMatch || idHasDelimiter;
                    var matchString = attributesMatch ? attributes : id;
                    matchedPattern = s_individual
                        .Value.FirstOrDefault(r =>
                            (useSubstring ? r.Regex : r.Anchored).IsMatch(matchString)
                        )
                        .Pattern;
                }

                marked.Add(element);
                toRemove.Add((element, false, matchedPattern));
            }

            // Screen-reader text is content, except known link annotations such as
            // "opens in a new window" on links that have visible text of their own.
            var annotations = QueryBoth(document, mainContent, ScreenReaderLinkTextSelector);
            var annotationSet = new HashSet<IElement>(annotations);
            foreach (var element in annotations)
            {
                var link = element.Closest("a");
                if (
                    link == null
                    || marked.Contains(element)
                    || element.Closest("code, pre, [data-defuddle]") != null
                    || !s_linkAnnotation.IsMatch(element.TextContent)
                    || !HasVisibleText(link, annotationSet, marked)
                )
                {
                    continue;
                }

                marked.Add(element);
                toRemove.Add((element, false, "screen-reader link text"));
            }
        }

        // Remove all collected elements in a single pass
        foreach (var (element, exact, selector) in toRemove)
        {
            // Skip elements that are ancestors of the main content to avoid disconnecting it.
            if (mainContent != null && element.Contains(mainContent))
            {
                continue;
            }

            // Anchor links inside headings are handled by the heading transform.
            if (element.TagName == "A" && element.Closest(HeadingSelector) != null)
            {
                continue;
            }

            // Skip footnote list containers, their parents, and immediate children
            // (e.g. wikidot div.footnote-footer).
            if (
                element.Matches(DefuddleConstants.FootnoteListSelectorsJoined)
                || element.QuerySelector(DefuddleConstants.FootnoteListSelectorsJoined) != null
                || element.ParentElement?.Matches(DefuddleConstants.FootnoteListSelectorsJoined)
                    == true
            )
            {
                continue;
            }

            // Protect footnote backref links generated by standardizeFootnotes
            if (
                element.ClassList.Contains("footnote-backref")
                && element.Closest("#footnotes") != null
            )
            {
                continue;
            }

            // Buttons that contain media: keep only the media and discard the button chrome.
            if (element.TagName == "BUTTON" && element.QuerySelector("img, picture, video") != null)
            {
                var parent = element.ParentElement;
                if (parent != null)
                {
                    foreach (var media in element.QuerySelectorAll("img, picture, video").ToList())
                    {
                        parent.InsertBefore(media, element);
                    }

                    element.Remove();
                }

                continue;
            }

            // Unwrap buttons in inline context to preserve text.
            if (
                element.TagName == "BUTTON"
                && element.Closest("p, li, td, th, span, h1, h2, h3, h4, h5, h6") != null
            )
            {
                var parent = element.Parent;
                if (parent != null)
                {
                    foreach (var child in element.ChildNodes.ToList())
                    {
                        parent.InsertBefore(child, element);
                    }

                    element.Remove();
                }

                continue;
            }

            debugRemovals?.Add(
                new DebugRemoval
                {
                    Step = "removeBySelector",
                    Selector = exact ? "exact" : selector,
                    Reason = exact
                        ? "exact selector match"
                        : "partial match: " + (selector ?? "undefined"),
                    Text = DefuddleDom.TextPreview(element),
                }
            );
            element.Remove();
        }
    }

    /// <summary>Maps to <c>hasResponsiveShowClass</c> in <c>utils/dom.ts</c>.</summary>
    internal static bool HasResponsiveShowClass(string className)
    {
        foreach (var token in className.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries))
        {
            if (s_responsiveShow.IsMatch(token))
            {
                return true;
            }
        }

        return false;
    }

    // The matches in the document, then the matches in the main content that the first query did not return.
    private static List<IElement> QueryBoth(
        IDocument document,
        IElement? mainContent,
        string selector
    )
    {
        IEnumerable<IElement> elements = document.QuerySelectorAll(selector);
        if (mainContent != null)
        {
            elements = elements.Concat(mainContent.QuerySelectorAll(selector));
        }

        return elements.Distinct().ToList();
    }

    // The elements that match any exact selector, in document order.
    private static IEnumerable<IElement> QueryExact(IDocument document)
    {
        var matches = document.QuerySelectorAll(DefuddleConstants.ExactSelectorsJoined);

        // The sibling selector is evaluated from its left side, which few pages have.
        var followers = document
            .QuerySelectorAll(DefuddleConstants.LoadMorePostsSelector)
            .Select(element => DefuddleDom.NextElementSibling(element))
            .Where(next =>
                string.Equals(next?.LocalName, "div", StringComparison.OrdinalIgnoreCase)
            )
            .ToList();
        if (followers.Count == 0)
        {
            return matches;
        }

        var matched = new HashSet<IElement>(matches);
        matched.UnionWith(followers!);
        return document.All.Where(matched.Contains).ToList();
    }

    // Layout tables (email newsletters, old sites) put clutter in cells too, so only
    // protect cells of tables with header structure.
    private static bool IsTableCellOrRow(IElement element)
    {
        var tag = element.TagName;
        if (tag != "TR" && tag != "TD" && tag != "TH")
        {
            return false;
        }

        // :scope > caption, :scope > thead, :scope > tr > th, :scope > tbody > tr > th
        var table = element.Closest("table");
        return table != null
            && table.Children.Any(child =>
                child.LocalName is "caption" or "thead"
                || (child.LocalName == "tr" && HasHeaderCell(child))
                || (
                    child.LocalName == "tbody"
                    && child.Children.Any(row => row.LocalName == "tr" && HasHeaderCell(row))
                )
            );
    }

    private static bool HasHeaderCell(IElement row) =>
        row.Children.Any(cell => cell.LocalName == "th");

    private static bool IsInsideCodeTable(IElement element) =>
        element.Closest("table")?.QuerySelector("pre") != null;

    private static bool IsLevelSectionHeadingId(IElement element, string id)
    {
        if (element.TagName != "SECTION" || id.Length == 0)
        {
            return false;
        }

        if (!s_levelClass.IsMatch(DefuddleDom.GetClassName(element)))
        {
            return false;
        }

        if (id.StartsWith("sec-", StringComparison.Ordinal))
        {
            return true;
        }

        var heading = element.QuerySelector(HeadingSelector);
        if (heading == null)
        {
            return false;
        }

        var slug = s_nonSlugCharacters
            .Replace(heading.TextContent.ToLowerInvariant(), "-")
            .Trim('-');
        return slug.Length > 0 && (id == slug || slug.EndsWith("-" + id, StringComparison.Ordinal));
    }

    private static bool HasVisibleText(
        INode node,
        HashSet<IElement> hidden,
        HashSet<IElement> toRemove
    ) =>
        node.ChildNodes.Any(child =>
            child switch
            {
                IText text => text.Data.TrimJs().Length > 0,
                IElement element => !hidden.Contains(element)
                    && !toRemove.Contains(element)
                    && HasVisibleText(element, hidden, toRemove),
                _ => false,
            }
        );
}
