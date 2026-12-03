// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

using System.Globalization;
using System.Text.RegularExpressions;
using AngleSharp.Dom;

namespace Defuddle;

/// <summary>Footnote and reference standardization. Maps to <c>defuddle/src/elements/footnotes.ts</c>.</summary>
internal static class DefuddleFootnotes
{
    private static readonly TimeSpan s_timeout = TimeSpan.FromSeconds(2);

    /// <summary>Matches heading text for loose footnote section delimiters. Maps to <c>FOOTNOTE_SECTION_RE</c>.</summary>
    public static readonly Regex FootnoteSectionRe = new(
        @"^(foot\s*notes?|end\s*notes?|notes?|references?)\z",
        RegexOptions.IgnoreCase,
        s_timeout
    );

    /// <summary>Standardizes the footnotes and references of an element. Maps to <c>standardizeFootnotes</c>.</summary>
    public static void StandardizeFootnotes(IElement element)
    {
        var doc = element.Owner;
        if (doc is null)
        {
            // No document available
            return;
        }

        var handler = new FootnoteHandler(doc);
        handler.StandardizeFootnotes(element);
    }

    private sealed class FootnoteData(IElement content, string originalId)
    {
        public IElement Content { get; } = content;

        public string OriginalId { get; } = originalId;

        public List<string> Refs { get; } = [];
    }

    private sealed class CollectState
    {
        // JavaScript object keys that are integers iterate in ascending order.
        public SortedDictionary<int, FootnoteData> Footnotes { get; } = [];

        public HashSet<string> ProcessedIds { get; } = [];

        public int Count { get; set; } = 1;
    }

    private sealed class FootnoteHandler(IDocument doc)
    {
        // Return/backref symbols used as backlink text (Unicode arrows + ASCII caret)
        private static readonly Regex s_backrefSymbols = new(
            @"^[\^↩↥↑↵⤴⤵⏎]+\z",
            RegexOptions.None,
            s_timeout
        );

        // MediaWiki cite_ref backref href pattern
        private static readonly Regex s_citeRef = new(@"^#cite_ref-", RegexOptions.None, s_timeout);

        // Numeric footnote marker with optional wrapping brackets/parens (e.g. "1", "[1]", "(23)", "([1])").
        private static readonly Regex s_footnoteMarker = new(
            @"^\[?\(?([0-9]{1,4})\)?\]?\z",
            RegexOptions.None,
            s_timeout
        );

        private static readonly Regex s_footnoteRef = new(
            @"^footnoteref-([0-9]+)\z",
            RegexOptions.None,
            s_timeout
        );

        private static readonly Regex s_citeNote = new(
            @"(?:cite_note|cite_ref)-(.+)",
            RegexOptions.None,
            s_timeout
        );

        private static readonly Regex s_citeNoteOnly = new(
            @"cite_note-(.+)",
            RegexOptions.None,
            s_timeout
        );

        private static readonly Regex s_bibRef = new(
            @"bib\.bib([0-9]+)",
            RegexOptions.None,
            s_timeout
        );

        private static readonly Regex s_footnoteDivId = new(
            @"^footnote-([0-9]+)\z",
            RegexOptions.None,
            s_timeout
        );

        private static readonly Regex s_leadingDot = new(
            @"^\s*\.\s*",
            RegexOptions.None,
            s_timeout
        );

        private static readonly Regex s_numericAnchorText = new(
            @"^[0-9]+[.)]*\s*\z",
            RegexOptions.None,
            s_timeout
        );

        private static readonly Regex s_leadingNumber = new(
            @"^[0-9]+\.\s*",
            RegexOptions.None,
            s_timeout
        );

        private static readonly Regex s_leadingWhitespace = new(
            @"^\s+",
            RegexOptions.None,
            s_timeout
        );

        private static readonly Regex s_wordRef = new(
            @"^_ftnref([0-9]+)\z",
            RegexOptions.None,
            s_timeout
        );

        private static readonly Regex s_gdocId = new(
            @"^ftnt([0-9]+)\z",
            RegexOptions.None,
            s_timeout
        );

        private static readonly Regex s_heading = new(@"^h[1-6]\z", RegexOptions.None, s_timeout);

        private static readonly Regex s_footnoteWord = new(
            "footnote",
            RegexOptions.IgnoreCase,
            s_timeout
        );

        private static readonly Regex s_backrefLeadingText = new(
            @"^[\s\^,.;]*\z",
            RegexOptions.None,
            s_timeout
        );

        private static readonly Regex s_whitespaceOnly = new(
            @"^\s*\z",
            RegexOptions.None,
            s_timeout
        );

        private static readonly Regex s_nonDigits = new(@"\D", RegexOptions.None, s_timeout);

        private static readonly Regex s_canonicalNumber = new(
            @"^[1-9][0-9]*\z",
            RegexOptions.None,
            s_timeout
        );

        private static readonly Regex s_variationSelectors = new(
            "[︎️]",
            RegexOptions.None,
            s_timeout
        );

        private static readonly (
            string Selector,
            Func<IElement, string> Extract
        )[] s_inlineRefExtractors =
        [
            ("sup.footnoteref", el =>
            {
                var link = el.QuerySelector("a[id^=\"footnoteref-\"]");
                return link is null
                    ? string.Empty
                    : s_footnoteRef.Match(link.Id ?? string.Empty).Groups[1].Value;
            }),
            // Nature.com
            ("a[id^=\"ref-link\"]", el => (el.TextContent ?? string.Empty).Trim()),
            // Science.org
            ("a[role=\"doc-biblioref\"]", el =>
            {
                var xmlRid = el.GetAttribute("data-xml-rid");
                if (!string.IsNullOrEmpty(xmlRid))
                {
                    return xmlRid;
                }

                var href = el.GetAttribute("href") ?? string.Empty;
                return href.StartsWith("#core-", StringComparison.Ordinal)
                    ? ReplaceFirst(href, "#core-", string.Empty)
                    : string.Empty;
            }),
            // Substack
            ("a.footnote-anchor, span.footnote-hovercard-target a", el =>
                ReplaceFirst(el.Id ?? string.Empty, "footnote-anchor-", string.Empty)
                    .ToLowerInvariant()
            ),
            // MediaWiki / Wikipedia: take the id from the last matching child anchor.
            ("sup.reference", el =>
            {
                var id = string.Empty;
                foreach (var link in el.QuerySelectorAll("a"))
                {
                    var href = link.GetAttribute("href") ?? string.Empty;
                    var match = s_citeNote.Match(LastPathSegment(href));
                    if (match.Success)
                    {
                        id = match.Groups[1].Value.ToLowerInvariant();
                    }
                }

                return id;
            }),
            ("sup[id^=\"fnref:\"], span[id^=\"fnref:\"]", el =>
                ReplaceFirst(el.Id ?? string.Empty, "fnref:", string.Empty).ToLowerInvariant()
            ),
            ("sup[id^=\"fnr\"]", el =>
                ReplaceFirst(el.Id ?? string.Empty, "fnr", string.Empty).ToLowerInvariant()
            ),
            ("sup.footnote-reference", el => GetHrefFragment(el.QuerySelector("a[href^=\"#\"]"))),
            (
                "span.footnote-reference",
                // LessWrong uses id="fnrefXXX" on the span when data-footnote-id is missing.
                el =>
                {
                    var attrId = el.GetAttribute("data-footnote-id") ?? string.Empty;
                    if (attrId.Length > 0)
                    {
                        return attrId;
                    }

                    var id = el.Id ?? string.Empty;
                    return id.StartsWith("fnref", StringComparison.Ordinal)
                        ? ReplaceFirst(id, "fnref", string.Empty).ToLowerInvariant()
                        : string.Empty;
                }
            ),
            ("span.footnote-link", el => el.GetAttribute("data-footnote-id") ?? string.Empty),
            ("a.citation", el => (el.TextContent ?? string.Empty).Trim()),
            ("a[id^=\"fnref\"]", el =>
                ReplaceFirst(el.Id ?? string.Empty, "fnref", string.Empty).ToLowerInvariant()
            ),
            // O'Reilly/HTMLBook: <a data-type="noteref" href="chNN.html#chMMfnK"> — the id is the
            // href fragment, which may include a same-document filename prefix.
            ("a[data-type=\"noteref\"]", GetHrefFragment),
        ];

        private readonly List<IElement> _pendingRemovals = [];

        // References already pointing at a collected footnote, so matching must skip them.
        private readonly HashSet<IElement> _createdRefs = [];

