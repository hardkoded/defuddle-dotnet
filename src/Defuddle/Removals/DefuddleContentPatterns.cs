// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

using System.Globalization;
using System.Text.RegularExpressions;
using AngleSharp.Dom;

namespace Defuddle;

/// <summary>Removes boilerplate and metadata by content patterns. Maps to <c>defuddle/src/removals/content-patterns.ts</c>.</summary>
internal static class DefuddleContentPatterns
{
    private static readonly Regex s_contentDatePattern = Re(
        @"(?:(?:Jan|Feb|Mar|Apr|May|Jun|Jul|Aug|Sep|Oct|Nov|Dec)[a-z]*\s+\d{1,2}|\d{1,2}(?:st|nd|rd|th)?\s+(?:Jan|Feb|Mar|Apr|May|Jun|Jul|Aug|Sep|Oct|Nov|Dec)[a-z]*|\d{4}[-/]\d{1,2}[-/]\d{1,2})",
        RegexOptions.IgnoreCase
    );

    private static readonly Regex s_relativeTimePattern = Re(
        @"\b\d+\s+(?:second|minute|hour|day|week|month|year)s?\s+ago\b",
        RegexOptions.IgnoreCase
    );

    private static readonly Regex s_contentReadTimePattern = Re(
        @"\d+\s*min(?:ute)?s?\s+read\b|(?:read(?:ing)?\s+time)\s*:?\s*\d+\s*min(?:ute)?s?\b",
        RegexOptions.IgnoreCase
    );

    // Not an ECMAScript regex: it needs the Unicode categories.
    private static readonly Regex s_bylineUppercasePattern = new(
        @"^\p{Lu}",
        RegexOptions.None,
        TimeSpan.FromSeconds(2)
    );

    private static readonly Regex s_startsWithByPattern = Re(
        @"^(?:posted\s+)?by\s+\S",
        RegexOptions.IgnoreCase
    );

    private static readonly Regex s_metadataLabelPattern = Re(
        @"^(?:date|published|updated|posted|from|to|subject)\s*:",
        RegexOptions.IgnoreCase
    );

    private static readonly Regex[] s_boilerplatePatterns =
    [
        Re(
            @"^This (?:article|story|piece) (?:appeared|was published|originally appeared) in\b",
            RegexOptions.IgnoreCase
        ),
        Re(
            @"^A version of this (?:article|story) (?:appeared|was published) in\b",
            RegexOptions.IgnoreCase
        ),
        Re(@"^Originally (?:published|appeared) (?:in|on|at)\b", RegexOptions.IgnoreCase),
        Re(@"^Any re-?use permitted\b", RegexOptions.IgnoreCase),
        Re(@"^©\s*(?:Copyright\s+)?\d{4}", RegexOptions.IgnoreCase),
        Re(@"^Comments\z", RegexOptions.IgnoreCase),
        Re(@"^Leave a (?:comment|reply)\z", RegexOptions.IgnoreCase),
        Re(@"^Loading\.{3}\z", RegexOptions.None),
        Re(@"^Affiliate links\b.*\b(?:earn|commission)", RegexOptions.IgnoreCase),
        Re(@"\bRead our Comment Policy\b", RegexOptions.IgnoreCase),
        Re(@"^Thank you for (?:being part of|joining) our community\b", RegexOptions.IgnoreCase),
    ];

    private static readonly Regex s_newsletterPattern = Re(
        @"\bsubscribe\b[\s\S]{0,40}\bnewsletter\b|\bnewsletter\b[\s\S]{0,40}\bsubscribe\b|\bsign[- ]up\b[\s\S]{0,80}\b(?:newsletter|email alert)|\b(?:don[’']?t (?:want to )?miss|never miss)\b[\s\S]{0,80}\b(?:latest|best|exclusive|reports?|updates?|source)",
        RegexOptions.IgnoreCase
    );

    private static readonly Regex s_socialCounterPattern = Re(
        @"^\d+\s+(?:Likes?|Comments?|Shares?|Retweets?|Reposts?|Restacks?)\z",
        RegexOptions.IgnoreCase
    );

    private static readonly Regex s_timezoneWidgetPattern = Re(
        @"^current time in\z",
        RegexOptions.IgnoreCase
    );

    private static readonly Regex s_pinnedLabelPattern = Re(@"^pinned\z", RegexOptions.IgnoreCase);

    private static readonly Regex s_authorContactLabelPattern = Re(
        @"^(?:written by|(?:author|contact|reporter|correspondent)s?)\z",
        RegexOptions.IgnoreCase
    );

    private static readonly Regex s_shareAuthorLabel = Re(
        @"^(?:share|follow|authors?|written\s+by)\z",
        RegexOptions.IgnoreCase
    );

    // CONTENT_ELEMENT_SELECTOR minus img/picture: author avatars are common in metadata widgets
    private static readonly string s_contentElementNoImgSelector =
        DefuddleConstants.ContentElementSelector.Replace("img, picture, ", string.Empty);

    private static readonly Regex s_emailPattern = Re(@"[\w.-]+@[\w.-]+\.\w+", RegexOptions.None);

    private static readonly Regex s_phonePattern = Re(
        @"\(?\d{3}\)?[\s.‑–-]?\d{3}[\s.‑–-]?\d{4}",
        RegexOptions.None
    );

    private static readonly Regex s_headingTagPattern = Re(@"^H[1-6]\z", RegexOptions.None);

    private const string HeadingSelector = "h1, h2, h3, h4, h5, h6";

    private static readonly Regex s_relatedHeadingPattern = Re(
        @"^(?:related (?:posts?|articles?|content|stories|reads?|reading)|you (?:might|may|could) (?:also )?(?:like|enjoy|be interested in)|read (?:next|more|also)|further reading|see also|more (?:from .*|from|articles?|posts?|like this)|more to (?:read|explore)|explore more|about (?:the )?author|latest (?:news|events?|posts?|articles?|stories)(?:\s*[&+]\s*(?:news|events?|posts?|articles?|stories))?)\z",
        RegexOptions.IgnoreCase
    );

    // CTA headings that are never real content: safe to remove even as direct children
    private static readonly Regex s_ctaHeadingPattern = Re(
        @"^(?:subscribe|sign up|follow us|share this|stay (?:updated|connected)|join (?:us|our)|search (?:the |our )?(?:site|blog|archives?|newsroom|website|catalog|store|shop|database))\z",
        RegexOptions.IgnoreCase
    );

    private static readonly Regex s_relatedIntroPattern = Re(
        @"^for more (?:on|about)\b",
        RegexOptions.IgnoreCase
    );

    // Shared date/number patterns for stripping metadata text.
    private static readonly Regex[] s_metadataStripBase =
    [
        Re(
            @"\b(?:Jan(?:uary)?|Feb(?:ruary)?|Mar(?:ch)?|Apr(?:il)?|May|Jun(?:e)?|Jul(?:y)?|Aug(?:ust)?|Sep(?:t(?:ember)?)?|Oct(?:ober)?|Nov(?:ember)?|Dec(?:ember)?)\b",
            RegexOptions.IgnoreCase
        ),
        Re(
            @"\b(?:Mon(?:day)?|Tue(?:s(?:day)?)?|Wed(?:nesday)?|Thu(?:rs(?:day)?)?|Fri(?:day)?|Sat(?:urday)?|Sun(?:day)?)\b",
            RegexOptions.IgnoreCase
        ),
        Re(@"\b\d+(?:st|nd|rd|th)?\b", RegexOptions.None),
        Re(@"\d{4}[-/]\d{1,2}[-/]\d{1,2}", RegexOptions.None),
    ];

    // Read-time: strip everything including whitespace (expect empty residual)
    private static readonly Regex[] s_readTimeStripPatterns =
    [
        .. s_metadataStripBase,
        Re(@"\bmin(?:ute)?s?\b", RegexOptions.IgnoreCase),
        Re(@"\bread(?:ing)?\b", RegexOptions.IgnoreCase),
        Re(@"\btime\b", RegexOptions.IgnoreCase),
        Re(@"\bestimated\b", RegexOptions.IgnoreCase),
        Re(@"[/|·•—–\-,:.\s]+", RegexOptions.None),
    ];