        public void StandardizeFootnotes(IElement element)
        {
            var sidenotes = CollectInlineSidenotes(element);
            var footnotes = CollectHiddenAsideFootnotes(element, NextFootnoteNumber(sidenotes));
            MergeFootnotes(footnotes, CollectFootnotes(element), sidenotes);
            MergeFootnotes(footnotes, CollectSidenotesColumn(element), sidenotes);
            MergeFootnotes(footnotes, CollectAsideFootnotes(element), sidenotes);

            var footnoteInlineReferences = element
                .QuerySelectorAll(DefuddleConstants.FootnoteInlineReferencesJoined)
                .ToList();
            var supGroups = new Dictionary<IElement, List<(string FootnoteNumber, string RefId)>>();
            var supGroupOrder = new List<IElement>();
            var footnotesByOriginalId = new Dictionary<string, (string Num, FootnoteData Data)>();
            foreach (var (num, data) in footnotes)
            {
                footnotesByOriginalId[data.OriginalId.ToLowerInvariant()] = (
                    num.ToString(CultureInfo.InvariantCulture),
                    data
                );
            }

            foreach (var el in footnoteInlineReferences)
            {
                if (el.Parent is null)
                {
                    continue;
                }

                if (el.Closest("sup") is { } closestSup && _createdRefs.Contains(closestSup))
                {
                    continue;
                }

                if (string.IsNullOrWhiteSpace(el.TextContent))
                {
                    continue;
                }

                // Arxiv — multi-citation groups (e.g. [35, 2, 5]) are handled specially because
                // one element can expand into several refs.
                if (el.Matches("cite.ltx_cite"))
                {
                    var refs = new List<IElement>();
                    foreach (var link in el.QuerySelectorAll("a"))
                    {
                        var href = link.GetAttribute("href");
                        if (string.IsNullOrEmpty(href))
                        {
                            continue;
                        }

                        var match = s_bibRef.Match(LastPathSegment(href));
                        if (!match.Success)
                        {
                            continue;
                        }

                        if (
                            !footnotesByOriginalId.TryGetValue(
                                match.Groups[1].Value.ToLowerInvariant(),
                                out var entry
                            )
                        )
                        {
                            continue;
                        }

                        var refId = MakeRefId(entry.Num, entry.Data.Refs.Count);
                        entry.Data.Refs.Add(refId);
                        refs.Add(CreateFootnoteReference(entry.Num, refId));
                    }

                    if (refs.Count > 0)
                    {
                        var container = FindOuterFootnoteContainer(el);
                        var nodes = new List<INode>();
                        for (var i = 0; i < refs.Count; i++)
                        {
                            if (i > 0)
                            {
                                nodes.Add(el.Owner!.CreateTextNode(" "));
                            }

                            nodes.Add(refs[i]);
                        }

                        container.ReplaceWith(nodes.ToArray());
                    }

                    continue;
                }

                var footnoteId = string.Empty;
                foreach (var (selector, extract) in s_inlineRefExtractors)
                {
                    if (el.Matches(selector))
                    {
                        footnoteId = extract(el);
                        break;
                    }
                }

                if (footnoteId.Length == 0)
                {
                    // Fallback: use the href fragment when no selector matched.
                    var href = el.GetAttribute("href");
                    if (!string.IsNullOrEmpty(href))
                    {
                        footnoteId = (href[0] == '#' ? href.Substring(1) : href).ToLowerInvariant();
                    }
                }

                if (
                    footnoteId.Length > 0
                    && footnotesByOriginalId.TryGetValue(footnoteId.ToLowerInvariant(), out var e)
                )
                {
                    var (footnoteNumber, footnoteData) = e;
                    var container = FindOuterFootnoteContainer(el);
                    var isSup = container.LocalName == "sup";

                    // Dedupe: when an outer sup and its inner anchor both match the same footnote,
                    // keep only the first reference.
                    if (
                        isSup
                        && supGroups.TryGetValue(container, out var existing)
                        && existing.Any(r => r.FootnoteNumber == footnoteNumber)
                    )
                    {
                        continue;
                    }

                    var refId = MakeRefId(footnoteNumber, footnoteData.Refs.Count);
                    footnoteData.Refs.Add(refId);

                    if (isSup)
                    {
                        if (!supGroups.TryGetValue(container, out var group))
                        {
                            group = [];
                            supGroups[container] = group;
                            supGroupOrder.Add(container);
                        }

                        group.Add((footnoteNumber, refId));
                    }
                    else
                    {
                        ReplaceContainerPreservingText(
                            container,
                            CreateFootnoteReference(footnoteNumber, refId)
                        );
                    }
                }
            }

            // Fallback: match remaining unmatched footnotes
            var unmatchedFootnotes = footnotes.Where(kv => kv.Value.Refs.Count == 0).ToList();
            if (unmatchedFootnotes.Count > 0)
            {
                var footnoteIdMap = new Dictionary<string, (string Num, FootnoteData Data)>();
                var footnoteNumMap = new Dictionary<string, (string Num, FootnoteData Data)>();
                foreach (var (num, data) in unmatchedFootnotes)
                {
                    var numText = num.ToString(CultureInfo.InvariantCulture);
                    footnoteIdMap[data.OriginalId] = (numText, data);
                    footnoteNumMap[numText] = (numText, data);
                }

                bool IsInsideFootnotes(IElement el) =>
                    el.Closest("[id^=\"fnref:\"]") is not null
                    || el.Closest("#footnotes") is not null
                    || _pendingRemovals.Any(g => ContainsInclusive(g, el));

                void AssignRef(IElement el, (string Num, FootnoteData Data) entry)
                {
                    var refId = MakeRefId(entry.Num, entry.Data.Refs.Count);
                    entry.Data.Refs.Add(refId);
                    var container = FindOuterFootnoteContainer(el);
                    ReplaceContainerPreservingText(
                        container,
                        CreateFootnoteReference(entry.Num, refId)
                    );
                }

                // Pass 1: Match by fragment link
                foreach (var link in element.QuerySelectorAll("a[href*=\"#\"]").ToList())
                {
                    if (link.Parent is null || IsInsideFootnotes(link))
                    {
                        continue;
                    }

                    var fragment = GetHrefFragment(link);
                    if (fragment.Length == 0)
                    {
                        continue;
                    }

                    if (!footnoteIdMap.TryGetValue(fragment, out var entry))
                    {
                        continue;
                    }

                    var text = (link.TextContent ?? string.Empty).Trim();
                    if (!s_footnoteMarker.IsMatch(text))
                    {
                        continue;
                    }

                    AssignRef(link, entry);
                }

                // Pass 2: Match sup/span elements with numeric text
                var hasUnmatched = footnotes.Values.Any(d => d.Refs.Count == 0);
                if (hasUnmatched)
                {
                    foreach (var el in element.QuerySelectorAll("sup, span.footnote-ref").ToList())
                    {
                        if (
                            el.Parent is null
                            || (el.Id ?? string.Empty).StartsWith(
                                "fnref:",
                                StringComparison.Ordinal
                            )
                            || el.Closest("#footnotes") is not null
                        )
                        {
                            continue;
                        }

                        var match = s_footnoteMarker.Match((el.TextContent ?? string.Empty).Trim());
                        if (!match.Success)
                        {
                            continue;
                        }

                        var key = match.Groups[1].Value;
                        if (
                            !footnoteNumMap.TryGetValue(key, out var entry)
                            && !footnoteIdMap.TryGetValue(key, out entry)
                        )
                        {
                            continue;
                        }

                        if (entry.Data.Refs.Count > 0)
                        {
                            continue;
                        }

                        AssignRef(el, entry);
                    }
                }
            }

            foreach (var container in supGroupOrder)
            {
                var nodes = new List<INode>();
                foreach (var (footnoteNumber, refId) in supGroups[container])
                {
                    nodes.Add(CreateFootnoteReference(footnoteNumber, refId));
                }

                container.ReplaceWith(nodes.ToArray());
            }

            var newList = doc.CreateElement("div");
            newList.Id = "footnotes";
            var orderedList = doc.CreateElement("ol");

            // Spread order: sidenotes first, overridden by footnotes at the same key.
            var allFootnotes = new SortedDictionary<int, FootnoteData>(sidenotes);
            foreach (var (num, data) in footnotes)
            {
                allFootnotes[num] = data;
            }

            CollectLatexmlFootnotes(element, allFootnotes);

            foreach (var (number, data) in allFootnotes)
            {
                orderedList.AppendChild(CreateFootnoteItem(number, data.Content, data.Refs));
            }

            foreach (
                var list in element
                    .QuerySelectorAll(DefuddleConstants.FootnoteListSelectorsJoined)
                    .ToList()
            )
            {
                list.Remove();
            }

            foreach (var el in _pendingRemovals)
            {
                if (el.Parent is not null)
                {
                    el.Remove();
                }
            }

            DefuddleStandardize.RemoveOrphanedDividers(element);

            if (orderedList.Children.Length > 0)
            {
                newList.AppendChild(orderedList);
                element.AppendChild(newList);
            }
        }

        // Lowercase fragment id from an anchor's href (part after the last '#').
        private static string GetHrefFragment(IElement? anchor)
        {
            var href = anchor?.GetAttribute("href") ?? string.Empty;
            var index = href.LastIndexOf('#');
            return (index < 0 ? href : href.Substring(index + 1)).ToLowerInvariant();
        }

        private static string LastPathSegment(string href)
        {
            var index = href.LastIndexOf('/');
            return index < 0 ? href : href.Substring(index + 1);
        }

        // JavaScript's String.prototype.replace with a string pattern replaces the first occurrence only.
        private static string ReplaceFirst(string text, string search, string replacement)
        {
            var index = text.IndexOf(search, StringComparison.Ordinal);
            return index < 0
                ? text
                : text.Substring(0, index) + replacement + text.Substring(index + search.Length);
        }