    // Byline: preserve spaces so name words can be split
    private static readonly Regex[] s_bylineStripPatterns =
    [
        .. s_metadataStripBase,
        Re(@"\bby\b", RegexOptions.IgnoreCase),
        Re(@"[/|·•—–\-,]+", RegexOptions.None),
    ];

    private static readonly Regex s_sentenceEndPunct = Re(@"[.!?]", RegexOptions.None);

    private static readonly Regex s_sentenceEndsWithPunct = Re(@"[.!?]\z", RegexOptions.None);

    private static readonly Regex s_sentenceEndWithSpace = Re(@"[.!?]\s", RegexOptions.None);

    private static readonly Regex s_listenWidget = Re(
        @"\blisten\s+to\s+(?:this\s+)?(?:article|story|post|episode|podcast)\b",
        RegexOptions.IgnoreCase
    );

    private static readonly Regex s_tocHeading = Re(
        @"^(?:(?:table of )?contents|on this page|in this (?:article|guide|post))\z",
        RegexOptions.IgnoreCase
    );

    private static readonly Regex s_breadcrumbHref = Re(@"^/[a-zA-Z0-9_-]+/?\z", RegexOptions.None);

    private static readonly Regex s_parentIndexFile = Re(
        @"^index\.(html?|php)\z",
        RegexOptions.IgnoreCase
    );

    private static readonly Regex s_whitespace = Re(@"\s+", RegexOptions.None);

    private static readonly Regex s_trailingFileName = Re(@"/[^/]*\z", RegexOptions.None);

    private static readonly Regex s_residualSeparators = Re(@"[,\s/\-]+", RegexOptions.None);

    private static readonly Regex s_camelCaseBoundary = Re(@"([a-z])([A-Z])", RegexOptions.None);

    private static readonly Regex s_urlScheme = Re(
        @"^\s*[a-z][a-z0-9+.-]*:",
        RegexOptions.IgnoreCase
    );

    private static readonly Regex s_wwwPrefix = Re(@"^www\.", RegexOptions.None);

    /// <summary>
    /// Canonicalizes text for title/heading comparison: normalizes smart quotes, dashes, ellipses and whitespace,
    /// and lowercases. Maps to <c>normalizeText</c> in <c>utils.ts</c>.
    /// </summary>
    public static string NormalizeText(string text)
    {
        var normalized = text.Replace(' ', ' ')
            .Replace('‘', '\'')
            .Replace('’', '\'')
            .Replace('‚', '\'')
            .Replace('‛', '\'')
            .Replace('‒', '-')
            .Replace('–', '-')
            .Replace('—', '-')
            .Replace('―', '-')
            .Replace('“', '"')
            .Replace('”', '"')
            .Replace('„', '"')
            .Replace('‟', '"')
            .Replace("…", "...");
        return s_whitespace.Replace(normalized, " ").TrimJs().ToLowerInvariant();
    }

    /// <summary>
    /// Removes "eyebrow" elements: short category/taxonomy labels immediately preceding the first heading
    /// (e.g. "Blog post", "Announcements"). Runs before selector removal so the heading anchor is still present.
    /// </summary>
    public static void RemoveEyebrowLabel(
        IElement mainContent,
        List<DebugRemoval>? debugRemovals = null
    )
    {
        var firstHeading = mainContent.QuerySelector("h1") ?? mainContent.QuerySelector("h2");
        if (firstHeading == null)
        {
            return;
        }

        // Walk up through wrappers where the heading (or its ancestor) is the first child, so we can match
        // eyebrows that appear as siblings of a heading ancestor rather than of the heading directly.
        var current = firstHeading;
        while (
            current.ParentElement != null
            && !ReferenceEquals(current.ParentElement, mainContent)
            && DefuddleDom.PreviousElementSibling(current) == null
        )
        {
            current = current.ParentElement;
        }

        var prev = DefuddleDom.PreviousElementSibling(current);
        if (prev == null)
        {
            return;
        }

        var text = Text(prev);
        var words = ContentScorer.CountWords(text);
        if (words < 1 || words > 6)
        {
            return;
        }

        if (text.Length > 40)
        {
            return;
        }

        if (s_sentenceEndPunct.IsMatch(text))
        {
            return;
        }

        if (s_contentDatePattern.IsMatch(text))
        {
            return;
        }

        if (
            prev.QuerySelector(
                "img, picture, video, iframe, figure, table, pre, code, time, [datetime], "
                    + "h1, h2, h3, h4, h5, h6, ul, ol, blockquote"
            ) != null
        )
        {
            return;
        }

        Record(debugRemovals, "eyebrow label", prev, "removeEyebrowLabel");
        prev.Remove();
    }

    /// <summary>Removes elements by content patterns (read time, boilerplate, article cards).</summary>
    public static void RemoveByContentPattern(
        IElement mainContent,
        string url,
        string title,
        string description,
        List<DebugRemoval>? debugRemovals = null
    )
    {
        // Structural anchor for "where the prose body starts."
        var contentStart = DefuddleContentBoundary.FindContentStart(mainContent, title);
        bool IsPreContent(IElement el) =>
            DefuddleContentBoundary.IsAboveContentStart(el, contentStart);

        var normalizedTitle = NormalizeText(title);
        var normalizedDesc = NormalizeText(description);

        var firstList = mainContent.QuerySelector("ul, ol");
        if (firstList != null && IsBreadcrumbList(firstList))
        {
            var target = firstList;
            while (
                target.ParentElement != null
                && !ReferenceEquals(target.ParentElement, mainContent)
                && target.ParentElement.Children.Length == 1
            )
            {
                target = target.ParentElement;
            }

            Record(debugRemovals, "breadcrumb navigation list", target);
            target.Remove();
        }

        // Remove promotional block <a> elements appearing before the first heading. These are announcement
        // banners (e.g. "You're Invited: ...") injected above the article. Identified by: appears before the
        // first <h1>, has block children (a <div>), short text.
        var firstH1 = mainContent.QuerySelector("h1");
        if (firstH1 != null)
        {
            foreach (var link in mainContent.QuerySelectorAll("a[href]"))
            {
                if (link.Parent == null)
                {
                    continue;
                }

                if (!DefuddleContentBoundary.IsNodeBefore(link, firstH1))
                {
                    continue;
                }

                if (link.QuerySelector("div") == null)
                {
                    continue;
                }

                if (link.QuerySelector("img, picture, video") != null)
                {
                    continue;
                }

                var text = Text(link);
                if (ContentScorer.CountWords(text) > 25)
                {
                    continue;
                }

                if (s_sentenceEndWithSpace.IsMatch(text))
                {
                    continue;
                }

                Record(debugRemovals, "promotional banner link", link);
                link.Remove();
            }
        }

        // Remove hero header blocks: containers near the top of content that wrap date, title heading, author,
        // tags, and a hero image together.
        RemoveHeroHeader(mainContent, contentStart, debugRemovals);

        // Remove "Listen to this article" audio player widgets. Also remove pre-content audio/video in short
        // containers (player UI without prose).
        foreach (var media in mainContent.QuerySelectorAll("audio, video"))
        {
            if (media.Parent == null)
            {
                continue;
            }

            if (
                string.IsNullOrEmpty(media.GetAttribute("src"))
                && media.QuerySelector("source") == null
            )
            {
                continue;
            }

            var container = media;
            while (
                container.ParentElement != null
                && !ReferenceEquals(container.ParentElement, mainContent)
            )
            {
                if (ContentScorer.CountWords(Text(container.ParentElement)) > 25)
                {
                    break;
                }

                container = container.ParentElement;
            }

            var containerText = Text(container);
            var isListenWidget = s_listenWidget.IsMatch(containerText);

            // Pre-content audio/video in a short container is almost always a TTS widget: real podcast/media
            // embeds appear within the article body.
            var isPreContentPlayer =
                !isListenWidget
                && IsPreContent(container)
                && ContentScorer.CountWords(containerText) <= 25;
            if (isListenWidget || isPreContentPlayer)
            {
                Record(debugRemovals, "audio player widget", container);
                container.Remove();
            }
        }

        var contentText = mainContent.TextContent ?? string.Empty;
        Uri? parsedPageUrl = null;
        // The scheme test keeps a rooted path from parsing as a file URL on Unix, where new URL() throws.
        if (s_urlScheme.IsMatch(url) && Uri.TryCreate(url, UriKind.Absolute, out var parsedUri))
        {
            parsedPageUrl = parsedUri;
        }

        // Remove table of contents: lists of same-page anchor links near the top of content. These are
        // navigation aids that duplicate heading text and add noise to extracted content.
        foreach (var list in mainContent.QuerySelectorAll("ul, ol"))
        {
            if (list.Parent == null)
            {
                continue;
            }

            if (list.Closest("#footnotes") != null)
            {
                continue;
            }

            // Must be near the top of content: check before enumerating links
            var listText = Text(list);
            var listPos = IndexOf(contentText, Prefix(listText, 60));
            if (listPos < 0 || listPos > contentText.Length * 0.3)
            {
                continue;
            }

            var links = list.QuerySelectorAll("a[href]").ToList();
            if (links.Count < 3)
            {
                continue;
            }

            if (list.QuerySelector(DefuddleConstants.ContentElementSelector) != null)
            {
                continue;
            }

            // Count same-page anchor links (fragment-only or same-page URL with fragment)
            var anchorCount = 0;
            foreach (var link in links)
            {
                var href = link.GetAttribute("href") ?? string.Empty;
                if (href.StartsWith("#", StringComparison.Ordinal))
                {
                    anchorCount++;
                }
                else if (
                    parsedPageUrl != null
                    && href.IndexOf('#') >= 0
                    && Uri.TryCreate(parsedPageUrl, href, out var resolved)
                    && resolved.AbsolutePath == parsedPageUrl.AbsolutePath
                    && resolved.Host == parsedPageUrl.Host
                )
                {
                    anchorCount++;
                }
            }

            if (anchorCount < 3 || (double)anchorCount / links.Count < 0.8)
            {
                continue;
            }

            var target = list;
            while (
                target.ParentElement != null
                && !ReferenceEquals(target.ParentElement, mainContent)
                && target.ParentElement.Children.Length == 1
            )
            {
                target = target.ParentElement;
            }

            // Remove an adjacent preceding heading if it's a ToC label
            var prevEl = DefuddleDom.PreviousElementSibling(target);
            if (prevEl != null && s_headingTagPattern.IsMatch(prevEl.TagName))
            {
                if (s_tocHeading.IsMatch(Text(prevEl)))
                {
                    Record(debugRemovals, "table of contents heading", prevEl);
                    prevEl.Remove();
                }
            }

            // Remove surrounding HR separators that framed the ToC
            var prevSib = DefuddleDom.PreviousElementSibling(target);
            var nextSib = DefuddleDom.NextElementSibling(target);
            Record(debugRemovals, "table of contents", target);
            target.Remove();
            if (prevSib?.TagName == "HR")
            {
                prevSib.Remove();
            }

            if (nextSib?.TagName == "HR")
            {
                nextSib.Remove();
            }

            break;
        }

        var candidates = mainContent.QuerySelectorAll("p, span, div, time").ToList();

        // Single pass over candidates for all metadata-removal checks.
        var bylineFound = false;
        var authorDateFound = false;
        foreach (var el in candidates)
        {
            if (el.Parent == null)
            {
                continue;
            }

            var text = Text(el);
            var words = ContentScorer.CountWords(text);

            // All checks target short metadata elements; skip anything clearly too long.
            if (words > 15 || words == 0)
            {
                continue;
            }

            if (el.Closest("pre, code") != null)
            {
                continue;
            }

            var tag = el.TagName;
            var hasDate = s_contentDatePattern.IsMatch(text);
            if (hasDate && IsLabeledMetadata(el, mainContent))
            {
                continue;
            }

            // Defer indexOf: only compute when a check needs it
            var pos = -2; // sentinel: not yet computed
            int GetPos()
            {
                if (pos == -2)
                {
                    pos = IndexOf(contentText, text);
                }

                return pos;
            }

            // Remove "Current time in" timezone widgets (e.g. NYT live blogs). The label is a child of a
            // container that also holds timezone entries.
            if (s_timezoneWidgetPattern.IsMatch(text) && GetPos() <= 300)
            {
                var target = el;
                if (
                    target.ParentElement != null
                    && !ReferenceEquals(target.ParentElement, mainContent)
                )
                {
                    target = target.ParentElement;
                }

                Record(debugRemovals, "timezone widget", target);
                target.Remove();
                continue;
            }

            // Remove standalone "Pinned" labels (e.g. live blog pinned post markers).
            if (words == 1 && s_pinnedLabelPattern.IsMatch(text))
            {
                Record(debugRemovals, "pinned label", el);
                el.Remove();
                continue;
            }

            // Remove pre-content elements duplicating the page title or description. Targets non-heading title
            // elements (div, span) on sites with non-semantic markup: the title/description are already
            // extracted as metadata fields.
            foreach (
                var (normalized, reason) in new[]
                {
                    (normalizedTitle, "duplicate title"),
                    (normalizedDesc, "duplicate description"),
                }
            )
            {
                if (
                    normalized.Length > 0
                    && words >= 3
                    && IsPreContent(el)
                    && NormalizeText(text) == normalized
                )
                {
                    Record(debugRemovals, reason, el);
                    el.Remove();
                    break;
                }
            }

            if (el.Parent == null)
            {
                continue;
            }

            // Remove article metadata header blocks (DIV/P) near the top of content. Catches Tailwind-based
            // blog layouts with non-semantic date+category divs, and news site eyebrows with relative
            // timestamps (e.g. "21 hours ago - Politics & Policy").
            if (
                (tag == "DIV" || tag == "P")
                && words >= 1
                && words <= 10
                && (hasDate || s_relativeTimePattern.IsMatch(text))
                && !s_metadataLabelPattern.IsMatch(text)
                && !s_sentenceEndPunct.IsMatch(text)
                && IsPreContent(el)
            )
            {
                if (
                    !el.QuerySelectorAll("p, h1, h2, h3, h4, h5, h6")
                        .Any(b => ContentScorer.CountWords(b.TextContent) > 8)
                )
                {
                    Record(debugRemovals, "article metadata header block", el);
                    el.Remove();
                    continue;
                }
            }

            // Remove category/topic badge blocks near the start of content. These are small containers holding
            // only an image link and a category name link.
            if (
                tag == "DIV"
                && words >= 1
                && words <= 5
                && !s_sentenceEndPunct.IsMatch(text)
                && IsPreContent(el)
                && el.QuerySelector("img") != null
            )
            {
                var links = el.QuerySelectorAll("a[href]");
                if (links.Length > 0)
                {
                    var linkTextLen = 0;
                    foreach (var link in links)
                    {
                        linkTextLen += Text(link).Length;
                    }

                    if ((double)linkTextLen / (text.Length == 0 ? 1 : text.Length) >= 0.8)
                    {
                        Record(debugRemovals, "category badge", el);
                        el.Remove();
                        continue;
                    }
                }
            }

            // Remove standalone "By [Name]" author bylines near the start of content.
            if (
                !bylineFound
                && s_startsWithByPattern.IsMatch(text)
                && words >= 2
                && !s_sentenceEndsWithPunct.IsMatch(text)
                && IsPreContent(el)
            )
            {
                var target = WalkUpToWrapper(el, text, mainContent);
                Record(debugRemovals, "author byline", target);
                target.Remove();
                bylineFound = true;
                continue;
            }

            // Remove read time metadata (e.g. "8 min read", "Mar 4th 2026 | 3 min read"). With a date: any
            // position, no block children. Without: short text near the start.
            if (
                s_contentReadTimePattern.IsMatch(text)
                && (
                    hasDate
                        ? el.QuerySelectorAll("p, div, section, article").Length == 0
                        : words <= 5 && IsPreContent(el)
                )
            )
            {
                var cleaned = text;
                foreach (var pattern in s_readTimeStripPatterns)
                {
                    cleaned = pattern.Replace(cleaned, string.Empty);
                }

                if (cleaned.TrimJs().Length == 0)
                {
                    var target = hasDate ? el : WalkUpToWrapper(el, text, mainContent);
                    Record(debugRemovals, "read time metadata", target);
                    target.Remove();
                    continue;
                }
            }

            // Remove author + date bylines (name + date, any order) near the start.
            if (
                !authorDateFound
                && words >= 2
                && words <= 10
                && hasDate
                && !s_metadataLabelPattern.IsMatch(text)
                && IsPreContent(el)
            )
            {
                var residual = text;
                foreach (var pattern in s_bylineStripPatterns)
                {
                    residual = pattern.Replace(residual, string.Empty);
                }

                residual = residual.TrimJs();
                if (residual.Length > 0)
                {
                    var nameWords = s_whitespace.Split(residual).Where(w => w.Length > 0).ToList();
                    if (
                        nameWords.Count >= 1
                        && nameWords.Count <= 4
                        && nameWords.All(w => s_bylineUppercasePattern.IsMatch(w))
                    )
                    {
                        var target = WalkUpToWrapper(el, text, mainContent);
                        Record(debugRemovals, "author date metadata", target);
                        target.Remove();
                        authorDateFound = true;
                        continue;
                    }
                }
            }

            // Remove standalone date elements near the start of content.
            if (hasDate && words <= 5 && IsPreContent(el))
            {
                var residual = text;
                foreach (var pattern in s_metadataStripBase)
                {
                    residual = pattern.Replace(residual, string.Empty);
                }

                residual = s_residualSeparators.Replace(residual, string.Empty).TrimJs();
                if (residual.Length == 0)
                {
                    var target = WalkUpToWrapper(el, text, mainContent);
                    Record(debugRemovals, "standalone date metadata", target);
                    target.Remove();
                    continue;
                }
            }
        }

        // Remove standalone time/date elements near the start or end of content. A <time> in its own paragraph
        // at the boundary is metadata (publish date), but <time> inline within prose should be preserved.
        var timeElements = mainContent.QuerySelectorAll("time").ToList();
        foreach (var time in timeElements)
        {
            if (time.Parent == null)
            {
                continue;
            }

            // Walk up through inline/formatting wrappers only (i, em, span, b, strong). Stop at block elements
            // to avoid removing containers with other content.
            var target = time;
            var targetText = Text(target);
            while (
                target.ParentElement != null && !ReferenceEquals(target.ParentElement, mainContent)
            )
            {
                var parentTag = target.ParentElement.LocalName;
                var parentText = Text(target.ParentElement);

                // If parent is a <p> that only wraps this time, include it
                if (parentTag == "p" && parentText == targetText)
                {
                    target = target.ParentElement;
                    break;
                }

                // Only walk through inline formatting wrappers
                if (
                    (
                        parentTag == "i"
                        || parentTag == "em"
                        || parentTag == "span"
                        || parentTag == "b"
                        || parentTag == "strong"
                        || parentTag == "small"
                    )
                    && parentText == targetText
                )
                {
                    target = target.ParentElement;
                    targetText = parentText;
                    continue;
                }

                break;
            }

            var text = Text(target);
            var words = ContentScorer.CountWords(text);
            if (words > 10)
            {
                continue;
            }

            // Check if this element is near the start or end of mainContent
            var pos = IndexOf(contentText, text);
            var distFromEnd = contentText.Length - (pos + text.Length);
            if (pos > 200 && distFromEnd > 200)
            {
                continue;
            }

            Record(debugRemovals, "boundary date element", target);
            target.Remove();
        }

        // Remove blog post metadata lists near content boundaries. These are short <ul>/<ol>/<dl> elements where
        // every item is a brief label + value pair (date, reading time, author, share, etc.) with no prose
        // sentences. <dl> elements are also checked: they often appear as author metadata blocks.
        foreach (var list in mainContent.QuerySelectorAll("ul, ol, dl"))
        {
            if (list.Parent == null)
            {
                continue;
            }

            // Skip the standardized footnotes list
            if (list.Closest("#footnotes") != null)
            {
                continue;
            }

            // Skip sub-lists: they belong to the parent list item, and are typically introduced by its text
            // (e.g. "for scrolling:")
            if (list.ParentElement?.Closest("li") != null)
            {
                continue;
            }

            // A list in a table cell is the cell's content
            if (list.Closest("td, th") != null)
            {
                continue;
            }

            var isDl = list.TagName == "DL";
            var items = list
                .Children.Where(el => isDl ? el.TagName == "DD" : el.TagName == "LI")
                .ToList();

            // For description lists, allow single-item (e.g. one author block); for ul/ol require at least 2
            // items to avoid removing single-item content lists.
            var minItems = isDl ? 1 : 2;
            if (items.Count < minItems || items.Count > 8)
            {
                continue;
            }

            // Must be near the start or end of content
            var listText = Text(list);
            var listPos = IndexOf(contentText, listText);
            var distFromEnd = contentText.Length - (listPos + listText.Length);
            if (listPos > 500 && distFromEnd > 500)
            {
                continue;
            }

            // Skip lists introduced by a preceding heading or paragraph ending with ":": those are content
            // lists, not standalone metadata
            var prevSibling = DefuddleDom.PreviousElementSibling(list);
            if (prevSibling != null)
            {
                // Direct heading or a wrapper div containing a heading (e.g. GitHub's div.markdown-heading)
                if (IsOrContainsHeading(prevSibling))
                {
                    continue;
                }

                var prevText = Text(prevSibling);
                if (prevText.EndsWith(":", StringComparison.Ordinal))
                {
                    continue;
                }
            }

            // Every item must be very short (label + value) with no prose
            var isMetadata = true;
            foreach (var item in items)
            {
                var text = Text(item);
                var words = ContentScorer.CountWords(text);
                if (words > 8)
                {
                    isMetadata = false;
                    break;
                }

                // Prose has sentence-ending punctuation; metadata doesn't
                if (s_sentenceEndsWithPunct.IsMatch(text))
                {
                    isMetadata = false;
                    break;
                }
            }

            if (!isMetadata)
            {
                continue;
            }

            // Total text should be very short: this is metadata, not content
            if (ContentScorer.CountWords(listText) > 30)
            {
                continue;
            }

            var target = WalkUpToWrapper(list, listText, mainContent);
            Record(debugRemovals, "blog metadata list", target);
            target.Remove();
        }

        // Remove section breadcrumbs and back-navigation links. Matches short elements (div, span, p) containing
        // a link to a parent path, and bare <a> elements used as standalone back links (e.g. "← back").
        var urlPath = parsedPageUrl?.AbsolutePath ?? string.Empty;
        var pageHost = parsedPageUrl == null ? string.Empty : Hostname(parsedPageUrl);
        if (urlPath.Length > 0)
        {
            var shortElements = mainContent.QuerySelectorAll("div, span, p, a[href]");
            var firstHeading = mainContent.QuerySelector("h1, h2, h3");
            foreach (var el in shortElements)
            {
                if (el.Parent == null)
                {
                    continue;
                }

                var text = Text(el);
                var words = ContentScorer.CountWords(text);
                if (words > 10)
                {
                    continue;
                }

                // Must be a leaf-ish element (no block children)
                if (el.QuerySelectorAll("p, div, section, article").Length > 0)
                {
                    continue;
                }

                // For bare <a> elements, skip if embedded in flowing prose (parent has other text). Exception:
                // allow embedded <a> elements that appear before the first heading: these are back-navigation
                // links in page headers, not inline prose links.
                if (
                    el.Matches("a[href]")
                    && el.ParentElement != null
                    && !ReferenceEquals(el.ParentElement, mainContent)
                )
                {
                    var parentText = Text(el.ParentElement);
                    if (parentText != text)
                    {
                        // Skip links inside paragraphs: these are inline prose links, not breadcrumbs
                        if (el.Closest("p") != null)
                        {
                            continue;
                        }

                        if (firstHeading == null)
                        {
                            continue;
                        }

                        if (!DefuddleContentBoundary.IsNodeBefore(el, firstHeading))
                        {
                            continue;
                        }
                    }
                }

                var link = el.Matches("a[href]") ? el : el.QuerySelector("a[href]");
                if (link == null)
                {
                    continue;
                }

                if (
                    !Uri.TryCreate(
                        parsedPageUrl,
                        link.GetAttribute("href") ?? string.Empty,
                        out var linkUri
                    )
                )
                {
                    continue;
                }

                // Breadcrumbs point within the same site: an off-site path prefix match is content
                if (Hostname(linkUri) != pageHost)
                {
                    continue;
                }

                var linkPath = linkUri.AbsolutePath;

                // Also catch index.html links to a parent directory (e.g. ../index.html)
                var linkDir = s_trailingFileName.Replace(linkPath, "/");
                var isParentIndex =
                    s_parentIndexFile.IsMatch(linkPath.Split('/').Last())
                    && urlPath.StartsWith(linkDir, StringComparison.Ordinal);
                // Whole segments only: /blog is a parent of /blog/2024/post but not of /blogosphere/post
                var parentPrefix = linkPath.EndsWith("/", StringComparison.Ordinal)
                    ? linkPath
                    : linkPath + "/";
                if (
                    linkPath != "/"
                    && linkPath != urlPath
                    && (urlPath.StartsWith(parentPrefix, StringComparison.Ordinal) || isParentIndex)
                )
                {
                    Record(debugRemovals, "section breadcrumb", el);
                    el.Remove();
                }
            }
        }

        // Remove trailing external link lists: a heading + list of purely off-site links as the last content
        // block (affiliate picks, product roundups, etc.). Only removed when nothing meaningful follows.
        if (pageHost.Length > 0)
        {
            foreach (var heading in mainContent.QuerySelectorAll("h2, h3, h4, h5, h6"))
            {
                if (heading.Parent == null)
                {
                    continue;
                }

                var list = DefuddleDom.NextElementSibling(heading);
                if (list == null || (list.TagName != "UL" && list.TagName != "OL"))
                {
                    continue;
                }

                var items = list.Children.Where(el => el.TagName == "LI").ToList();
                if (items.Count < 2)
                {
                    continue;
                }

                // The list must be the last meaningful block: nothing after it except whitespace or empty
                // elements. Walk up through ancestors to check siblings at each level up to mainContent.
                var trailingContent = false;
                IElement? checkEl = list;
                while (checkEl != null && !ReferenceEquals(checkEl, mainContent))
                {
                    var sibling = DefuddleDom.NextElementSibling(checkEl);
                    while (sibling != null)
                    {
                        if (Text(sibling).Length > 0)
                        {
                            trailingContent = true;
                            break;
                        }

                        sibling = DefuddleDom.NextElementSibling(sibling);
                    }

                    if (trailingContent)
                    {
                        break;
                    }

                    checkEl = checkEl.ParentElement;
                }

                if (trailingContent)
                {
                    continue;
                }

                // Every list item must be primarily a link pointing off-site
                var allExternalLinks = true;
                foreach (var item in items)
                {
                    var links = item.QuerySelectorAll("a[href]");
                    if (links.Length == 0)
                    {
                        allExternalLinks = false;
                        break;
                    }

                    var itemText = Text(item);
                    var linkTextLen = 0;
                    foreach (var link in links)
                    {
                        linkTextLen += Text(link).Length;
                        if (
                            Uri.TryCreate(
                                parsedPageUrl,
                                link.GetAttribute("href") ?? string.Empty,
                                out var linkUri
                            )
                            && Hostname(linkUri) == pageHost
                        )
                        {
                            allExternalLinks = false;
                            break;
                        }
                    }

                    if (!allExternalLinks)
                    {
                        break;
                    }

                    if (linkTextLen < itemText.Length * 0.6)
                    {
                        allExternalLinks = false;
                        break;
                    }
                }

                if (!allExternalLinks)
                {
                    continue;
                }

                Record(debugRemovals, "trailing external link list", heading);
                Record(debugRemovals, "trailing external link list", list);
                list.Remove();
                heading.Remove();
            }
        }

        // Remove trailing "related posts" blocks: a container at the end of content whose children are all
        // short, link-dense paragraphs with no prose sentences.
        var lastChild = mainContent.LastElementChild;
        while (lastChild != null && (lastChild.TagName == "HR" || lastChild.TagName == "BR"))
        {
            lastChild = DefuddleDom.PreviousElementSibling(lastChild);
        }

        if (
            lastChild != null
            && (
                lastChild.TagName == "SECTION"
                || lastChild.TagName == "DIV"
                || lastChild.TagName == "ASIDE"
            )
        )
        {
            var paras = new List<IElement>();
            var hasNonPara = false;
            foreach (var child in lastChild.Children)
            {
                var text = Text(child);
                if (text.Length == 0)
                {
                    continue;
                }

                if (child.TagName == "P")
                {
                    paras.Add(child);
                }
                else if (child.TagName != "BR")
                {
                    hasNonPara = true;
                    break;
                }
            }

            if (paras.Count >= 2 && !hasNonPara)
            {
                var allLinkDense = paras.All(p =>
                {
                    var text = s_whitespace.Replace(Text(p), " ");
                    var links = p.QuerySelectorAll("a[href]");
                    if (links.Length == 0)
                    {
                        return false;
                    }

                    var linkTextLen = 0;
                    foreach (var link in links)
                    {
                        linkTextLen += Text(link).Length;
                    }

                    if ((double)linkTextLen / (text.Length == 0 ? 1 : text.Length) <= 0.6)
                    {
                        return false;
                    }

                    var nonLinkText = text;
                    foreach (var link in links)
                    {
                        nonLinkText = ReplaceAllOrdinal(nonLinkText, Text(link));
                    }

                    return !s_sentenceEndPunct.IsMatch(nonLinkText);
                });
                if (allLinkDense)
                {
                    Record(debugRemovals, "trailing related posts block", lastChild);
                    lastChild.Remove();
                }
            }
        }

        // Remove trailing thin sections: the last few direct children of mainContent that contain a heading but
        // very little prose. These are typically CTAs, newsletter prompts, or promotional sections that have
        // been partially stripped by prior removal steps.
        var totalWords = ContentScorer.CountWords(mainContent.TextContent);
        if (totalWords > 300)
        {
            // Walk backwards from the last direct child of mainContent, collecting trailing elements that are
            // thin (empty or very short prose). Exclude SVG text (path data) from word counts.
            var trailingEls = new List<IElement>();
            var trailingWords = 0;
            var child = mainContent.LastElementChild;
            while (child != null)
            {
                // Skip the standardized footnotes container (appended at the end by standardizeFootnotes)
                if (child.Id == "footnotes")
                {
                    child = DefuddleDom.PreviousElementSibling(child);
                    continue;
                }

                // An <hr> is a content boundary: include it and stop walking
                if (child.TagName == "HR")
                {
                    trailingEls.Add(child);
                    break;
                }

                // Count prose words, excluding SVG path data which inflates word counts
                var svgWords = 0;
                foreach (var svg in child.QuerySelectorAll("svg"))
                {
                    svgWords += ContentScorer.CountWords(svg.TextContent);
                }

                var words = ContentScorer.CountWords(Text(child)) - svgWords;
                if (words > 25)
                {
                    break;
                }

                trailingWords += words;
                trailingEls.Add(child);
                child = DefuddleDom.PreviousElementSibling(child);
            }

            // Must have a heading in the trailing elements and total < 15% of content. Skip if trailing
            // elements contain content indicators (math, code, tables, images) or multiple prose paragraphs
            // (which indicate a real content section like a conclusion).
            if (trailingEls.Count >= 1 && trailingWords < totalWords * 0.15)
            {
                var hasHeading = trailingEls.Any(IsOrContainsHeading);
                var hasContent = trailingEls.Any(el =>
                    el.QuerySelector(DefuddleConstants.ContentElementSelector) != null
                );

                // Multiple prose paragraphs indicate a conclusion, not a CTA/promo block.
                var proseParagraphs = 0;
                foreach (var el in trailingEls)
                {
                    if (el.TagName == "P" && ContentScorer.CountWords(el.TextContent) > 5)
                    {
                        proseParagraphs++;
                    }
                }

                if (hasHeading && !hasContent && proseParagraphs < 2)
                {
                    foreach (var el in trailingEls)
                    {
                        Record(debugRemovals, "trailing thin section", el);
                        el.Remove();
                    }
                }
            }
        }

        // Remove boilerplate sentences and trailing non-content. Search elements for end-of-article
        // boilerplate, then truncate from the best ancestor that has siblings to remove.
        var fullText = mainContent.TextContent ?? string.Empty;
        foreach (var el in mainContent.QuerySelectorAll("p, div, span, section"))
        {
            if (el.Parent == null)
            {
                continue;
            }

            if (el.Closest("pre, code") != null)
            {
                continue;
            }

            var text = Text(el);
            var words = ContentScorer.CountWords(text);
            if (words > 50 || words < 1)
            {
                continue;
            }

            foreach (var pattern in s_boilerplatePatterns)
            {
                if (!pattern.IsMatch(text))
                {
                    continue;
                }

                // Walk up to find an ancestor that has next siblings to truncate. Don't walk all the way to
                // mainContent's direct child: if there's a single wrapper div, that would remove everything.
                var target = el;
                while (
                    target.ParentElement != null
                    && !ReferenceEquals(target.ParentElement, mainContent)
                )
                {
                    if (DefuddleDom.NextElementSibling(target) != null)
                    {
                        break;
                    }

                    target = target.ParentElement;
                }

                // Only truncate if there's substantial content before the boilerplate
                var targetText = target.TextContent ?? string.Empty;
                var targetPos = IndexOf(fullText, targetText);
                if (targetPos < 200)
                {
                    // Walk-up reached a high-level wrapper (targetPos ~ 0). Can't safely truncate from there.
                    // But if the original element is a trailing orphan with no following siblings, remove it
                    // directly.
                    if (!ReferenceEquals(target, el) && DefuddleDom.NextElementSibling(el) == null)
                    {
                        Record(debugRemovals, "boilerplate text", el);
                        el.Remove();
                    }

                    continue;
                }

                RemoveTrailingWithCascade(target, mainContent, debugRemovals);
                break;
            }
        }

        // Remove "Related posts" / "Read next" / "About the Author" sections identified by their heading text.
        foreach (var heading in mainContent.QuerySelectorAll("h2, h3, h4, h5, h6"))
        {
            if (heading.Parent == null)
            {
                continue;
            }

            var headingText = Text(heading);
            var isCta = s_ctaHeadingPattern.IsMatch(headingText);
            if (!isCta && !s_relatedHeadingPattern.IsMatch(headingText))
            {
                continue;
            }

            // Must appear after substantial content
            if (IndexOf(contentText, headingText) < 500)
            {
                continue;
            }

            var target = WalkUpIsolated(heading, mainContent);

            // Mid-article injection (e.g. a "Related Stories" card block dropped between paragraphs). Remove
            // just that block: truncating from here would discard the rest of the article.
            if (HasFollowingProse(target))
            {
                if (ReferenceEquals(target, heading))
                {
                    continue;
                }

                Record(debugRemovals, "inline related content section", target);
                target.Remove();
                continue;
            }

            if (ReferenceEquals(target, heading))
            {
                // Heading is a direct child: only remove CTA headings (never real content)
                if (!isCta)
                {
                    continue;
                }

                RemoveTrailingSiblings(heading, true, debugRemovals);
            }
            else
            {
                RemoveThinPrecedingSection(target, debugRemovals);
                Record(debugRemovals, "related content section", target);
                RemoveTrailingWithCascade(target, mainContent, debugRemovals);
            }

            break;
        }

        // Remove orphaned "For more on/about ..." intro paragraphs left behind after related content embeds are
        // stripped by selector removal.
        foreach (var el in mainContent.QuerySelectorAll("p"))
        {
            if (el.Parent == null)
            {
                continue;
            }

            var text = Text(el);
            if (!s_relatedIntroPattern.IsMatch(text))
            {
                continue;
            }

            if (ContentScorer.CountWords(text) > 20)
            {
                continue;
            }

            if (el.QuerySelector(DefuddleConstants.ContentElementSelector) != null)
            {
                continue;
            }

            Record(debugRemovals, "related content intro", el);
            el.Remove();
        }

        // Remove related post card grids that lack a detectable heading (e.g. the heading was removed by
        // removeLowScoring before this step runs). Matches a container whose children are predominantly
        // image-bearing cards (img + heading).
        var contentWordCount = ContentScorer.CountWords(contentText);
        foreach (var el in mainContent.QuerySelectorAll("div, ul, ol"))
        {
            if (el.Parent == null)
            {
                continue;
            }

            if (el.Children.Length < 2)
            {
                continue;
            }

            // Two cards need two images, so one subtree scan rejects nav and footer lists before paying for the
            // per-child scans below.
            if (el.QuerySelectorAll("img, picture").Length < 2)
            {
                continue;
            }

            var children = el.Children.ToList();

            // Each qualifying card must contain an image and either a heading or a link (headings may have been
            // stripped by earlier selector removal steps)
            var cardCount = children.Count(c =>
                c.QuerySelector("img, picture") != null
                && (c.QuerySelector("h2, h3, h4") != null || c.QuerySelector("a[href]") != null)
            );
            if (cardCount < 2 || cardCount < children.Count * 0.7)
            {
                continue;
            }

            // Must appear after substantial content (not a top-of-page listing). Cards whose titles were
            // stripped by earlier steps have no text to locate, so those fall back to document order, and must
            // every one link elsewhere: which separates related-post grids from caption-less article galleries.
            var firstText = Prefix(Text(children[0]), 30);
            var followsContent =
                firstText.Length >= 5
                    ? IndexOf(contentText, firstText) >= 500
                    : children.All(c => c.QuerySelector("a[href]") != null)
                        && PrecedingProseWords(el, mainContent) >= 100;
            if (!followsContent)
            {
                continue;
            }

            // Skip grids whose text is a large share of total content (e.g. numbered takeaways).
            var gridWords = ContentScorer.CountWords(el.TextContent);
            if (contentWordCount > 0 && (double)gridWords / contentWordCount > 0.3)
            {
                continue;
            }

            var target = WalkUpIsolated(el, mainContent);
            if (ReferenceEquals(target, el))
            {
                continue;
            }

            // The removal target must be essentially the grid itself (plus a heading). If it wraps substantial
            // prose, the grid is an illustrative image row inside a real article section, not a related-posts
            // block: removing it would take the section and everything after.
            var targetWords = ContentScorer.CountWords(target.TextContent);
            if (targetWords > gridWords * 2 + 15)
            {
                continue;
            }

            // Related cards trail the article. If prose follows the grid, it is an illustrative image row
            // mid-article and removing its trailing siblings would drop real content.
            if (HasFollowingProse(target))
            {
                continue;
            }

            RemoveThinPrecedingSection(target, debugRemovals);
            Record(debugRemovals, "related post cards", target);
            RemoveTrailingSiblings(target, true, debugRemovals);
            break;
        }

        // Remove newsletter signup sections identified by their text content. Catches signup forms whose class
        // names are hashed (e.g. Chakra UI apps) after the <form> element itself has been removed by selector
        // removal.
        foreach (var el in mainContent.QuerySelectorAll("div, section, aside"))
        {
            if (el.Parent == null)
            {
                continue;
            }

            if (el.Closest("pre, code") != null)
            {
                continue;
            }

            if (!IsNewsletterElement(el, 60))
            {
                continue;
            }

            // Walk up while the parent doesn't have significantly more content (i.e. the newsletter is the only
            // or near-only child).
            var elWords = ContentScorer.CountWords(Text(el));
            var target = el;
            while (
                target.ParentElement != null && !ReferenceEquals(target.ParentElement, mainContent)
            )
            {
                var parentWords = ContentScorer.CountWords(Text(target.ParentElement));
                if (parentWords > elWords * 2 + 15)
                {
                    break;
                }

                target = target.ParentElement;
            }

            Record(debugRemovals, "newsletter signup", target);
            target.Remove();
            break;
        }

        // Remove newsletter signup lists: <ul> elements whose only content is newsletter signup links (e.g.
        // Guardian standfirst).
        foreach (var el in mainContent.QuerySelectorAll("ul"))
        {
            if (el.Parent == null)
            {
                continue;
            }

            if (!IsNewsletterElement(el, 30))
            {
                continue;
            }

            Record(debugRemovals, "newsletter signup list", el);
            el.Remove();
            break;
        }

        // Remove author/contact info blocks near the end of content. These contain labels like "Written by" or
        // "Contact" alongside names, email addresses, and phone numbers.
        foreach (var el in mainContent.QuerySelectorAll("div, section"))
        {
            if (el.Parent == null)
            {
                continue;
            }

            var text = Text(el);
            var words = ContentScorer.CountWords(text);
            if (words < 2 || words > 40)
            {
                continue;
            }

            // Must be near the end of content
            var pos = IndexOf(contentText, Prefix(text, 60));
            if (pos < 0)
            {
                continue;
            }

            var distFromEnd = contentText.Length - (pos + text.Length);
            if (distFromEnd > 300)
            {
                continue;
            }

            // Must contain an author/contact label
            var hasLabel = false;
            foreach (var child in el.QuerySelectorAll("div, span, p, dt, dd, li"))
            {
                if (s_authorContactLabelPattern.IsMatch(Text(child)))
                {
                    hasLabel = true;
                    break;
                }
            }

            if (!hasLabel)
            {
                continue;
            }

            // Must also contain contact info (email or phone) or a mailto link
            var hasContactInfo =
                s_emailPattern.IsMatch(text)
                || s_phonePattern.IsMatch(text)
                || el.QuerySelector("a[href^=\"mailto:\"]") != null;
            if (!hasContactInfo)
            {
                continue;
            }

            var target = WalkUpIsolated(el, mainContent);
            Record(debugRemovals, "author contact block", target);
            target.Remove();
            break;
        }

        // Remove author/share metadata widgets: short containers with labels like "Author", "Share", "Written
        // by" common in Tailwind/Next.js blog templates. Images excluded from content check since author
        // avatars are common.
        foreach (var el in mainContent.QuerySelectorAll("p, span, div"))
        {
            if (el.Parent == null)
            {
                continue;
            }

            var elText = Text(el);
            if (!s_shareAuthorLabel.IsMatch(elText))
            {
                continue;
            }

            if (el.Closest("pre, code") != null || el.QuerySelector("pre, code") != null)
            {
                continue;
            }

            var container = el;
            while (
                container.ParentElement != null
                && !ReferenceEquals(container.ParentElement, mainContent)
            )
            {
                var parent = container.ParentElement;
                if (ContentScorer.CountWords(Text(parent)) > 15)
                {
                    break;
                }

                container = parent;
            }

            if (container.QuerySelector(s_contentElementNoImgSelector) != null)
            {
                continue;
            }

            Record(debugRemovals, "author/share widget", container);
            container.Remove();
        }

        // Remove social engagement counters ("9 Likes", "3 Comments", etc.). Check block elements near the end of
        // content, and bare <a> elements (no href) anywhere.
        foreach (var el in mainContent.QuerySelectorAll("a, p, div, span"))
        {
            if (el.Parent == null)
            {
                continue;
            }

            var text = Text(el);
            if (!s_socialCounterPattern.IsMatch(text))
            {
                continue;
            }

            if (el.Closest("pre, code") != null || el.QuerySelector("pre, code") != null)
            {
                continue;
            }

            if (el.TagName == "A" && !string.IsNullOrEmpty(el.GetAttribute("href")))
            {
                continue;
            }

            if (el.TagName != "A")
            {
                var pos = IndexOf(contentText, text);
                var distFromEnd = contentText.Length - (pos + text.Length);
                if (distFromEnd > 200)
                {
                    continue;
                }
            }

            var target = WalkUpToWrapper(el, text, mainContent);
            Record(debugRemovals, "social engagement counter", target);
            target.Remove();
        }

        // Remove trailing tag/category link blocks: short blocks near the end of content containing only links
        // (e.g. "Features", "Amazon", "Amazon Kindle"). These are tag clouds or category link sections
        // appended after the article body.
        foreach (var el in mainContent.QuerySelectorAll("div"))
        {
            if (el.Parent == null)
            {
                continue;
            }

            var text = Text(el);
            var words = ContentScorer.CountWords(text);
            if (words < 1 || words > 10)
            {
                continue;
            }

            if (s_sentenceEndPunct.IsMatch(text))
            {
                continue;
            }

            if (el.QuerySelector(DefuddleConstants.ContentElementSelector) != null)
            {
                continue;
            }

            var pos = IndexOf(contentText, text);
            if (pos < 0)
            {
                continue;
            }

            var distFromEnd = contentText.Length - (pos + text.Length);
            if (distFromEnd > 300)
            {
                continue;
            }

            var links = el.QuerySelectorAll("a[href]");
            if (links.Length == 0)
            {
                continue;
            }

            var linkTextLen = 0;
            foreach (var link in links)
            {
                linkTextLen += Text(link).Length;
            }

            if ((double)linkTextLen / (text.Length == 0 ? 1 : text.Length) < 0.8)
            {
                continue;
            }

            Record(debugRemovals, "trailing tag link block", el);
            el.Remove();
        }
    }