        // JavaScript's parseInt(text, 10): leading whitespace, an optional sign, then leading digits.
        private static int? ParseInt(string? text)
        {
            if (text is null)
            {
                return null;
            }

            var span = text.TrimStart();
            var i = 0;
            if (i < span.Length && (span[i] == '+' || span[i] == '-'))
            {
                i++;
            }

            var start = i;
            while (i < span.Length && span[i] >= '0' && span[i] <= '9')
            {
                i++;
            }

            if (i == start)
            {
                return null;
            }

            return int.TryParse(
                span.Substring(0, i),
                NumberStyles.AllowLeadingSign,
                CultureInfo.InvariantCulture,
                out var value
            )
                ? value
                : null;
        }

        // A canonical positive integer (no sign, no leading zeros): parseInt(text) >= 1 && String(num) === text.
        private static int? ParseCanonicalNumber(string text) =>
            s_canonicalNumber.IsMatch(text)
            && int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out var value)
                ? value
                : null;

        private static bool ContainsInclusive(INode container, INode node) =>
            ReferenceEquals(container, node) || container.Contains(node);

        private static bool IsText(INode? node) => node is { NodeType: NodeType.Text };

        private static string MakeRefId(string footnoteNumber, int refsLength) =>
            refsLength > 0 ? $"fnref:{footnoteNumber}-{refsLength + 1}" : $"fnref:{footnoteNumber}";

        private static int NextFootnoteNumber(
            params SortedDictionary<int, FootnoteData>[] collections
        ) =>
            Math.Max(
                0,
                collections.SelectMany(collection => collection.Keys).DefaultIfEmpty(0).Max()
            ) + 1;

        // Each collector numbers from 1, so a footnote whose number is taken moves to the end. One already collected under
        // the same id is a duplicate.
        private static void MergeFootnotes(
            SortedDictionary<int, FootnoteData> target,
            SortedDictionary<int, FootnoteData> source,
            SortedDictionary<int, FootnoteData> reserved
        )
        {
            var ids = new HashSet<string>(
                target.Values.Select(data => data.OriginalId.ToLowerInvariant())
            );
            foreach (var (num, data) in source)
            {
                var id = data.OriginalId.ToLowerInvariant();
                if (ids.Contains(id))
                {
                    continue;
                }

                var n = num;
                if (target.ContainsKey(n) || reserved.ContainsKey(n))
                {
                    n = NextFootnoteNumber(target, reserved);
                }

                target[n] = data;
                ids.Add(id);
            }
        }

        // LaTeXML (arXiv) keeps each footnote body in a hidden span.ltx_note_outer next to its marker. Replace each note
        // with a reference to its body.
        private void CollectLatexmlFootnotes(
            IElement element,
            SortedDictionary<int, FootnoteData> footnotes
        )
        {
            var footnoteCount = NextFootnoteNumber(footnotes);

            // LaTeXML gives each repeated \footnotemark its own id, so match repeats by mark and text
            var seen = new Dictionary<string, int>(StringComparer.Ordinal);
            foreach (
                var note in element.QuerySelectorAll("span.ltx_note.ltx_role_footnote").ToList()
            )
            {
                if (note.QuerySelector(".ltx_note_content")?.Clone(true) is not IElement content)
                {
                    continue;
                }

                foreach (
                    var label in content.QuerySelectorAll(".ltx_note_mark, .ltx_tag_note").ToList()
                )
                {
                    label.Remove();
                }

                TrimLeadingWhitespace(content);

                var mark = note.QuerySelector(".ltx_note_mark")?.TextContent.TrimJs()
                    ?? string.Empty;
                var key = $"{mark}\n{content.TextContent.TrimJs()}";
                if (seen.TryGetValue(key, out var existing))
                {
                    var existingNumber = existing.ToString(CultureInfo.InvariantCulture);
                    var refId = MakeRefId(existingNumber, footnotes[existing].Refs.Count);
                    footnotes[existing].Refs.Add(refId);
                    note.ReplaceWith(CreateFootnoteReference(existingNumber, refId));
                    continue;
                }

                seen[key] = footnoteCount;
                var number = footnoteCount.ToString(CultureInfo.InvariantCulture);
                var data = new FootnoteData(content, note.Id ?? string.Empty);
                data.Refs.Add($"fnref:{number}");
                footnotes[footnoteCount] = data;
                note.ReplaceWith(CreateFootnoteReference(number, $"fnref:{number}"));
                footnoteCount++;
            }
        }

        // Moves the children of source into target, replacing the target's children.
        private static void TransferContent(INode source, INode target)
        {
            while (target.FirstChild is not null)
            {
                target.RemoveChild(target.FirstChild);
            }

            while (source.FirstChild is not null)
            {
                target.AppendChild(source.FirstChild);
            }
        }

        private static void TrimLeadingWhitespace(INode parent)
        {
            if (parent.FirstChild is IText first)
            {
                first.Data = s_leadingWhitespace.Replace(first.Data, string.Empty);
            }
        }

        private static bool IsBoldWrappedSup(IElement el)
        {
            var tag = el.LocalName;
            return (tag == "b" || tag == "strong")
                && ReferenceEquals(el.FirstChild, el.FirstElementChild)
                && el.FirstElementChild?.LocalName == "sup";
        }

        private static bool IsBackrefLink(IElement el)
        {
            if (el.LocalName != "a")
            {
                return false;
            }

            var text = s_variationSelectors.Replace(
                (el.TextContent ?? string.Empty).Trim(),
                string.Empty
            );
            if (s_backrefSymbols.IsMatch(text) || el.ClassList.Contains("footnote-backref"))
            {
                return true;
            }

            // MediaWiki multi-ref backrefs: <a href="#cite_ref-...">3.0</a>
            var href = el.GetAttribute("href") ?? string.Empty;
            return s_citeRef.IsMatch(href);
        }

        private static void RemoveBackrefs(IElement el)
        {
            foreach (var a in el.QuerySelectorAll("a").ToList())
            {
                if (IsBackrefLink(a))
                {
                    // Remove the wrapping <sup> if it only contained this link
                    var parent = a.ParentElement;
                    if (parent?.LocalName == "sup" && parent.Children.Length == 1)
                    {
                        parent.Remove();
                    }
                    else
                    {
                        a.Remove();
                    }
                }
            }

            // Trim leading backref text nodes (e.g. bare "^" before numbered multi-ref links)
            while (el.FirstChild is IText first)
            {
                var text = first.Data;
                if (text.Length > 0 && s_backrefLeadingText.IsMatch(text) && text.Contains("^"))
                {
                    first.Remove();
                }
                else
                {
                    break;
                }
            }

            // Trim whitespace left where the backref was. Punctuation is kept — a lone "."
            // before the backref ends the footnote's last sentence, it isn't residue.
            while (el.LastChild is IText last)
            {
                if (s_whitespaceOnly.IsMatch(last.Data))
                {
                    last.Remove();
                }
                else
                {
                    break;
                }
            }
        }

        private static string GetChildAnchorId(IElement el)
        {
            var anchor = el.QuerySelector("a[id], a[name]");
            if (anchor is null)
            {
                return string.Empty;
            }

            var id = anchor.Id;
            if (string.IsNullOrEmpty(id))
            {
                id = anchor.GetAttribute("name") ?? string.Empty;
            }

            return id.ToLowerInvariant();
        }

        private static IElement? ChildElementAt(IElement parent, Func<IElement, bool> predicate) =>
            parent.Children.FirstOrDefault(predicate);

        // Extract the footnote id and content element from a generic <li>/<div role=listitem>.
        // Handles Science .citations, Arxiv bib.bib*, fn:*, fn*, Nature data-counter, MediaWiki cite_note.
        private static (string Id, IElement? Content) ExtractListItemIdAndContent(IElement li)
        {
            var citationsDiv = li.QuerySelector(".citations");
            if (
                !string.IsNullOrEmpty(citationsDiv?.Id)
                && citationsDiv!.Id.ToLowerInvariant().StartsWith("r", StringComparison.Ordinal)
            )
            {
                return (
                    citationsDiv.Id.ToLowerInvariant(),
                    citationsDiv.QuerySelector(".citation-content")
                );
            }

            var rawId = (li.Id ?? string.Empty).ToLowerInvariant();

            // Order matters: `fn:` must precede `fn`, else `fn:3` would strip to `:3`.
            foreach (var prefix in new[] { "bib.bib", "fn:", "fn" })
            {
                if (rawId.StartsWith(prefix, StringComparison.Ordinal))
                {
                    return (rawId.Substring(prefix.Length), li);
                }
            }

            if (li.HasAttribute("data-counter"))
            {
                var counter = li.GetAttribute("data-counter") ?? string.Empty;
                if (counter.EndsWith(".", StringComparison.Ordinal))
                {
                    counter = counter.Substring(0, counter.Length - 1);
                }

                return (counter.ToLowerInvariant(), li);
            }

            var match = s_citeNoteOnly.Match(LastPathSegment(rawId));
            return (match.Success ? match.Groups[1].Value : rawId, li);
        }