    private static Regex Re(string pattern, RegexOptions options) =>
        DefuddleJsRegex.Create(pattern, options);

    private static string Text(IElement el) => (el.TextContent ?? string.Empty).TrimJs();

    private static string Prefix(string text, int length) =>
        text.Length <= length ? text : text.Substring(0, length);

    // JavaScript indexOf: ordinal, and an empty needle matches at 0.
    private static int IndexOf(string haystack, string needle) =>
        haystack.IndexOf(needle, StringComparison.Ordinal);

    // JavaScript text.split(x).join(''): removes every occurrence.
    private static string ReplaceAllOrdinal(string text, string value) =>
        value.Length == 0 ? text : text.Replace(value, string.Empty);

    private static bool IsOrContainsHeading(IElement el) =>
        s_headingTagPattern.IsMatch(el.TagName) || el.QuerySelector(HeadingSelector) != null;

    private static bool IsNewsletterElement(IElement el, int maxWords)
    {
        var text = Text(el);
        var words = ContentScorer.CountWords(text);
        if (words < 2 || words > maxWords)
        {
            return false;
        }

        if (el.QuerySelector(DefuddleConstants.ContentElementSelector) != null)
        {
            return false;
        }

        var normalizedText = s_camelCaseBoundary
            .Replace(text, "$1 $2")
            .Replace('‘', '\'')
            .Replace('’', '\'');
        return s_newsletterPattern.IsMatch(normalizedText);
    }

    // True when a following sibling of `el` contains a paragraph of article prose, meaning `el` is embedded
    // mid-article rather than trailing it.
    private static bool HasFollowingProse(IElement el, int minWords = 25)
    {
        var sibling = DefuddleDom.NextElementSibling(el);
        while (sibling != null)
        {
            if (sibling.TagName == "P" && ContentScorer.CountWords(sibling.TextContent) >= minWords)
            {
                return true;
            }

            foreach (var p in sibling.QuerySelectorAll("p"))
            {
                if (ContentScorer.CountWords(p.TextContent) >= minWords)
                {
                    return true;
                }
            }

            sibling = DefuddleDom.NextElementSibling(sibling);
        }

        return false;
    }

    // Words of article prose appearing before `el` in document order. Used when an element has no text of its
    // own to locate within the content string.
    private static int PrecedingProseWords(IElement el, IElement mainContent)
    {
        var words = 0;
        IElement? node = el;
        while (node != null && !ReferenceEquals(node, mainContent))
        {
            var sibling = DefuddleDom.PreviousElementSibling(node);
            while (sibling != null)
            {
                if (sibling.TagName == "P")
                {
                    words += ContentScorer.CountWords(sibling.TextContent);
                }
                else
                {
                    foreach (var p in sibling.QuerySelectorAll("p"))
                    {
                        words += ContentScorer.CountWords(p.TextContent);
                    }
                }

                sibling = DefuddleDom.PreviousElementSibling(sibling);
            }

            node = node.ParentElement;
        }

        return words;
    }