        private static List<(IElement El, string Id)> FindMatchingFootnoteElements(
            IElement container,
            HashSet<string> fragmentSet
        )
        {
            var results = new List<(IElement El, string Id)>();
            var seen = new HashSet<string>();
            foreach (var el in container.QuerySelectorAll("li, p, div"))
            {
                var id = string.Empty;
                var elId = el.Id ?? string.Empty;
                if (elId.Length > 0 && fragmentSet.Contains(elId.ToLowerInvariant()))
                {
                    id = elId.ToLowerInvariant();
                }
                else if (elId.Length == 0)
                {
                    var anchorId = GetChildAnchorId(el);
                    if (anchorId.Length > 0 && fragmentSet.Contains(anchorId))
                    {
                        id = anchorId;
                    }
                }

                if (id.Length > 0 && seen.Add(id))
                {
                    results.Add((el, id));
                }
            }

            return results;
        }

        private static void ReplaceContainerPreservingText(IElement container, IElement footnoteRef)
        {
            var directText = string.Empty;
            var hasChildElements = false;
            foreach (var node in container.ChildNodes)
            {
                if (node is IText text)
                {
                    directText += text.Data;
                }
                else if (node is IElement)
                {
                    hasChildElements = true;
                }
            }

            directText = directText.Trim();
            if (directText.Length > 0 && hasChildElements)
            {
                container.ReplaceWith(container.Owner!.CreateTextNode(directText), footnoteRef);
            }
            else
            {
                container.ReplaceWith(footnoteRef);
            }
        }

        private static IElement FindOuterFootnoteContainer(IElement el)
        {
            var current = el;
            var parent = el.ParentElement;
            while (parent is not null)
            {
                var tag = parent.LocalName;
                if (tag != "span" && tag != "sup")
                {
                    break;
                }

                // Don't walk into spans that contain substantial non-footnote content
                if (tag == "span")
                {
                    var hasNonFootnoteContent = false;
                    foreach (var child in parent.ChildNodes)
                    {
                        if (ReferenceEquals(child, current))
                        {
                            continue;
                        }

                        if (child is IText text && !string.IsNullOrWhiteSpace(text.Data))
                        {
                            hasNonFootnoteContent = true;
                            break;
                        }

                        if (child is IElement childEl && childEl.LocalName != "sup")
                        {
                            hasNonFootnoteContent = true;
                            break;
                        }
                    }

                    if (hasNonFootnoteContent)
                    {
                        break;
                    }
                }

                current = parent;
                parent = parent.ParentElement;
            }

            return current;
        }

        // Several definitions packed into one block and separated by <br>.
        // Child nodes grouped into runs delimited by <br>. Consecutive breaks yield no
        // empty runs, so <br><br> reads as a single separator.
        private static List<List<INode>> SplitOnBreaks(IElement block)
        {
            var segments = new List<List<INode>>();
            var current = new List<INode>();
            foreach (var node in block.ChildNodes.ToList())
            {
                if (node is IElement { LocalName: "br" })
                {
                    if (current.Count > 0)
                    {
                        segments.Add(current);
                    }

                    current = [];
                }
                else
                {
                    current.Add(node);
                }
            }

            if (current.Count > 0)
            {
                segments.Add(current);
            }

            return segments;
        }

        // The anchor a segment opens with, ignoring leading whitespace. Returns null if
        // the segment starts with text or any other element.
        private static IElement? LeadingAnchor(List<INode> nodes)
        {
            foreach (var node in nodes)
            {
                if (node is IText text)
                {
                    if (!string.IsNullOrWhiteSpace(text.Data))
                    {
                        return null;
                    }

                    continue;
                }

                if (node is not IElement el)
                {
                    continue;
                }

                if (el.LocalName != "a")
                {
                    return null;
                }

                return el.HasAttribute("name") || !string.IsNullOrEmpty(el.Id) ? el : null;
            }

            return null;
        }

        private static IElement StripMarkerAndWrap(IElement el)
        {
            var contentDiv = el.Owner!.CreateElement("div");
            var clone = (IElement)el.Clone(true);
            var marker = clone.FirstElementChild;
            if (marker is not null)
            {
                if (IsBoldWrappedSup(marker))
                {
                    marker.FirstElementChild!.Remove();
                    TrimLeadingWhitespace(marker);
                }
                else
                {
                    marker.Remove();
                    TrimLeadingWhitespace(clone);
                }
            }

            contentDiv.AppendChild(clone);
            return contentDiv;
        }

        private static int? ParseFootnoteNum(IElement el)
        {
            // Marker must be the very first child (no preceding text node)
            if (el.FirstChild is null)
            {
                return null;
            }

            var first = el.FirstElementChild;
            if (first is null || !ReferenceEquals(first, el.FirstChild))
            {
                return null;
            }

            var tag = first.LocalName;
            if (IsBoldWrappedSup(first))
            {
                first = first.FirstElementChild!;
                tag = "sup";
            }

            if (tag != "sup" && tag != "strong")
            {
                return null;
            }

            return ParseCanonicalNumber((first.TextContent ?? string.Empty).Trim());
        }

        private static bool CrossValidate(IElement element, List<(int Num, IElement El)> paragraphs)
        {
            var numberedNums = new HashSet<int>(paragraphs.Select(p => p.Num));
            var matchedNums = new HashSet<int>();
            foreach (var sup in element.QuerySelectorAll("sup"))
            {
                if (paragraphs.Any(fn => fn.El.Contains(sup)))
                {
                    continue;
                }

                if (sup.QuerySelector("a") is not null)
                {
                    continue; // already standardized or linked
                }

                var text = (sup.TextContent ?? string.Empty).Trim();
                var n = ParseCanonicalNumber(text);
                if (n is not null && numberedNums.Contains(n.Value))
                {
                    matchedNums.Add(n.Value);
                }
            }

            return matchedNums.Count >= 2;
        }

        private static (
            List<(int Num, IElement El)> Paragraphs,
            List<IElement> ToRemove
        )? FindLooseFootnoteParagraphs(IElement element)
        {
            // Use parent of last <p> as scan container for nested layouts (e.g. Next.js)
            var allPs = element.QuerySelectorAll("p").ToList();
            var container =
                allPs.Count > 0 ? allPs[allPs.Count - 1].ParentElement ?? element : element;
            var children = container.Children.ToList();

            // Strategy 1: forward-scan after the last <hr>
            for (var i = children.Count - 1; i >= 0; i--)
            {
                if (children[i].LocalName != "hr")
                {
                    continue;
                }

                var paragraphs = new List<(int Num, IElement El)>();
                for (var j = i + 1; j < children.Count; j++)
                {
                    var num = ParseFootnoteNum(children[j]);
                    if (num is not null)
                    {
                        paragraphs.Add((num.Value, children[j]));
                    }
                }

                if (paragraphs.Count >= 2 && CrossValidate(element, paragraphs))
                {
                    return (paragraphs, children.Skip(i).ToList());
                }

                break; // only check the last <hr>
            }

            // Strategy 2: backward-scan for trailing numbered paragraphs
            var trailingNumbered = new List<(int Num, IElement El)>();
            var firstFootnoteIdx = -1;
            for (var i = children.Count - 1; i >= 0; i--)
            {
                var child = children[i];
                var tag = child.LocalName;
                if (tag == "p")
                {
                    var num = ParseFootnoteNum(child);
                    if (num is not null)
                    {
                        trailingNumbered.Insert(0, (num.Value, child));
                        firstFootnoteIdx = i;
                        continue;
                    }

                    break; // non-numbered paragraph — stop
                }

                if (tag == "ul" || tag == "ol" || tag == "blockquote")
                {
                    continue;
                }

                break; // any other element (heading, div, ...) — stop
            }

            if (trailingNumbered.Count >= 2 && CrossValidate(element, trailingNumbered))
            {
                var toRemove = children.Skip(firstFootnoteIdx).ToList();
                var prev = DefuddleDom.PreviousElementSibling(trailingNumbered[0].El);
                if (prev is not null)
                {
                    var prevTag = prev.LocalName;
                    if (
                        s_heading.IsMatch(prevTag)
                        && FootnoteSectionRe.IsMatch((prev.TextContent ?? string.Empty).Trim())
                    )
                    {
                        toRemove.Insert(0, prev);
                    }
                }

                return (trailingNumbered, toRemove);
            }

            // Strategy 3: catches footnotes followed by non-footnote trailing content,
            // or footnotes in a different container than the last <p>
            var halfParaIdx = allPs.Count / 2;
            var scattered = new List<(int Num, IElement El)>();
            for (var i = halfParaIdx; i < allPs.Count; i++)
            {
                var num = ParseFootnoteNum(allPs[i]);
                if (num is not null)
                {
                    scattered.Add((num.Value, allPs[i]));
                }
            }

            if (scattered.Count >= 2 && CrossValidate(element, scattered))
            {
                return (scattered, scattered.Select(p => p.El).ToList());
            }

            return null;
        }

        private IElement CreateFootnoteReference(string footnoteNumber, string refId)
        {
            var sup = doc.CreateElement("sup");
            _createdRefs.Add(sup);
            sup.Id = refId;
            var link = doc.CreateElement("a");
            link.SetAttribute("href", $"#fn:{footnoteNumber}");
            link.TextContent = footnoteNumber;
            sup.AppendChild(link);
            return sup;
        }