    private static IElement WalkUpToWrapper(IElement el, string text, IElement mainContent)
    {
        var target = el;
        while (target.ParentElement != null && !ReferenceEquals(target.ParentElement, mainContent))
        {
            if (Text(target.ParentElement) != text)
            {
                break;
            }

            target = target.ParentElement;
        }

        return target;
    }

    // A date inside a labeled row belongs to that row, even when only the label's sibling span contains the
    // date. Do not strip individual values from it.
    private static bool IsLabeledMetadata(IElement el, IElement mainContent)
    {
        for (
            IElement? current = el;
            current != null && !ReferenceEquals(current, mainContent);
            current = current.ParentElement
        )
        {
            var text = Text(current);
            if (ContentScorer.CountWords(text) > 15)
            {
                break;
            }

            if (s_metadataLabelPattern.IsMatch(text))
            {
                return true;
            }
        }

        return false;
    }

    private static void Record(
        List<DebugRemoval>? debugRemovals,
        string reason,
        IElement element,
        string step = "removeByContentPattern"
    ) =>
        debugRemovals?.Add(
            new DebugRemoval
            {
                Step = step,
                Reason = reason,
                Text = DefuddleDom.TextPreview(element),
            }
        );

    // JavaScript URL.hostname without a leading "www.". A mailto URL has no host there, unlike System.Uri.
    private static string Hostname(Uri uri) =>
        uri.Scheme == Uri.UriSchemeMailto
            ? string.Empty
            : s_wwwPrefix.Replace(uri.Host, string.Empty);