        private IElement CreateFootnoteItem(int footnoteNumber, IElement content, List<string> refs)
        {
            var itemDoc = content.Owner ?? doc;
            var newItem = itemDoc.CreateElement("li");
            newItem.ClassName = "footnote";
            newItem.Id = $"fn:{footnoteNumber.ToString(CultureInfo.InvariantCulture)}";

            var children = content.Children.ToList();
            var hasParagraphs = children.Any(c => c.LocalName == "p");
            var hasBlockChildren = children.Any(c =>
                DefuddleConstants.BlockLevelElements.Contains(c.LocalName)
            );

            if (!hasParagraphs && !hasBlockChildren)
            {
                // Wrap inline content in a paragraph
                var paragraph = itemDoc.CreateElement("p");
                TransferContent(content, paragraph);
                RemoveBackrefs(paragraph);
                newItem.AppendChild(paragraph);
            }
            else if (!hasParagraphs && hasBlockChildren)
            {
                // Append block children directly to avoid invalid <p><div> nesting
                foreach (var child in children)
                {
                    if (IsBackrefLink(child))
                    {
                        continue;
                    }

                    var clone = (IElement)child.Clone(true);
                    RemoveBackrefs(clone);
                    newItem.AppendChild(clone);
                }
            }
            else
            {
                foreach (var child in children)
                {
                    if (IsBackrefLink(child))
                    {
                        continue;
                    }

                    if (child.LocalName == "p")
                    {
                        if (
                            string.IsNullOrWhiteSpace(child.TextContent)
                            && child.QuerySelector("img, br") is null
                        )
                        {
                            continue;
                        }

                        var newP = itemDoc.CreateElement("p");
                        TransferContent(child, newP);
                        RemoveBackrefs(newP);
                        newItem.AppendChild(newP);
                    }
                    else
                    {
                        var clone = (IElement)child.Clone(true);
                        RemoveBackrefs(clone);
                        newItem.AppendChild(clone);
                    }
                }
            }

            var lastParagraph = newItem.QuerySelector("p:last-of-type") ?? newItem;
            for (var index = 0; index < refs.Count; index++)
            {
                var backlink = itemDoc.CreateElement("a");
                backlink.SetAttribute("href", $"#{refs[index]}");
                backlink.SetAttribute("title", "return to article");
                backlink.ClassName = "footnote-backref";
                backlink.TextContent = "↩";
                if (index < refs.Count - 1)
                {
                    backlink.TextContent += " ";
                }

                lastParagraph.AppendChild(backlink);
            }

            return newItem;
        }

        // Record a footnote if id is non-empty and unseen. Without explicitNum, assigns
        // the next sequential slot. With explicitNum, uses that key and advances state.Count
        // past it so later sequential adds don't collide.
        private static bool AddFootnote(
            CollectState state,
            string id,
            IElement content,
            int? explicitNum = null
        )
        {
            if (id.Length == 0 || state.ProcessedIds.Contains(id))
            {
                return false;
            }

            var key = explicitNum ?? state.Count;
            state.Footnotes[key] = new FootnoteData(content, id);
            state.ProcessedIds.Add(id);
            if (explicitNum is null)
            {
                state.Count++;
            }
            else if (explicitNum.Value >= state.Count)
            {
                state.Count = explicitNum.Value + 1;
            }

            return true;
        }

        private SortedDictionary<int, FootnoteData> CollectFootnotes(IElement element)
        {
            var state = new CollectState();
            var footnoteLists = element
                .QuerySelectorAll(DefuddleConstants.FootnoteListSelectorsJoined)
                .ToList();
            foreach (var list in footnoteLists)
            {
                // Wikidot uses div.footnotes-footer containing div.footnote-footer children
                if (list.Matches("div.footnotes-footer"))
                {
                    foreach (var div in list.QuerySelectorAll("div.footnote-footer").ToList())
                    {
                        var match = s_footnoteDivId.Match(div.Id ?? string.Empty);
                        if (!match.Success)
                        {
                            continue;
                        }

                        var id = match.Groups[1].Value;
                        if (state.ProcessedIds.Contains(id))
                        {
                            continue;
                        }

                        // Clone to avoid modifying the original DOM
                        var clone = (IElement)div.Clone(true);
                        clone.QuerySelector("a")?.Remove();
                        var text = s_leadingDot.Replace(clone.InnerHtml, string.Empty);
                        var contentDiv = element.Owner!.CreateElement("div");
                        contentDiv.InnerHtml = text.Trim();
                        AddFootnote(state, id, contentDiv);
                    }

                    continue;
                }

                // pulldown-cmark / mdBook / zola: standalone div.footnote-definition.
                // Skip if wrapped in div.footnote-definitions (handled by the next branch).
                if (
                    list.Matches("div.footnote-definition")
                    && list.ParentElement?.Matches("div.footnote-definitions") != true
                )
                {
                    var id = (list.Id ?? string.Empty).ToLowerInvariant();
                    var clone = (IElement)list.Clone(true);
                    clone.QuerySelector("sup.footnote-definition-label")?.Remove();
                    AddFootnote(state, id, clone);
                    continue;
                }

                // Hugo/org-mode: div.footnote-definitions containing div.footnote-definition children
                // Each child: <sup id="footnote-N"><a href="#footnote-reference-N">N</a></sup>
                //              <div class="footnote-body"><p>content</p></div>
                if (list.Matches("div.footnote-definitions"))
                {
                    foreach (var def in list.QuerySelectorAll("div.footnote-definition").ToList())
                    {
                        var supEl = def.QuerySelector("sup[id]");
                        var body = def.QuerySelector(".footnote-body");
                        if (supEl is null || body is null)
                        {
                            continue;
                        }

                        AddFootnote(
                            state,
                            (supEl.Id ?? string.Empty).ToLowerInvariant(),
                            (IElement)body.Clone(true)
                        );
                    }

                    var parent = list.ParentElement;
                    if (
                        parent is not null
                        && parent != element
                        && parent.ClassList.Contains("footnotes")
                    )
                    {
                        _pendingRemovals.Add(parent);
                    }

                    continue;
                }

                // Easy Footnotes WP plugin: li items have no id, id is on a child span
                if (list.Matches("ol.easy-footnotes-wrapper"))
                {
                    foreach (var li in list.QuerySelectorAll("li.easy-footnote-single").ToList())
                    {
                        var idSpan = li.QuerySelector("span[id^=\"easy-footnote-bottom-\"]");
                        if (idSpan is null)
                        {
                            continue;
                        }

                        var clone = (IElement)li.Clone(true);
                        clone.QuerySelector("span[id^=\"easy-footnote-bottom-\"]")?.Remove();
                        clone.QuerySelector("a.easy-footnote-to-top")?.Remove();
                        AddFootnote(state, (idSpan.Id ?? string.Empty).ToLowerInvariant(), clone);
                    }

                    // Track empty anchor spans left in the body by the plugin for later removal
                    foreach (
                        var span in element.QuerySelectorAll("span.easy-footnote-margin-adjust")
                    )
                    {
                        _pendingRemovals.Add(span);
                    }

                    continue;
                }

                // GNU Texinfo / makeinfo: <div class="footnotes-segment"> with a heading per
                // footnote — <h5 class="footnote-body-heading"><a id="FOOTn" href="#DOCFn">(n)</a></h5>
                // followed by the body <p>. Inline markers (<a class="footnote" id="DOCFn"
                // href="#FOOTn">) reference the heading anchor id, so register under that id.
                if (list.Matches("div.footnotes-segment"))
                {
                    foreach (
                        var heading in list.QuerySelectorAll("h5.footnote-body-heading").ToList()
                    )
                    {
                        var id = (
                            heading.QuerySelector("a[id]")?.Id ?? string.Empty
                        ).ToLowerInvariant();
                        if (id.Length == 0)
                        {
                            continue;
                        }

                        var contentDiv = element.Owner!.CreateElement("div");
                        var sibling = DefuddleDom.NextElementSibling(heading);
                        while (
                            sibling is not null
                            && !(
                                sibling.LocalName == "h5"
                                && sibling.ClassList.Contains("footnote-body-heading")
                            )
                        )
                        {
                            if (
                                !string.IsNullOrWhiteSpace(sibling.TextContent)
                                || sibling.QuerySelector("img, br") is not null
                            )
                            {
                                contentDiv.AppendChild(sibling.Clone(true));
                            }

                            sibling = DefuddleDom.NextElementSibling(sibling);
                        }

                        AddFootnote(state, id, contentDiv);
                    }

                    _pendingRemovals.Add(list);
                    continue;
                }

                // Substack has individual footnote divs with no parent
                if (list.Matches("div.footnote[data-component-name=\"FootnoteToDOM\"]"))
                {
                    var anchor = list.QuerySelector("a.footnote-number");
                    var content = list.QuerySelector(".footnote-content");
                    if (anchor is not null && content is not null)
                    {
                        AddFootnote(
                            state,
                            ReplaceFirst(anchor.Id ?? string.Empty, "footnote-", string.Empty)
                                .ToLowerInvariant(),
                            content
                        );
                    }

                    continue;
                }

                foreach (var li in list.QuerySelectorAll("li, div[role=\"listitem\"]").ToList())
                {
                    var (id, content) = ExtractListItemIdAndContent(li);
                    AddFootnote(state, id, content ?? li);
                }
            }

            Action<IElement, CollectState>[] fallbacks =
            [
                TryDataTypeFootnotes,
                TryGenericIdDetection,
                TryWordExport,
                TryGoogleDocs,
                TryLabeledSection,
                TryLooseFootnotes,
                TryClassFootnote,
                TryBrSeparatedFootnotes,
            ];

            foreach (var fallback in fallbacks)
            {
                if (state.Count > 1)
                {
                    break;
                }

                fallback(element, state);
            }

            return state.Footnotes;
        }