    private static void RemoveTrailingSiblings(
        IElement element,
        bool removeSelf,
        List<DebugRemoval>? debugRemovals
    )
    {
        var sibling = DefuddleDom.NextElementSibling(element);
        while (sibling != null)
        {
            var next = DefuddleDom.NextElementSibling(sibling);
            if (sibling.Id == "footnotes")
            {
                sibling = next;
                continue;
            }

            Record(debugRemovals, "trailing non-content", sibling);
            sibling.Remove();
            sibling = next;
        }

        if (removeSelf)
        {
            Record(debugRemovals, "boilerplate text", element);
            element.Remove();
        }
    }

    // Remove `target` and all following siblings, then cascade upward removing trailing siblings at each
    // ancestor level up to `mainContent`.
    private static void RemoveTrailingWithCascade(
        IElement target,
        IElement mainContent,
        List<DebugRemoval>? debugRemovals
    )
    {
        var ancestors = new List<IElement>();
        var anc = target.ParentElement;
        while (anc != null && !ReferenceEquals(anc, mainContent))
        {
            ancestors.Add(anc);
            anc = anc.ParentElement;
        }

        RemoveTrailingSiblings(target, true, debugRemovals);
        foreach (var ancestor in ancestors)
        {
            RemoveTrailingSiblings(ancestor, false, debugRemovals);
        }
    }

    // Walk up from `el` toward `mainContent` as long as each level has no preceding siblings with meaningful
    // content (<= 10 words total). Returns the highest such ancestor. Used to find the outermost container that
    // is exclusively a trailing/isolated section.
    private static IElement WalkUpIsolated(IElement el, IElement mainContent)
    {
        var target = el;
        while (target.ParentElement != null && !ReferenceEquals(target.ParentElement, mainContent))
        {
            var precedingWords = 0;
            var sib = DefuddleDom.PreviousElementSibling(target);
            while (sib != null)
            {
                precedingWords += ContentScorer.CountWords(sib.TextContent);
                if (precedingWords > 10)
                {
                    break;
                }

                sib = DefuddleDom.PreviousElementSibling(sib);
            }

            if (precedingWords > 10)
            {
                break;
            }

            target = target.ParentElement;
        }

        return target;
    }

    // If the element immediately preceding `target` is a thin section (< 50 words, no content elements), remove
    // it. These are typically CTA or promo blocks before related-posts sections.
    private static void RemoveThinPrecedingSection(
        IElement target,
        List<DebugRemoval>? debugRemovals
    )
    {
        var prevSib = DefuddleDom.PreviousElementSibling(target);
        if (prevSib == null)
        {
            return;
        }

        if (ContentScorer.CountWords(prevSib.TextContent) >= 50)
        {
            return;
        }

        if (prevSib.QuerySelector(DefuddleConstants.ContentElementSelector) != null)
        {
            return;
        }

        // If prevSib is preceded by a heading (or a wrapper containing one), it's the body of a named section,
        // not a CTA block: leave it alone.
        var beforePrev = DefuddleDom.PreviousElementSibling(prevSib);
        if (beforePrev != null && IsOrContainsHeading(beforePrev))
        {
            return;
        }

        Record(debugRemovals, "thin CTA section", prevSib);
        prevSib.Remove();
    }

    // Remove "hero header" blocks: wrappers that group a heading, a <time>, and typically a hero image/byline at
    // the top of a blog post. A <time> above the content boundary is the entry point; we walk up toward the
    // largest ancestor that still has little prose (contains h1 + time but < 30 non-metadata words).
    private static void RemoveHeroHeader(
        IElement mainContent,
        IElement? contentStart,
        List<DebugRemoval>? debugRemovals
    )
    {
        var timeElements = mainContent.QuerySelectorAll("time");
        if (timeElements.Length == 0)
        {
            return;
        }

        foreach (var time in timeElements)
        {
            // Must sit above the content body: i.e. pre-content metadata.
            if (!DefuddleContentBoundary.IsAboveContentStart(time, contentStart))
            {
                continue;
            }

            // Walk up from the <time> element to find the largest ancestor that contains both a heading and a
            // <time>, but has little prose.
            IElement? bestBlock = null;
            var current = time.ParentElement;
            while (current != null && !ReferenceEquals(current, mainContent))
            {
                // Must contain both a heading and a time element
                var hasHeadingAndTime =
                    current.QuerySelector("h1, h2") != null
                    && current.QuerySelector("time") != null;
                if (hasHeadingAndTime)
                {
                    var blockText = Text(current);
                    var totalWords = ContentScorer.CountWords(blockText);

                    // Count words in metadata elements (headings, time, tagged lists). Avoid double-counting
                    // nested elements.
                    var metadataEls = new List<IElement>();
                    foreach (var el in current.QuerySelectorAll("h1, h2, h3, time, [aria-label]"))
                    {
                        // Skip if this element is inside another metadata element
                        var dominated = false;
                        foreach (var existing in metadataEls)
                        {
                            if (existing.Contains(el))
                            {
                                dominated = true;
                                break;
                            }
                        }

                        if (!dominated)
                        {
                            metadataEls.Add(el);
                        }
                    }

                    var metadataWords = 0;
                    foreach (var el in metadataEls)
                    {
                        metadataWords += ContentScorer.CountWords(el.TextContent);
                    }

                    var proseWords = totalWords - metadataWords;
                    if (proseWords < 30)
                    {
                        bestBlock = current;
                    }
                    else
                    {
                        // Too much prose: stop walking up
                        break;
                    }
                }

                current = current.ParentElement;
            }

            if (bestBlock != null)
            {
                Record(debugRemovals, "hero header block", bestBlock);
                bestBlock.Remove();
                return;
            }
        }
    }

    // Some CMSs inject a breadcrumb (Home > Posts > Title) as the first element of the article body with no
    // semantic class: identified by internal-only links where at least one targets the site root or a shallow
    // path (/archive, /posts, /blog).
    private static bool IsBreadcrumbList(IElement list)
    {
        var listItems = list.QuerySelectorAll("li");
        if (listItems.Length < 2 || listItems.Length > 8)
        {
            return false;
        }

        var listLinks = list.QuerySelectorAll("a").ToList();
        if (listLinks.Count < 1 || listLinks.Count >= listItems.Length)
        {
            return false;
        }

        if (list.QuerySelector("img, p, figure, blockquote") != null)
        {
            return false;
        }

        // Breadcrumb items are short labels (e.g. "Home", "Blog", "Post Title"). Content lists have longer prose
        // items: reject if any item exceeds 8 words.
        foreach (var item in listItems)
        {
            if (ContentScorer.CountWords(item.TextContent) > 8)
            {
                return false;
            }
        }

        var allInternal = true;
        var hasBreadcrumbLink = false;
        var shortLinkTexts = true;
        foreach (var a in listLinks)
        {
            var href = a.GetAttribute("href") ?? string.Empty;
            if (
                href.StartsWith("http", StringComparison.Ordinal)
                || href.StartsWith("//", StringComparison.Ordinal)
            )
            {
                allInternal = false;
                break;
            }

            if (href == "/" || s_breadcrumbHref.IsMatch(href))
            {
                hasBreadcrumbLink = true;
            }

            if (Text(a).Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).Length > 5)
            {
                shortLinkTexts = false;
            }
        }

        return allInternal && hasBreadcrumbLink && shortLinkTexts;
    }
}