        // O'Reilly / HTMLBook: footnote definitions are <p data-type="footnote" id="chNNfnK">,
        // each opening with a <sup><a href="#…-marker">K</a></sup> backlink. The body text
        // (including the inline <a data-type="noteref"> markers) is otherwise indistinguishable
        // from definitions to TryGenericIdDetection, which would mis-collect surrounding
        // paragraphs as footnote content (#296), so handle this explicit markup first.
        private void TryDataTypeFootnotes(IElement element, CollectState state)
        {
            foreach (var def in element.QuerySelectorAll("p[data-type=\"footnote\"][id]").ToList())
            {
                var id = (def.Id ?? string.Empty).ToLowerInvariant();
                if (id.Length == 0)
                {
                    continue;
                }

                var contentDiv = element.Owner!.CreateElement("div");
                var clone = (IElement)def.Clone(true);

                // Strip the leading backlink marker (<sup><a href="#…-marker">K</a></sup>).
                var marker = clone.FirstElementChild;
                if (
                    marker is not null
                    && marker.LocalName == "sup"
                    && marker.QuerySelector("a[href*=\"#\"]") is not null
                )
                {
                    marker.Remove();
                    TrimLeadingWhitespace(clone);
                }

                contentDiv.AppendChild(clone);
                AddFootnote(state, id, contentDiv);
                _pendingRemovals.Add(def);
            }
        }

        // Generic fallback: detect footnotes by numeric anchor text referencing an in-container id.
        private void TryGenericIdDetection(IElement element, CollectState state)
        {
            var candidateRefs = new Dictionary<string, List<IElement>>();
            foreach (var a in element.QuerySelectorAll("a[href*=\"#\"]"))
            {
                var fragment = GetHrefFragment(a);
                if (fragment.Length == 0)
                {
                    continue;
                }

                var text = (a.TextContent ?? string.Empty).Trim();
                if (!s_footnoteMarker.IsMatch(text))
                {
                    continue;
                }

                if (!candidateRefs.TryGetValue(fragment, out var anchors))
                {
                    anchors = [];
                    candidateRefs[fragment] = anchors;
                }

                anchors.Add(a);
            }

            if (candidateRefs.Count < 2)
            {
                return;
            }

            var fragmentSet = new HashSet<string>(candidateRefs.Keys);
            var containers = element.QuerySelectorAll("div, section, aside, footer, ol, ul");
            IElement? bestContainer = null;
            var bestMatchCount = 0;
            foreach (var container in containers)
            {
                if (container == element)
                {
                    continue;
                }

                var matchCount = FindMatchingFootnoteElements(container, fragmentSet).Count;
                if (matchCount >= 2 && matchCount >= bestMatchCount)
                {
                    bestMatchCount = matchCount;
                    bestContainer = container;
                }
            }

            if (bestContainer is null)
            {
                return;
            }

            // Validate: require >=75% of external candidate refs (anchors outside the container,
            // i.e. not back-links) to point to footnote elements in this container.
            // This prevents equation/theorem cross-references in the body from being
            // mis-classified as footnotes when only a subset link to any one container.
            var orderedElements = FindMatchingFootnoteElements(bestContainer, fragmentSet);
            var footnoteFragments = new HashSet<string>(orderedElements.Select(o => o.Id));
            var externalTotal = 0;
            var externalMatch = 0;
            foreach (var (frag, anchors) in candidateRefs)
            {
                if (anchors.Any(a => bestContainer.Contains(a)))
                {
                    continue; // back-link
                }

                externalTotal++;
                if (footnoteFragments.Contains(frag))
                {
                    externalMatch++;
                }
            }

            var validated = externalMatch >= Math.Max(2, (int)Math.Ceiling(externalTotal * 0.75));

            foreach (var (el, id) in orderedElements)
            {
                if (state.ProcessedIds.Contains(id))
                {
                    continue;
                }

                var contentDiv = element.Owner!.CreateElement("div");
                var clone = (IElement)el.Clone(true);

                // Remove empty or numeric ID anchors.
                // Compare IDs directly to handle quotes and backslashes.
                var idAnchor = clone
                    .QuerySelectorAll("a[id]")
                    .FirstOrDefault(a => a.GetAttribute("id") == id);
                if (
                    idAnchor is not null
                    && (
                        string.IsNullOrWhiteSpace(idAnchor.TextContent)
                        || s_numericAnchorText.IsMatch(idAnchor.TextContent.Trim())
                    )
                )
                {
                    idAnchor.Remove();
                }

                // Remove named anchor footnote marker (e.g. Gutenberg)
                var namedAnchor = clone.QuerySelector("a[name]");
                if (
                    namedAnchor is not null
                    && namedAnchor.GetAttribute("name")?.ToLowerInvariant() == id
                )
                {
                    namedAnchor.Remove();
                }

                if (clone.FirstChild is IText firstText)
                {
                    firstText.Data = s_leadingWhitespace.Replace(
                        s_leadingNumber.Replace(firstText.Data, string.Empty),
                        string.Empty
                    );
                }

                if (clone.Matches("li"))
                {
                    TransferContent(clone, contentDiv);
                }
                else
                {
                    contentDiv.AppendChild(clone);
                }

                var sibling = DefuddleDom.NextElementSibling(el);
                while (sibling is not null && string.IsNullOrEmpty(sibling.Id))
                {
                    var sibAnchorId = GetChildAnchorId(sibling);
                    if (sibAnchorId.Length > 0 && fragmentSet.Contains(sibAnchorId))
                    {
                        break;
                    }

                    contentDiv.AppendChild(sibling.Clone(true));
                    sibling = DefuddleDom.NextElementSibling(sibling);
                }

                AddFootnote(state, id, contentDiv);
            }

            if (validated)
            {
                _pendingRemovals.Add(bestContainer);
            }
        }

        // Microsoft Word HTML export: body refs use href="#_ftn[N]",
        // footnote list items contain back-links href="..#_ftnref[N]" (no IDs on elements).
        private void TryWordExport(IElement element, CollectState state)
        {
            var wordBackrefs = element.QuerySelectorAll("a[href*=\"#_ftnref\"]").ToList();
            if (wordBackrefs.Count < 2)
            {
                return;
            }

            var pairs = new List<(int Num, IElement Anchor)>();
            foreach (var anchor in wordBackrefs)
            {
                var match = s_wordRef.Match(GetHrefFragment(anchor));
                if (
                    match.Success
                    && int.TryParse(
                        match.Groups[1].Value,
                        NumberStyles.None,
                        CultureInfo.InvariantCulture,
                        out var n
                    )
                )
                {
                    pairs.Add((n, anchor));
                }
            }

            foreach (var (num, anchor) in pairs.OrderBy(p => p.Num))
            {
                var originalId = $"_ftn{num.ToString(CultureInfo.InvariantCulture)}";
                if (state.ProcessedIds.Contains(originalId))
                {
                    continue;
                }

                var container = anchor.ParentElement;
                while (container is not null && container != element)
                {
                    var tag = container.LocalName;
                    if (tag == "p" || tag == "div" || tag == "li")
                    {
                        break;
                    }

                    container = container.ParentElement;
                }

                if (container is null || container == element)
                {
                    continue;
                }

                var clone = (IElement)container.Clone(true);
                var backrefAnchor = clone.QuerySelector("a[href*=\"_ftnref\"]");
                if (backrefAnchor is not null)
                {
                    var wrapSup = backrefAnchor.Closest("sup");
                    if (wrapSup is not null)
                    {
                        wrapSup.Remove();
                    }
                    else
                    {
                        backrefAnchor.Remove();
                    }
                }

                var contentDiv = element.Owner!.CreateElement("div");
                contentDiv.AppendChild(clone);
                AddFootnote(state, originalId, contentDiv, num);
                _pendingRemovals.Add(container);
            }
        }

        // Google Docs/Sites: p[id^="ftnt"] with back-link a[href*="#ftnt_ref"]
        private void TryGoogleDocs(IElement element, CollectState state)
        {
            var gdocPairs = new List<(int Num, IElement El)>();
            foreach (var p in element.QuerySelectorAll("p[id^=\"ftnt\"]"))
            {
                var match = s_gdocId.Match(p.Id ?? string.Empty);
                if (
                    match.Success
                    && int.TryParse(
                        match.Groups[1].Value,
                        NumberStyles.None,
                        CultureInfo.InvariantCulture,
                        out var n
                    )
                )
                {
                    gdocPairs.Add((n, p));
                }
            }

            if (gdocPairs.Count < 2)
            {
                return;
            }

            gdocPairs = gdocPairs.OrderBy(p => p.Num).ToList();
            foreach (var (num, el) in gdocPairs)
            {
                var originalId = $"ftnt{num.ToString(CultureInfo.InvariantCulture)}";
                if (state.ProcessedIds.Contains(originalId))
                {
                    continue;
                }

                var clone = (IElement)el.Clone(true);
                clone.QuerySelector("a[href*=\"#ftnt_ref\"]")?.Remove();
                var contentDiv = element.Owner!.CreateElement("div");
                contentDiv.AppendChild(clone);
                AddFootnote(state, originalId, contentDiv, num);

                // Remove the paragraph and its wrapper div
                _pendingRemovals.Add(el);
                var parent = el.ParentElement;
                if (
                    parent is not null
                    && parent != element
                    && parent.LocalName == "div"
                    && parent.Children.Length == 1
                )
                {
                    _pendingRemovals.Add(parent);
                }
            }

            // Remove "Footnotes" heading preceding the first footnote
            var firstEl = gdocPairs[0].El;
            var firstParent = firstEl.ParentElement;
            var scanFrom =
                firstParent is not null && firstParent != element && firstParent.LocalName == "div"
                    ? firstParent
                    : firstEl;
            var prev = DefuddleDom.PreviousElementSibling(scanFrom);
            if (
                prev is not null
                && s_heading.IsMatch(prev.LocalName)
                && FootnoteSectionRe.IsMatch((prev.TextContent ?? string.Empty).Trim())
            )
            {
                _pendingRemovals.Add(prev);
            }
        }

        // Loose footnotes: trailing numbered paragraphs cross-referenced with inline <sup>N</sup> refs,
        // or a direct-child container whose child <p>s are all numbered paragraphs.
        private void TryLooseFootnotes(IElement element, CollectState state)
        {
            var numbered = FindLooseFootnoteParagraphs(element);
            if (numbered is null)
            {
                return;
            }

            var (paragraphs, toRemove) = numbered.Value;
            var toRemoveSet = new HashSet<IElement>(toRemove);
            for (var i = 0; i < paragraphs.Count; i++)
            {
                var (num, defPara) = paragraphs[i];
                var nextDef = i + 1 < paragraphs.Count ? paragraphs[i + 1].El : null;
                var contentDiv = StripMarkerAndWrap(defPara);
                var sibling = DefuddleDom.NextElementSibling(defPara);
                while (sibling is not null && sibling != nextDef && toRemoveSet.Contains(sibling))
                {
                    contentDiv.AppendChild(sibling.Clone(true));
                    sibling = DefuddleDom.NextElementSibling(sibling);
                }

                AddFootnote(state, num.ToString(CultureInfo.InvariantCulture), contentDiv);
            }

            _pendingRemovals.AddRange(toRemove);
        }

        // Class-based footnote paragraphs: <p class="footnote"><sup>N</sup>content...</p>.
        // The "footnote" class is a strong enough signal that we don't require cross-validation
        // or a minimum count, so even a single footnote is detected.
        private void TryClassFootnote(IElement element, CollectState state)
        {
            var footnoteParagraphs = new List<(int Num, IElement El)>();
            foreach (var p in element.QuerySelectorAll("p.footnote"))
            {
                var num = ParseFootnoteNum(p);
                if (num is not null)
                {
                    footnoteParagraphs.Add((num.Value, p));
                }
            }

            foreach (var (num, defPara) in footnoteParagraphs)
            {
                AddFootnote(
                    state,
                    num.ToString(CultureInfo.InvariantCulture),
                    StripMarkerAndWrap(defPara)
                );
            }

            _pendingRemovals.AddRange(footnoteParagraphs.Select(p => p.El));
        }

        // Labeled footnote sections: a container whose class/id contains "footnote" and
        // whose first heading matches FootnoteSectionRe (e.g. "Footnotes"). The heading
        // is a strong enough signal that even a single footnote is detected. Handles CSS
        // module hashes like "PostDetail__UQuRMa__footnotes".
        private void TryLabeledSection(IElement element, CollectState state)
        {
            foreach (var container in element.QuerySelectorAll("div, section, aside").ToList())
            {
                var className = ContentScorer.GetClassName(container);
                var id = container.Id ?? string.Empty;
                if (!s_footnoteWord.IsMatch(className) && !s_footnoteWord.IsMatch(id))
                {
                    continue;
                }

                var heading = container.QuerySelector("h1, h2, h3, h4, h5, h6");
                if (
                    heading is null
                    || !FootnoteSectionRe.IsMatch((heading.TextContent ?? string.Empty).Trim())
                )
                {
                    continue;
                }

                // Definitions are either numbered paragraphs or an ordered list.
                if (
                    !CollectSectionParagraphs(container, state)
                    && !CollectSectionList(container, state)
                )
                {
                    continue;
                }

                _pendingRemovals.Add(container);
                break;
            }
        }

        // Several definitions packed into one block and separated by <br>, each segment
        // opening with a named anchor:
        //   <p><a name="one"><sup>1</sup></a> text… ↩<br><br><a name="two">…</p>
        // Anchor names must be targeted by inline numeric links, so ordinary <br>-separated
        // prose is not mistaken for footnotes.
        private void TryBrSeparatedFootnotes(IElement element, CollectState state)
        {
            var linkedFragments = new HashSet<string>();
            foreach (var a in element.QuerySelectorAll("a[href^=\"#\"]"))
            {
                if (s_footnoteMarker.IsMatch((a.TextContent ?? string.Empty).Trim()))
                {
                    var fragment = GetHrefFragment(a);
                    if (fragment.Length > 0)
                    {
                        linkedFragments.Add(fragment);
                    }
                }
            }

            if (linkedFragments.Count < 2)
            {
                return;
            }

            foreach (var block in element.QuerySelectorAll("p, div").ToList())
            {
                if (block.QuerySelector("br") is null)
                {
                    continue;
                }

                var defs = new List<(string Id, List<INode> Nodes)>();
                foreach (var nodes in SplitOnBreaks(block))
                {
                    var anchor = LeadingAnchor(nodes);
                    if (anchor is null)
                    {
                        continue;
                    }

                    var name = anchor.GetAttribute("name");
                    var id = (
                        string.IsNullOrEmpty(name) ? anchor.Id ?? string.Empty : name
                    ).ToLowerInvariant();
                    if (id.Length == 0 || !linkedFragments.Contains(id))
                    {
                        continue;
                    }

                    defs.Add((id, nodes.Where(n => n != anchor).ToList()));
                }

                if (defs.Count < 2)
                {
                    continue;
                }

                foreach (var (id, nodes) in defs)
                {
                    var contentDiv = element.Owner!.CreateElement("div");
                    foreach (var node in nodes)
                    {
                        contentDiv.AppendChild(node.Clone(true));
                    }

                    RemoveBackrefs(contentDiv);
                    TrimLeadingWhitespace(contentDiv);
                    AddFootnote(state, id, contentDiv);
                }

                _pendingRemovals.Add(block);

                // Drop the divider that set the block off from the article body
                var prev = DefuddleDom.PreviousElementSibling(block);
                if (prev?.LocalName == "hr")
                {
                    _pendingRemovals.Add(prev);
                }

                return;
            }
        }

        // Section definitions as numbered paragraphs: <p><sup>N</sup> content…</p>,
        // with any following unnumbered siblings folded into the same footnote.
        private bool CollectSectionParagraphs(IElement container, CollectState state)
        {
            var paragraphs = new List<(int Num, IElement El)>();
            foreach (var p in container.QuerySelectorAll("p"))
            {
                var num = ParseFootnoteNum(p);
                if (num is not null)
                {
                    paragraphs.Add((num.Value, p));
                }
            }

            if (paragraphs.Count == 0)
            {
                return false;
            }

            var numberedSet = new HashSet<IElement>(paragraphs.Select(p => p.El));
            foreach (var (num, defPara) in paragraphs)
            {
                var contentDiv = StripMarkerAndWrap(defPara);

                // Collect subsequent siblings until the next numbered paragraph
                var sibling = DefuddleDom.NextElementSibling(defPara);
                while (sibling is not null && !numberedSet.Contains(sibling))
                {
                    if (!string.IsNullOrWhiteSpace(sibling.TextContent))
                    {
                        contentDiv.AppendChild(sibling.Clone(true));
                    }

                    _pendingRemovals.Add(sibling);
                    sibling = DefuddleDom.NextElementSibling(sibling);
                }

                AddFootnote(state, num.ToString(CultureInfo.InvariantCulture), contentDiv);
                _pendingRemovals.Add(defPara);
            }

            return true;
        }

        // Section definitions as an ordered list, e.g. <h4>Footnotes</h4><ol><li id="footnote-1">…</li></ol>.
        // Items are numbered by position; the item id is kept so href-based inline refs still match.
        private bool CollectSectionList(IElement container, CollectState state)
        {
            var list = container.QuerySelector("ol");
            if (list is null)
            {
                return false;
            }

            var items = list.Children.Where(el => el.LocalName == "li").ToList();
            if (items.Count == 0)
            {
                return false;
            }

            for (var index = 0; index < items.Count; index++)
            {
                var li = items[index];
                var id = string.IsNullOrEmpty(li.Id)
                    ? (index + 1).ToString(CultureInfo.InvariantCulture)
                    : li.Id.ToLowerInvariant();
                AddFootnote(state, id, (IElement)li.Clone(true));
            }

            return true;
        }

        // Tufte-style and inline sidenotes embedded in text
        private SortedDictionary<int, FootnoteData> CollectInlineSidenotes(IElement element)
        {
            var footnotes = new SortedDictionary<int, FootnoteData>();
            var containers = element
                .QuerySelectorAll(
                    "span.footnote-container, span.sidenote-container, span.inline-footnote"
                )
                .ToList();

            if (containers.Count == 0)
            {
                // Org Mode CSS sidenotes: label.footref + input.footref-toggle + span.sidenote
                var footrefs = element.QuerySelectorAll("label.footref").ToList();
                if (footrefs.Count > 0)
                {
                    var footnoteCount = 1;
                    foreach (var label in footrefs)
                    {
                        // Find the sidenote that follows this label (possibly with input in between)
                        var sibling = DefuddleDom.NextElementSibling(label);
                        if (
                            sibling is { LocalName: "input" }
                            && sibling.ClassList.Contains("footref-toggle")
                        )
                        {
                            sibling = DefuddleDom.NextElementSibling(sibling);
                        }

                        if (
                            sibling is null
                            || sibling.LocalName != "span"
                            || !sibling.ClassList.Contains("sidenote")
                        )
                        {
                            continue;
                        }

                        var content = (IElement)sibling.Clone(true);

                        // Remove the leading sup number from the sidenote content
                        var leadingSup = content.QuerySelector("sup");
                        if (
                            leadingSup is not null
                            && ReferenceEquals(content.FirstChild, leadingSup)
                        )
                        {
                            leadingSup.Remove();
                        }

                        var number = footnoteCount.ToString(CultureInfo.InvariantCulture);
                        var data = new FootnoteData(content, number);
                        data.Refs.Add($"fnref:{number}");
                        footnotes[footnoteCount] = data;

                        // Replace label + input + sidenote with a footnote reference
                        var reference = CreateFootnoteReference(number, $"fnref:{number}");
                        var inputEl = DefuddleDom.NextElementSibling(label);
                        if (
                            inputEl is { LocalName: "input" }
                            && inputEl.ClassList.Contains("footref-toggle")
                        )
                        {
                            inputEl.Remove();
                        }

                        sibling.Remove();
                        label.ReplaceWith(reference);
                        footnoteCount++;
                    }

                    // Remove the footer that duplicates these sidenotes (Org Mode footdef list)
                    foreach (var footer in element.QuerySelectorAll("footer").ToList())
                    {
                        if (footer.QuerySelector(".footdef") is not null)
                        {
                            footer.Remove();
                        }
                    }

                    return footnotes;
                }

                // Remove standalone sidenotes that duplicate the formal footnote list
                foreach (var sidenote in element.QuerySelectorAll("span.sidenote").ToList())
                {
                    sidenote.Remove();
                }

                return footnotes;
            }

            var count = 1;
            foreach (var container in containers)
            {
                var content = container.QuerySelector(
                    "span.footnote, span.sidenote, span.footnoteContent"
                );
                if (content is null)
                {
                    continue;
                }

                var number = count.ToString(CultureInfo.InvariantCulture);
                var data = new FootnoteData((IElement)content.Clone(true), number);
                data.Refs.Add($"fnref:{number}");
                footnotes[count] = data;

                var reference = CreateFootnoteReference(number, $"fnref:{number}");
                container.ReplaceWith(reference);
                count++;
            }

            return footnotes;
        }

        // Sidenotes rendered in a separate column/container
        private SortedDictionary<int, FootnoteData> CollectSidenotesColumn(IElement element)
        {
            var footnotes = new SortedDictionary<int, FootnoteData>();
            var columns = element.QuerySelectorAll(".sidenotes-column").ToList();

            // Sidenote columns are often siblings of an ancestor
            // (e.g. <div class="wrapper"><article>…</article><aside class="sidenotes-column">)
            if (columns.Count == 0)
            {
                var ancestor = element.ParentElement;
                for (var i = 0; i < 3 && ancestor is not null && columns.Count == 0; i++)
                {
                    columns = ancestor
                        .Children.Where(c => c.ClassList.Contains("sidenotes-column"))
                        .ToList();
                    ancestor = ancestor.ParentElement;
                }
            }

            if (columns.Count == 0)
            {
                return footnotes;
            }

            var footnoteCount = 1;
            foreach (var column in columns)
            {
                foreach (var sidenote in column.QuerySelectorAll(".sidenote[id]").ToList())
                {
                    var id = sidenote.Id ?? string.Empty;
                    if (id.Length == 0)
                    {
                        continue;
                    }

                    var idSpan = sidenote.QuerySelector(".sidenote__id");
                    var num = idSpan is null
                        ? null
                        : s_nonDigits.Replace(idSpan.TextContent ?? string.Empty, string.Empty);
                    var footnoteNumber = !string.IsNullOrEmpty(num)
                        ? ParseInt(num) ?? footnoteCount
                        : footnoteCount;

                    var contentDiv = doc.CreateElement("div");
                    foreach (var node in sidenote.ChildNodes.ToList())
                    {
                        if (
                            node is IElement child
                            && (
                                child.ClassList.Contains("sidenote__id")
                                || child.ClassList.Contains("sidenote__label")
                                || child.ClassList.Contains("sn-backref")
                            )
                        )
                        {
                            continue;
                        }

                        contentDiv.AppendChild(node.Clone(true));
                    }

                    RemoveBackrefs(contentDiv);
                    footnotes[footnoteNumber] = new FootnoteData(contentDiv, id.ToLowerInvariant());
                    footnoteCount++;
                }

                column.Remove();
            }

            return footnotes;
        }

        // Footnotes in asides with numbered ordered lists
        private SortedDictionary<int, FootnoteData> CollectAsideFootnotes(IElement element)
        {
            var footnotes = new SortedDictionary<int, FootnoteData>();
            var ols = element.QuerySelectorAll("aside > ol[start]").ToList();
            if (ols.Count == 0)
            {
                return footnotes;
            }

            foreach (var ol in ols)
            {
                var aside = ol.ParentElement!;
                var footnoteNumber = ParseInt(ol.GetAttribute("start"));
                if (footnoteNumber is null || footnoteNumber < 1)
                {
                    continue;
                }

                var items = ol.QuerySelectorAll("li").ToList();
                if (items.Count == 0)
                {
                    continue;
                }

                var contentDiv = doc.CreateElement("div");
                if (items.Count == 1)
                {
                    TransferContent(items[0].Clone(true), contentDiv);
                }
                else
                {
                    foreach (var li in items)
                    {
                        var p = doc.CreateElement("p");
                        TransferContent(li.Clone(true), p);
                        contentDiv.AppendChild(p);
                    }
                }

                footnotes[footnoteNumber.Value] = new FootnoteData(
                    contentDiv,
                    footnoteNumber.Value.ToString(CultureInfo.InvariantCulture)
                );
                aside.Remove();
            }

            return footnotes;
        }

        // Hidden aside footnotes linked by data-definition attribute
        // Pattern: <span data-definition="id"><a href="#">*</a></span>
        //          <aside style="display:none" id="id">content</aside>
        private SortedDictionary<int, FootnoteData> CollectHiddenAsideFootnotes(
            IElement element,
            int firstNumber
        )
        {
            var footnotes = new SortedDictionary<int, FootnoteData>();
            var refs = element.QuerySelectorAll("span[data-definition]").ToList();
            if (refs.Count == 0)
            {
                return footnotes;
            }

            var asideMap = new Dictionary<string, IElement>();
            foreach (var aside in element.QuerySelectorAll("aside[id]"))
            {
                asideMap[aside.Id ?? string.Empty] = aside;
            }

            var footnoteCount = firstNumber;
            foreach (var reference in refs)
            {
                var defId = reference.GetAttribute("data-definition");
                if (string.IsNullOrEmpty(defId))
                {
                    continue;
                }

                if (!asideMap.TryGetValue(defId, out var aside))
                {
                    continue;
                }

                var contentDiv = doc.CreateElement("div");
                TransferContent(aside, contentDiv);
                aside.Remove();

                var footnoteNumber = footnoteCount.ToString(CultureInfo.InvariantCulture);
                var refId = $"fnref:{footnoteNumber}";
                var data = new FootnoteData(contentDiv, defId.ToLowerInvariant());
                data.Refs.Add(refId);
                footnotes[footnoteCount] = data;
                reference.ReplaceWith(CreateFootnoteReference(footnoteNumber, refId));
                footnoteCount++;
            }

            return footnotes;
        }
    }
}

internal static class DefuddleFootnotesPairExtensions
{
    public static void Deconstruct<TKey, TValue>(
        this KeyValuePair<TKey, TValue> pair,
        out TKey key,
        out TValue value
    )
    {
        key = pair.Key;
        value = pair.Value;
    }
}
