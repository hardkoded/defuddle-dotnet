// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

using System.Diagnostics;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using AngleSharp.Dom;

namespace Defuddle;

/// <summary>Standardizes extracted content. Maps to <c>defuddle/src/standardize.ts</c>.</summary>
internal static class DefuddleStandardize
{
    /// <summary>
    /// Cleans up the HTML a site extractor built, as <c>standardizeContent</c> does for the main pipeline: strips attributes
    /// (keeping the classes the extractor emits), removes empty elements and extra <c>&lt;br&gt;</c> elements. Maps to
    /// <c>standardizeExtractorOutput</c>.
    /// </summary>
    public static void StandardizeExtractorOutput(IElement element, bool debug = false)
    {
        StripUnwantedAttributes(element, debug, true);

        // StandardizeContent likewise skips this in debug mode, to keep the structure inspectable.
        if (!debug)
        {
            RemoveEmptyElements(element);
        }

        StripExtraBrElements(element);
    }

    // From this many siblings on, edits to a parent's child list are collected and applied in one pass, because AngleSharp's
    // single-node edits cost time proportional to the number of siblings. .NET-only.
    private const int BulkSiblingThreshold = 128;

    private static readonly TimeSpan s_timeout = TimeSpan.FromSeconds(2);

    // JavaScript \s: .NET's \s differs (it includes U+0085 and leaves out U+FEFF).
    private const string JsSpace =
        "[\\t\\n\\v\\f\\r \\u00a0\\u1680\\u2000-\\u200a\\u2028\\u2029\\u202f\\u205f\\u3000\\ufeff]";

    private static readonly Regex s_whitePreRegex = new(
        @"white-space\s*:\s*pre",
        RegexOptions.None,
        s_timeout
    );
    private static readonly Regex s_twBlockRegex = new(
        @"(?:^|\s)block(?:\s|$)",
        RegexOptions.None,
        s_timeout
    );
    private static readonly Regex s_displayBlockRegex = new(
        @"display\s*:\s*block",
        RegexOptions.IgnoreCase,
        s_timeout
    );
    private static readonly Regex s_lightDarkRegex = new(
        @"light-dark\(\s*([^,]+?)\s*,\s*[^)]+?\)",
        RegexOptions.None,
        s_timeout
    );
    private static readonly Regex s_cssVarRegex = new(
        @"var\(--([^,)]+)(?:,\s*([^)]+))?\)",
        RegexOptions.None,
        s_timeout
    );
    private static readonly Regex s_cssVarGlobalRegex = new(
        @"var\(--[^,)]+(?:,\s*[^)]+)?\)",
        RegexOptions.None,
        s_timeout
    );
    private static readonly Regex s_tailwindShadeRegex = new(
        @"(?:^|-)([a-z]+)-(\d{2,3})\z",
        RegexOptions.ECMAScript,
        s_timeout
    );
    private static readonly Regex s_closedPathRegex = new(
        @"Z\s*\z",
        RegexOptions.IgnoreCase,
        s_timeout
    );
    private static readonly Regex s_whitespaceRegex = new(
        JsSpace + "+",
        RegexOptions.None,
        s_timeout
    );
    private static readonly Regex s_leadingSpaceRegex = new(
        "^" + JsSpace + "+",
        RegexOptions.None,
        s_timeout
    );
    private static readonly Regex s_trailingSpaceRegex = new(
        JsSpace + "+\\z",
        RegexOptions.None,
        s_timeout
    );
    private static readonly Regex s_invisibleOnlyRegex = new(
        "^[\u200C\u200B\u200D\u200E\u200F\uFEFF]*\\z",
        RegexOptions.None,
        s_timeout
    );
    private static readonly Regex s_newlinesRegex = new("[\n\r]+", RegexOptions.None, s_timeout);
    private static readonly Regex s_tabsRegex = new("\t+", RegexOptions.None, s_timeout);
    private static readonly Regex s_manySpacesRegex = new(" {2,}", RegexOptions.None, s_timeout);
    private static readonly Regex s_onlySpacesRegex = new("^[ ]+\\z", RegexOptions.None, s_timeout);
    private static readonly Regex s_spaceBeforePunctuationRegex = new(
        JsSpace + "+([,.!?:;])",
        RegexOptions.None,
        s_timeout
    );
    private static readonly Regex s_zeroWidthRegex = new(
        "[\u200B\u200D\u200E\u200F\uFEFF]+",
        RegexOptions.None,
        s_timeout
    );
    private static readonly Regex s_manyNbspRegex = new(
        "(?:\u00A0){2,}",
        RegexOptions.None,
        s_timeout
    );
    private static readonly Regex s_blockWhitespaceRegex = new(
        "^[\n\r\t \u200C\u200B\u200D\u200E\u200F\uFEFF\u00A0]*\\z",
        RegexOptions.None,
        s_timeout
    );
    private static readonly Regex s_inlineWhitespaceRegex = new(
        "^[\n\r\t\u200C\u200B\u200D\u200E\u200F\uFEFF]*\\z",
        RegexOptions.None,
        s_timeout
    );
    private static readonly Regex s_startsWithPunctuationRegex = new(
        "^[,.!?:;)\\]”’'—–]",
        RegexOptions.None,
        s_timeout
    );
    private static readonly Regex s_endsWithPunctuationRegex = new(
        "[,.!?:;(\\[“‘'—–]" + JsSpace + "*\\z",
        RegexOptions.None,
        s_timeout
    );
    private static readonly Regex s_semanticClassRegex = new(
        "(?:article|main|content|footnote|reference|bibliography)",
        RegexOptions.None,
        s_timeout
    );
    private static readonly Regex s_versoLanguageRegex = new(
        @"(?:^|\s)language-([a-z0-9_+-]+)(?:\s|$)",
        RegexOptions.IgnoreCase,
        s_timeout
    );
    private static readonly Regex s_trailingNewlineRegex = new(
        "\r?\n\\z",
        RegexOptions.None,
        s_timeout
    );
    private static readonly Regex s_manyNewlinesRegex = new("\n{3,}", RegexOptions.None, s_timeout);
    private static readonly Regex s_edgeNewlinesRegex = new(
        "^\n+|\n+\\z",
        RegexOptions.None,
        s_timeout
    );
    private static readonly Regex s_leadingNumberRegex = new(
        @"^\d+\)",
        RegexOptions.None,
        s_timeout
    );
    private static readonly Regex s_beginRegex = new(@"\\begin\{", RegexOptions.None, s_timeout);

    // Attributes kept on top of the allowed ones in debug mode. Maps to ALLOWED_ATTRIBUTES_DEBUG in constants.ts.
    private static readonly HashSet<string> s_allowedAttributesDebug = ["class", "id"];

    private static readonly Regex s_frenchLanguageRegex = new(
        @"^fr(?:-|_|\z)",
        RegexOptions.IgnoreCase,
        s_timeout
    );

    private static readonly Regex s_spaceBeforeLowPunctuationRegex = new(
        JsSpace + "+([,.])",
        RegexOptions.None,
        s_timeout
    );

    private static readonly HashSet<string> s_dataAsAllowed =
    [
        "p",
        "h1",
        "h2",
        "h3",
        "h4",
        "h5",
        "h6",
        "li",
        "blockquote",
    ];
    private static readonly HashSet<string> s_tightInline = ["sub", "sup", "code"];
    private static readonly HashSet<string> s_svgFilledTags =
    [
        "path",
        "rect",
        "circle",
        "ellipse",
        "polygon",
    ];
    private static readonly HashSet<string> s_svgStrokeTags = ["line", "polyline"];
    private static readonly HashSet<string> s_svgTextTags = ["text", "tspan"];
    private static readonly string[] s_svgColorAttrs =
    [
        "fill",
        "stroke",
        "color",
        "stop-color",
        "flood-color",
        "lighting-color",
    ];

    private const string SvgNonRenderedAncestor = "defs, clipPath, mask, pattern, marker";
    private const string GridlineStrokeOpacity = "0.2";

    /// <summary>
    /// The element standardization rules. Maps to <c>ELEMENT_STANDARDIZATION_RULES</c>.
    /// </summary>
    private static readonly IReadOnlyList<ElementStandardizationRule> s_elementStandardizationRules =
    [
        .. DefuddleMath.MathRules,
        .. DefuddleCode.CodeBlockRules,
        .. DefuddleHeadings.HeadingRules,
        .. DefuddleImages.ImageRules,
        // Convert divs with paragraph role to actual paragraphs
        new(
            Selector: "div[data-testid^=\"paragraph\"], div[role=\"paragraph\"]",
            Element: "p",
            Transform: (el, doc) =>
            {
                var p = doc.CreateElement("p");
                DefuddleDom.TransferContent(el, p);

                // Copy allowed attributes
                foreach (var attr in el.Attributes)
                {
                    if (DefuddleConstants.AllowedAttributes.Contains(attr.Name))
                    {
                        p.SetAttribute(attr.Name, attr.Value);
                    }
                }

                return p;
            }
        ),
        // Convert divs with list roles to actual lists
        new(Selector: "div[role=\"list\"]", Element: "ul", Transform: TransformRoleList),
        new(Selector: "div[role=\"listitem\"]", Element: "li", Transform: (el, doc) =>
        {
            var content = el.QuerySelector(".content");
            if (content == null)
            {
                return el;
            }

            // Convert any paragraph divs inside content
            ConvertParagraphDivs(content, doc);
            return content;
        }),
    ];

    /// <summary>
    /// Standardizes the extracted content: heading, link, list, table and attribute normalization, applied before the markdown
    /// conversion. Debug mode skips the flattening and cleanup steps to preserve the structure. The time spent in each step,
    /// in milliseconds, is added to <paramref name="profile"/>. Maps to <c>standardizeContent</c>.
    /// </summary>
    public static void StandardizeContent(
        IElement element,
        string? title,
        string? language,
        IDocument doc,
        bool debug = false,
        Dictionary<string, double>? profile = null
    )
    {
        void Step(string name, Action action) => Measure(profile, name, action);

        Step("standardizeDropCaps", () => StandardizeDropCaps(element));
        Step("standardizeSpaces", () => StandardizeSpaces(element));
        Step("removeHtmlComments", () => RemoveHtmlComments(element));
        Step("standardizeHeadings", () => StandardizeHeadings(element, title, doc));
        Step("wrapPreformattedCode", () => WrapPreformattedCode(element, doc));
        Step("standardizeElements", () => StandardizeElements(element, doc, profile));
        Step("resolveSvgColors", () => ResolveSvgColors(element));

        if (debug)
        {
            Step("stripUnwantedAttributes", () => StripUnwantedAttributes(element, debug));
            Step("removeTrailingHeadings", () => RemoveTrailingHeadings(element));
            Step("stripExtraBrElements", () => StripExtraBrElements(element));
            return;
        }

        Step("replaceCustomElements", () => ReplaceCustomElements(element, doc));
        Step("convertDataAsSpans", () => ConvertDataAsSpans(element, doc));
        Step("convertBlockSpans", () => ConvertBlockSpans(element, doc));
        Step("unwrapLayoutTables", () => UnwrapLayoutTables(element));
        Step("flattenWrapperElements[1]", () => FlattenWrapperElements(element, doc));
        Step("removePermalinkAnchors", () => DefuddleHeadings.RemovePermalinkAnchors(element));
        Step("stripUnwantedAttributes", () => StripUnwantedAttributes(element, debug));
        Step("unwrapBareSpans", () => UnwrapBareSpans(element));
        Step("unwrapSpecialLinks", () => UnwrapSpecialLinks(element, doc));
        Step("removeObsoleteElements", () =>
        {
            foreach (var el in element.QuerySelectorAll("object, embed, applet").ToList())
            {
                el.Remove();
            }
        });
        Step("removeEmptyElements", () => RemoveEmptyElements(element));
        Step("removeTrailingHeadings", () => RemoveTrailingHeadings(element));
        Step("removeOrphanedDividers[1]", () => RemoveOrphanedDividers(element));
        Step("flattenWrapperElements[2]", () => FlattenWrapperElements(element, doc));
        Step("removeOrphanedDividers[2]", () => RemoveOrphanedDividers(element));
        Step("stripExtraBrElements", () => StripExtraBrElements(element));
        Step("removeEmptyLines", () =>
            RemoveEmptyLines(element, doc, KeepsSpaceBeforeHighPunctuation(language))
        );
    }

    // Runs a step, adding its duration in whole milliseconds to the profile when there is one.
    private static void Measure(Dictionary<string, double>? profile, string name, Action action)
    {
        if (profile == null)
        {
            action();
            return;
        }

        var stopwatch = Stopwatch.StartNew();
        action();
        profile.TryGetValue(name, out var total);
        profile[name] = total + Math.Round(stopwatch.Elapsed.TotalMilliseconds);
    }

    private static void UnwrapSpecialLinks(IElement element, IDocument doc)
    {
        // Unwrap links inside inline code: markdown can't render links in backtick code
        foreach (var link in element.QuerySelectorAll("code a").ToList())
        {
            UnwrapElement(link);
        }

        // Unwrap javascript: links: keep text, remove the link
        foreach (var link in element.QuerySelectorAll("a[href^=\"javascript:\"]").ToList())
        {
            UnwrapElement(link);
        }

        // Restructure links that wrap block content containing a heading (e.g. article cards).
        // <a href="/x"><h2>Title</h2><p>desc</p></a> -> <h2><a href="/x">Title</a></h2><p>desc</p>
        // This produces valid HTML that any markdown converter handles correctly.
        foreach (var link in element.QuerySelectorAll("a").ToList())
        {
            var href = link.GetAttribute("href");
            if (string.IsNullOrEmpty(href) || href!.StartsWith("#", StringComparison.Ordinal))
            {
                continue;
            }

            var heading = link.Children.FirstOrDefault(c => IsHeadingTag(c.NodeName));
            if (heading == null)
            {
                continue;
            }

            // Move the href into the heading by wrapping its children in a new <a>
            var innerLink = doc.CreateElement("a");
            innerLink.SetAttribute("href", href);
            while (heading.FirstChild != null)
            {
                innerLink.AppendChild(heading.FirstChild);
            }

            heading.AppendChild(innerLink);

            // Unwrap the outer <a>, leaving the heading and siblings in place
            UnwrapElement(link);
        }

        // Unwrap anchor links that wrap headings (e.g. clickable section headers)
        foreach (var link in element.QuerySelectorAll("a[href^=\"#\"]").ToList())
        {
            if (link.QuerySelector("h1, h2, h3, h4, h5, h6") != null)
            {
                UnwrapElement(link);
            }
        }
    }

    private static bool IsHeadingTag(string nodeName) =>
        nodeName.Length == 2 && nodeName[0] == 'H' && nodeName[1] >= '1' && nodeName[1] <= '6';

    private static bool IsText(INode? node) => node?.NodeType == NodeType.Text;

    // Element.replaceWith: does nothing for a detached element or when the element replaces itself.
    private static void ReplaceWith(INode element, INode replacement)
    {
        var parent = element.Parent;
        if (parent == null || ReferenceEquals(element, replacement))
        {
            return;
        }

        parent.ReplaceChild(replacement, element);
    }

    private static void ConvertParagraphDivs(IElement container, IDocument doc)
    {
        foreach (var div in container.QuerySelectorAll("div[role=\"paragraph\"]").ToList())
        {
            var p = doc.CreateElement("p");
            DefuddleDom.TransferContent(div, p);
            ReplaceWith(div, p);
        }
    }

    private static string ListTag(IElement list)
    {
        var label = list.QuerySelector("div[role=\"listitem\"] .label")?.TextContent.Trim() ?? "";
        return s_leadingNumberRegex.IsMatch(label) ? "ol" : "ul";
    }

    private static IElement TransformRoleList(IElement el, IDocument doc)
    {
        // First determine if this is an ordered list, then create the appropriate list type
        var list = doc.CreateElement(ListTag(el));

        // Process each list item
        foreach (var item in el.QuerySelectorAll("div[role=\"listitem\"]").ToList())
        {
            var li = doc.CreateElement("li");
            var content = item.QuerySelector(".content");
            if (content != null)
            {
                // Convert any paragraph divs inside content
                ConvertParagraphDivs(content, doc);

                // Convert any nested lists recursively
                foreach (var nestedList in content.QuerySelectorAll("div[role=\"list\"]").ToList())
                {
                    var newNestedList = doc.CreateElement(ListTag(nestedList));

                    // Process nested items
                    foreach (
                        var nestedItem in nestedList
                            .QuerySelectorAll("div[role=\"listitem\"]")
                            .ToList()
                    )
                    {
                        var nestedLi = doc.CreateElement("li");
                        var nestedContent = nestedItem.QuerySelector(".content");
                        if (nestedContent != null)
                        {
                            // Convert paragraph divs in nested items
                            ConvertParagraphDivs(nestedContent, doc);
                            DefuddleDom.TransferContent(nestedContent, nestedLi);
                        }

                        newNestedList.AppendChild(nestedLi);
                    }

                    ReplaceWith(nestedList, newNestedList);
                }

                DefuddleDom.TransferContent(content, li);
            }

            list.AppendChild(li);
        }

        return list;
    }

    // Wraps <code> elements with preformatted whitespace or explicit line breaks in a <pre> element, so they get treated as
    // code blocks.
    private static void WrapPreformattedCode(IElement element, IDocument doc)
    {
        foreach (var code in element.QuerySelectorAll("code").ToList())
        {
            // Skip if already inside a <pre>
            if (code.Closest("pre") != null)
            {
                continue;
            }

            var style = code.GetAttribute("style") ?? string.Empty;
            if (!s_whitePreRegex.IsMatch(style) && !IsLineBrokenCodeBlock(code))
            {
                continue;
            }

            // Wrap in <pre>
            var pre = doc.CreateElement("pre");
            code.Parent?.InsertBefore(pre, code);
            pre.AppendChild(code);
        }
    }

    // <br> marks code lines only when the code stands alone in its block, not inline in prose or a table cell.
    private static bool IsLineBrokenCodeBlock(IElement code)
    {
        if (code.QuerySelector("br") == null || code.Closest("td, th") != null)
        {
            return false;
        }

        var parent = code.ParentElement;
        return parent != null && parent.TextContent.TrimJs() == code.TextContent.TrimJs();
    }

    private static void StandardizeSpaces(IElement element)
    {
        static void ProcessNode(INode node)
        {
            // Skip pre, code, and SVG elements
            if (node is IElement el)
            {
                var tag = el.LocalName.ToLowerInvariant();
                if (tag == "pre" || tag == "code" || IsSvgElement(el))
                {
                    return;
                }
            }

            // Process text nodes
            if (IsText(node))
            {
                var text = node.TextContent ?? string.Empty;

                // Replace &nbsp; with regular spaces
                var newText = text.Replace('\u00A0', ' ');
                if (newText != text)
                {
                    node.TextContent = newText;
                }
            }

            // Process children recursively
            if (node.HasChildNodes)
            {
                foreach (var child in node.ChildNodes.ToList())
                {
                    ProcessNode(child);
                }
            }
        }

        ProcessNode(element);
    }

    private static void RemoveTrailingHeadings(IElement element)
    {
        // Checks if there is any meaningful content after this element
        bool HasContentAfter(IElement el)
        {
            var nextContent = new StringBuilder();
            var sibling = DefuddleDom.NextSibling(el);

            // First check direct siblings
            while (sibling != null)
            {
                if (IsText(sibling) || sibling is IElement)
                {
                    nextContent.Append(sibling.TextContent);
                }

                sibling = DefuddleDom.NextSibling(sibling);
            }

            // If we found meaningful content at this level, return true
            if (nextContent.ToString().Trim().Length > 0)
            {
                return true;
            }

            // If no content found at this level and we have a parent, check for content after the parent
            var parent = el.ParentElement;
            if (parent != null && !ReferenceEquals(parent, element))
            {
                return HasContentAfter(parent);
            }

            return false;
        }

        // Process all headings from bottom to top
        var headings = element.QuerySelectorAll("h1, h2, h3, h4, h5, h6").Reverse().ToList();
        foreach (var heading in headings)
        {
            if (!HasContentAfter(heading))
            {
                heading.Remove();
            }
            else
            {
                // Stop processing once we find a heading with content after it
                break;
            }
        }
    }

    /// <summary>Removes leading, trailing and consecutive <c>&lt;hr&gt;</c> elements. Maps to <c>removeOrphanedDividers</c>.</summary>
    public static void RemoveOrphanedDividers(IElement element)
    {
        // Remove leading <hr> elements (skipping whitespace text nodes)
        while (true)
        {
            var node = element.FirstChild;
            while (node != null && IsText(node) && node.TextContent.Trim().Length == 0)
            {
                node = DefuddleDom.NextSibling(node);
            }

            if (node is IElement first && first.LocalName.ToLowerInvariant() == "hr")
            {
                first.Remove();
            }
            else
            {
                break;
            }
        }

        // Remove trailing <hr> elements (skipping whitespace text nodes)
        while (true)
        {
            var node = element.LastChild;
            while (node != null && IsText(node) && node.TextContent.Trim().Length == 0)
            {
                node = DefuddleDom.PreviousSibling(node);
            }

            if (node is IElement last && last.LocalName.ToLowerInvariant() == "hr")
            {
                last.Remove();
            }
            else
            {
                break;
            }
        }

        // Collapse consecutive <hr> elements (skipping whitespace text nodes between them)
        foreach (var hr in element.QuerySelectorAll("hr").ToList())
        {
            if (hr.Parent == null)
            {
                continue;
            }

            var node = DefuddleDom.NextSibling(hr);
            while (node != null)
            {
                if (IsText(node) && node.TextContent.Trim().Length == 0)
                {
                    node = DefuddleDom.NextSibling(node);
                    continue;
                }

                if (node is IElement next && next.TagName == "HR")
                {
                    var following = DefuddleDom.NextSibling(next);
                    next.Remove();
                    node = following;
                    continue;
                }

                break;
            }
        }
    }

    private static void StandardizeHeadings(IElement element, string? title, IDocument doc)
    {
        foreach (var h1 in element.GetElementsByTagName("h1").ToList())
        {
            var h2 = doc.CreateElement("h2");
            DefuddleDom.TransferContent(h1, h2);

            // Copy allowed attributes
            foreach (var attr in h1.Attributes)
            {
                if (DefuddleConstants.AllowedAttributes.Contains(attr.Name))
                {
                    h2.SetAttribute(attr.Name, attr.Value);
                }
            }

            ReplaceWith(h1, h2);
        }

        // Remove first H2 if it matches title
        var firstH2 = element.GetElementsByTagName("h2").FirstOrDefault();
        if (firstH2 != null)
        {
            // Subtract permalink anchor text (e.g. ¶, #, §) which hasn't been stripped yet
            var permalinkText = new StringBuilder();
            foreach (var a in firstH2.QuerySelectorAll("a"))
            {
                if (DefuddleHeadings.IsPermalinkAnchor(a))
                {
                    permalinkText.Append(a.TextContent);
                }
            }

            var firstH2Text = firstH2.TextContent;
            if (permalinkText.Length > 0)
            {
                // String.replace with a string pattern replaces only the first occurrence.
                var index = firstH2Text.IndexOf(permalinkText.ToString(), StringComparison.Ordinal);
                if (index >= 0)
                {
                    firstH2Text = firstH2Text.Remove(index, permalinkText.Length);
                }
            }

            var normalizedFirstH2 = DefuddleContentPatterns.NormalizeText(firstH2Text);
            var normalizedTitle = DefuddleContentPatterns.NormalizeText(title ?? string.Empty);
            if (normalizedTitle.Length > 0 && normalizedTitle == normalizedFirstH2)
            {
                firstH2.Remove();
            }
        }
    }

    private static void RemoveHtmlComments(IElement element)
    {
        foreach (var node in element.Descendants<IComment>().ToList())
        {
            node.Parent?.RemoveChild(node);
        }
    }

    private static void UnwrapElement(IElement el)
    {
        var parent = el.Parent;
        while (el.FirstChild != null)
        {
            parent?.InsertBefore(el.FirstChild, el);
        }

        el.Remove();
    }

    // Replaces layout-only tables with their content. After selector removal, some tables end up with only one non-empty cell
    // (e.g. a TOC cell was emptied). If that cell holds a single block element, the table is just a layout wrapper and should
    // be unwrapped.
    private static void UnwrapLayoutTables(IElement element)
    {
        foreach (var table in element.QuerySelectorAll("table").ToList())
        {
            if (table.Parent == null)
            {
                continue;
            }

            // Skip data tables with explicit structure hints
            if (table.QuerySelector("thead, tfoot, th, caption") != null)
            {
                continue;
            }

            // Only check direct cells to avoid matching nested tables: ":scope > tbody > tr > td, :scope > tr > td"
            var cells = table
                .Children.Where(c => c.LocalName == "tbody")
                .SelectMany(tbody => tbody.Children)
                .Concat(table.Children)
                .Where(c => c.LocalName == "tr")
                .SelectMany(tr => tr.Children)
                .Where(c => c.LocalName == "td")
                .ToList();
            var nonEmptyCells = cells.Where(td => td.TextContent.Trim().Length > 0).ToList();
            if (nonEmptyCells.Count != 1)
            {
                continue;
            }

            var children = nonEmptyCells[0]
                .Children.Where(c => c.TextContent.Trim().Length > 0)
                .ToList();
            if (
                children.Count == 1
                && DefuddleConstants.BlockLevelElements.Contains(
                    children[0].LocalName.ToLowerInvariant()
                )
            )
            {
                ReplaceWith(table, children[0]);
            }
        }
    }

    // Replaces custom elements (hyphenated tag names) with divs so they participate in block-level flattening instead of being
    // treated as inline.
    private static void ReplaceCustomElements(IElement element, IDocument doc)
    {
        var customElements = element
            .QuerySelectorAll("*")
            .Where(el =>
                el.TagName.Contains("-")
                && !DefuddleConstants.InlineElements.Contains(el.LocalName.ToLowerInvariant())
                && !IsSvgElement(el)
            )
            .Reverse()
            .ToList();
        foreach (var el in customElements)
        {
            if (el.Parent == null)
            {
                continue;
            }

            var div = doc.CreateElement("div");
            while (el.FirstChild != null)
            {
                div.AppendChild(el.FirstChild);
            }

            ReplaceWith(el, div);
        }
    }

    // Merges drop cap elements into their surrounding text. Sites like The Economist use
    // <span data-caps="initial">T</span><small>HE REST</small> which produces "T HE REST" as text. This merges them into
    // "THE REST".
    private static void StandardizeDropCaps(IElement element)
    {
        var count = 0;
        foreach (var span in element.QuerySelectorAll("span[data-caps=\"initial\"]").ToList())
        {
            if (span.Parent == null)
            {
                continue;
            }

            var next = DefuddleDom.NextElementSibling(span);
            if (next != null && next.TagName == "SMALL")
            {
                var merged = span.Owner!.CreateTextNode(span.TextContent + next.TextContent);
                span.Parent.InsertBefore(merged, span);
                next.Remove();
                span.Remove();
            }
            else
            {
                UnwrapElement(span);
            }

            count++;
        }

        if (count > 0)
        {
            DefuddleDom.Normalize(element);
        }
    }

    // Converts <span data-as="<tag>"> to a real element of that tag. Mintlify/MDX emits these when a logical paragraph contains
    // block-level components, to sidestep HTML's content model. Must run before attribute stripping so data-as is still present.
    private static void ConvertDataAsSpans(IElement element, IDocument doc)
    {
        foreach (var span in element.QuerySelectorAll("span[data-as]").ToList())
        {
            if (span.Parent == null)
            {
                continue;
            }

            var target = span.GetAttribute("data-as")!.ToLowerInvariant();
            if (!s_dataAsAllowed.Contains(target))
            {
                continue;
            }

            var replacement = doc.CreateElement(target);
            DefuddleDom.TransferContent(span, replacement);
            ReplaceWith(span, replacement);
        }
    }

    // Converts spans styled as block-level paragraphs to <p> elements. Some sites (e.g. Grokipedia) use
    // <span class="block ..."> with Tailwind to render paragraph-like blocks. These lose structure after attribute stripping
    // and bare-span unwrapping.
    private static void ConvertBlockSpans(IElement element, IDocument doc)
    {
        foreach (
            var span in element
                .QuerySelectorAll("span[class*=\"block\"], span[style*=\"block\"]")
                .ToList()
        )
        {
            if (span.Parent == null)
            {
                continue;
            }

            var isBlock =
                s_twBlockRegex.IsMatch(DefuddleDom.GetClassName(span))
                || s_displayBlockRegex.IsMatch(span.GetAttribute("style") ?? string.Empty);
            if (!isBlock)
            {
                continue;
            }

            if (span.TextContent.Trim().Length == 0)
            {
                continue;
            }

            var p = doc.CreateElement("p");
            DefuddleDom.TransferContent(span, p);
            ReplaceWith(span, p);
        }
    }

    private static void UnwrapBareSpans(IElement element)
    {
        // Process deepest spans first so nested bare spans collapse in one pass
        var spans = element.QuerySelectorAll("span").Reverse().ToList();
        var unwrappedCount = 0;
        foreach (var span in spans)
        {
            var parent = span.Parent;
            if (parent == null || span.Attributes.Length > 0)
            {
                continue;
            }

            // Replace span with its children
            while (span.FirstChild != null)
            {
                parent.InsertBefore(span.FirstChild, span);
            }

            span.Remove();
            unwrappedCount++;
        }

        // Merge adjacent text nodes left behind in one pass
        if (unwrappedCount > 0)
        {
            DefuddleDom.Normalize(element);
        }
    }

    // Resolves CSS variables in SVG attributes to concrete color values. Outside a browser CSS variables are unavailable, so the
    // colors are inferred from the variable names so SVGs remain legible outside the page.
    private static void ResolveSvgColors(IElement element)
    {
        var svgs = element.QuerySelectorAll("svg").ToList();
        if (svgs.Count == 0)
        {
            return;
        }

        foreach (var svg in svgs)
        {
            var allEls = new List<IElement> { svg };
            allEls.AddRange(svg.QuerySelectorAll("*"));
            foreach (var el in allEls)
            {
                foreach (var attrName in s_svgColorAttrs)
                {
                    var val = el.GetAttribute(attrName);
                    if (
                        string.IsNullOrEmpty(val)
                        || (
                            !val!.Contains("var(", StringComparison.Ordinal)
                            && !val.Contains("light-dark(", StringComparison.Ordinal)
                        )
                    )
                    {
                        continue;
                    }

                    el.SetAttribute(attrName, ResolveVar(val));
                }

                var style = el.GetAttribute("style");
                if (
                    !string.IsNullOrEmpty(style)
                    && (
                        style!.Contains("var(", StringComparison.Ordinal)
                        || style.Contains("light-dark(", StringComparison.Ordinal)
                    )
                )
                {
                    var resolved = UnwrapLightDark(style);
                    resolved = s_cssVarGlobalRegex.Replace(resolved, m => ResolveVar(m.Value));
                    el.SetAttribute("style", resolved);
                }

                ResolveTailwindClasses(el);
            }

            ApplySvgFallbackStyles(svg);
        }
    }

    // Unwraps light-dark(): uses the light-mode value
    private static string UnwrapLightDark(string value) =>
        s_lightDarkRegex.Replace(value, m => m.Groups[1].Value.Trim());

    private static string ResolveVar(string value)
    {
        value = UnwrapLightDark(value);
        if (!value.Contains("var(", StringComparison.Ordinal))
        {
            return value;
        }

        // Parse var(): use CSS fallback value if provided
        var varMatch = s_cssVarRegex.Match(value);
        if (varMatch.Success)
        {
            var fallback = varMatch.Groups[2].Success ? varMatch.Groups[2].Value.Trim() : null;
            if (
                !string.IsNullOrEmpty(fallback)
                && !fallback!.Contains("var(", StringComparison.Ordinal)
            )
            {
                return fallback;
            }

            var name = varMatch.Groups[1].Value.ToLowerInvariant();

            // Try to resolve from Tailwind palette (e.g. --color-amber-600)
            var twMatch = s_tailwindShadeRegex.Match(name);
            if (
                twMatch.Success
                && DefuddleConstants.TailwindColors.TryGetValue(
                    twMatch.Groups[1].Value,
                    out var shades
                )
                && shades.TryGetValue(twMatch.Groups[2].Value, out var hex)
            )
            {
                return hex;
            }

            if (name.EndsWith("-black", StringComparison.Ordinal))
            {
                return "#000";
            }

            if (name.EndsWith("-white", StringComparison.Ordinal))
            {
                return "#fff";
            }

            // Semantic fallbacks
            if (
                name.Contains("background", StringComparison.Ordinal)
                || name.Contains("card", StringComparison.Ordinal)
                || name.Contains("surface", StringComparison.Ordinal)
                || name.Contains("bg", StringComparison.Ordinal)
            )
            {
                return "Canvas";
            }

            if (
                name.Contains("border", StringComparison.Ordinal)
                || name.Contains("divider", StringComparison.Ordinal)
                || name.Contains("separator", StringComparison.Ordinal)
            )
            {
                return "#ccc";
            }

            if (
                name.Contains("muted", StringComparison.Ordinal)
                || name.Contains("subtle", StringComparison.Ordinal)
                || name.Contains("secondary", StringComparison.Ordinal)
                || name.Contains("placeholder", StringComparison.Ordinal)
            )
            {
                return "#888";
            }
        }

        return "currentColor";
    }

    // Checks if an inline style attribute sets a specific CSS property.
    private static bool HasStyleProp(IElement el, string prop)
    {
        var style = el.GetAttribute("style");
        if (string.IsNullOrEmpty(style))
        {
            return false;
        }

        // Match "fill:" but not "fill-opacity:" or "fill-rule:"
        return Regex.IsMatch(
            style,
            @"(?:^|;)\s*" + Regex.Escape(prop) + @"\s*:",
            RegexOptions.None,
            s_timeout
        );
    }

    // Applies fallback fill/stroke to SVG elements that have class attributes but lost their CSS-based styling. Only triggers
    // when at least one filled shape element has a class but no fill, indicating CSS was lost. Elements inside <defs>,
    // <clipPath>, etc. are skipped.
    private static void ApplySvgFallbackStyles(IElement svg)
    {
        if (svg.QuerySelector("style") != null)
        {
            return;
        }

        var allEls = svg.QuerySelectorAll("*").ToList();

        // Only apply fallbacks if at least one filled shape has a class but no fill
        var hasUnstyled = false;
        foreach (var el in allEls)
        {
            var tag = el.LocalName.ToLowerInvariant();
            if (!s_svgFilledTags.Contains(tag))
            {
                continue;
            }

            if (string.IsNullOrEmpty(el.GetAttribute("class")))
            {
                continue;
            }

            if (el.Closest(SvgNonRenderedAncestor) != null)
            {
                continue;
            }

            if (el.HasAttribute("fill") || HasStyleProp(el, "fill"))
            {
                continue;
            }

            hasUnstyled = true;
            break;
        }

        if (!hasUnstyled)
        {
            return;
        }

        foreach (var el in allEls)
        {
            var tag = el.LocalName.ToLowerInvariant();
            var isFilled = s_svgFilledTags.Contains(tag);
            var isStroke = s_svgStrokeTags.Contains(tag);
            var isText = s_svgTextTags.Contains(tag);
            if (!isFilled && !isStroke && !isText)
            {
                continue;
            }

            if (string.IsNullOrEmpty(el.GetAttribute("class")))
            {
                continue;
            }

            if (el.Closest(SvgNonRenderedAncestor) != null)
            {
                continue;
            }

            if (isText)
            {
                if (!el.HasAttribute("fill") && !HasStyleProp(el, "fill"))
                {
                    el.SetAttribute("fill", "currentColor");
                }

                continue;
            }

            var hasFill = el.HasAttribute("fill") && el.GetAttribute("fill") != "none";
            var hasStrokeAttr = el.HasAttribute("stroke") || HasStyleProp(el, "stroke");
            if (isFilled && !el.HasAttribute("fill") && !HasStyleProp(el, "fill"))
            {
                el.SetAttribute("fill", "none");
            }

            if (!hasStrokeAttr)
            {
                if (isStroke)
                {
                    el.SetAttribute("stroke", "currentColor");
                    if (!el.HasAttribute("stroke-opacity"))
                    {
                        el.SetAttribute("stroke-opacity", GridlineStrokeOpacity);
                    }
                }
                else if (isFilled && !hasFill)
                {
                    var d = el.GetAttribute("d") ?? string.Empty;
                    var isClosed = s_closedPathRegex.IsMatch(d.Trim());
                    if (!isClosed)
                    {
                        el.SetAttribute("stroke", "currentColor");
                    }
                }
            }
        }
    }

    private static void ResolveTailwindClasses(IElement el)
    {
        var className = el.GetAttribute("class");
        if (string.IsNullOrEmpty(className))
        {
            return;
        }

        var tokens = s_whitespaceRegex.Split(className);
        var keep = new List<string>();
        var styles = new List<string>();
        foreach (var token in tokens)
        {
            var match = DefuddleConstants.TwColorClassRegex.Match(token);
            if (match.Success)
            {
                var prop = match.Groups[1].Value;
                if (
                    DefuddleConstants.TailwindColors.TryGetValue(
                        match.Groups[2].Value,
                        out var shades
                    ) && shades.TryGetValue(match.Groups[3].Value, out var hex)
                )
                {
                    if (match.Groups[4].Success && match.Groups[4].Value.Length > 0)
                    {
                        var a =
                            int.Parse(match.Groups[4].Value, CultureInfo.InvariantCulture) / 100.0;
                        var r = Convert.ToInt32(hex.Substring(1, 2), 16);
                        var g = Convert.ToInt32(hex.Substring(3, 2), 16);
                        var b = Convert.ToInt32(hex.Substring(5, 2), 16);
                        el.SetAttribute(
                            prop,
                            FormattableString.Invariant($"rgba({r},{g},{b},{a})")
                        );
                    }
                    else
                    {
                        el.SetAttribute(prop, hex);
                    }

                    continue;
                }
            }

            match = DefuddleConstants.TwSpecialClassRegex.Match(token);
            if (match.Success)
            {
                el.SetAttribute(
                    match.Groups[1].Value,
                    DefuddleConstants.TailwindSpecial[match.Groups[2].Value]
                );
                continue;
            }

            match = DefuddleConstants.TwArbitraryRegex.Match(token);
            if (match.Success)
            {
                var value = match.Groups[1].Value;
                if (
                    !value.StartsWith("#", StringComparison.Ordinal)
                    && !value.StartsWith("rgb", StringComparison.Ordinal)
                    && !value.StartsWith("hsl", StringComparison.Ordinal)
                )
                {
                    styles.Add("font-size:" + value);
                    continue;
                }
            }

            switch (token)
            {
                case "font-semibold":
                    styles.Add("font-weight:600");
                    continue;
                case "font-bold":
                    styles.Add("font-weight:700");
                    continue;
                case "font-medium":
                    styles.Add("font-weight:500");
                    continue;
                case "font-mono":
                    styles.Add("font-family:monospace");
                    continue;
            }

            keep.Add(token);
        }

        if (keep.Count == tokens.Length)
        {
            return; // nothing changed
        }

        if (keep.Count > 0)
        {
            el.SetAttribute("class", string.Join(" ", keep));
        }
        else
        {
            el.RemoveAttribute("class");
        }

        if (styles.Count > 0)
        {
            var existing = el.GetAttribute("style") ?? string.Empty;
            var sep =
                existing.Length > 0 && !existing.EndsWith(";", StringComparison.Ordinal)
                    ? ";"
                    : string.Empty;
            el.SetAttribute("style", existing + sep + string.Join(";", styles));
        }
    }

    // Standardized footnote reference (<sup id="fnref:N">) produced by standardizeFootnotes, which runs earlier in the
    // pipeline. These markers attach to the preceding word.
    private static bool IsFootnoteRef(INode node) =>
        node is IElement el
        && el.LocalName.ToLowerInvariant() == "sup"
        && (el.GetAttribute("id") ?? string.Empty).StartsWith("fnref:", StringComparison.Ordinal);

    // sub/sup/code sit tight against neighbours (H<sub>2</sub>O, 10<sup>n</sup>, inline code). The space-insertion pass below
    // recovers gaps lost when spans are stripped; these tags never wanted that separator. Footnote <sup id="fnref:N"> is not
    // tight: those hug the preceding word via IsFootnoteRef, but following prose still needs a separator.
    private static bool IsTightInline(INode node) =>
        node is IElement el
        && s_tightInline.Contains(el.LocalName.ToLowerInvariant())
        && !IsFootnoteRef(node);

    private static int MoveWhitespaceOutside(INode node, IDocument doc, bool leading)
    {
        var child = leading ? node.FirstChild : node.LastChild;
        if (child == null || !IsText(child))
        {
            return 0;
        }

        var text = child.TextContent ?? string.Empty;
        var trimmed = leading
            ? s_leadingSpaceRegex.Replace(text, string.Empty)
            : s_trailingSpaceRegex.Replace(text, string.Empty);
        if (trimmed == text || node.Parent == null)
        {
            return 0;
        }

        child.TextContent = trimmed;

        // Ensure a space exists on the outside
        var neighbor = leading ? DefuddleDom.PreviousSibling(node) : DefuddleDom.NextSibling(node);
        var neighborHasSpace =
            neighbor != null
            && IsText(neighbor)
            && (
                leading
                    ? (neighbor.TextContent ?? string.Empty).EndsWith(" ", StringComparison.Ordinal)
                    : (neighbor.TextContent ?? string.Empty).StartsWith(
                        " ",
                        StringComparison.Ordinal
                    )
            );
        if (!neighborHasSpace)
        {
            var insertBefore = leading ? node : DefuddleDom.NextSibling(node);
            node.Parent.InsertBefore(doc.CreateTextNode(" "), insertBefore);
        }

        return 1;
    }

    // French typography puts a space before ? ! : ; so the space must not be collapsed into the punctuation for French
    // documents.
    private static bool KeepsSpaceBeforeHighPunctuation(string? language) =>
        s_frenchLanguageRegex.IsMatch((language ?? string.Empty).TrimJs());

    private static void RemoveEmptyLines(
        IElement element,
        IDocument doc,
        bool keepSpaceBeforeHighPunctuation = false
    )
    {
        var spaceBeforePunctuation = keepSpaceBeforeHighPunctuation
            ? s_spaceBeforeLowPunctuationRegex
            : s_spaceBeforePunctuationRegex;

        // First pass: remove empty text nodes
        void RemoveEmptyTextNodes(INode node)
        {
            // Skip if inside pre or code
            if (node is IElement el)
            {
                var tag = el.LocalName.ToLowerInvariant();
                if (tag == "pre" || tag == "code")
                {
                    return;
                }
            }

            // Process children first (depth-first)
            foreach (var child in node.ChildNodes.ToList())
            {
                RemoveEmptyTextNodes(child);
            }

            // Then handle this node
            if (IsText(node))
            {
                var text = node.TextContent ?? string.Empty;

                // If it's completely empty or just zero-width/invisible characters, remove it. Preserve nodes with regular
                // spaces or &nbsp; as they may separate words
                if (text.Length == 0 || s_invisibleOnlyRegex.IsMatch(text))
                {
                    node.Parent?.RemoveChild(node);
                }
                else
                {
                    // Clean up the text content while preserving important spaces
                    var newText = s_newlinesRegex.Replace(text, " "); // Newlines -> spaces
                    newText = s_tabsRegex.Replace(newText, " "); // Tabs -> spaces
                    newText = s_manySpacesRegex.Replace(newText, " "); // 2+ spaces -> 1 space
                    newText = s_onlySpacesRegex.Replace(newText, " "); // Multiple spaces between elements -> single space
                    newText = spaceBeforePunctuation.Replace(newText, "$1"); // Remove spaces before punctuation

                    // Clean up zero-width characters (except ZWNJ ‌ used in Farsi) and multiple non-breaking spaces
                    newText = s_zeroWidthRegex.Replace(newText, string.Empty);
                    newText = s_manyNbspRegex.Replace(newText, " "); // Multiple &nbsp; -> single &nbsp;
                    if (newText != text)
                    {
                        node.TextContent = newText;
                    }
                }
            }
        }

        // Second pass: clean up empty elements and normalize spacing
        void CleanupEmptyElements(INode node)
        {
            if (node is not IElement el)
            {
                return;
            }

            // Skip pre and code elements
            var tag = el.LocalName.ToLowerInvariant();
            if (tag == "pre" || tag == "code")
            {
                return;
            }

            // Process children first (depth-first)
            foreach (var child in el.ChildNodes.OfType<IElement>().ToList())
            {
                CleanupEmptyElements(child);
            }

            // Combine adjacent text nodes
            DefuddleDom.Normalize(el);

            // Computed styles are unavailable outside a browser, so no element is a block element here, as with linkedom.
            const bool isBlockElement = false;

            // Remove whitespace-only text nodes at start/end
            var whitespacePattern = isBlockElement
                ? s_blockWhitespaceRegex
                : s_inlineWhitespaceRegex;
            while (
                el.FirstChild != null
                && IsText(el.FirstChild)
                && whitespacePattern.IsMatch(el.FirstChild.TextContent ?? string.Empty)
            )
            {
                el.RemoveChild(el.FirstChild);
            }

            while (
                el.LastChild != null
                && IsText(el.LastChild)
                && whitespacePattern.IsMatch(el.LastChild.TextContent ?? string.Empty)
            )
            {
                el.RemoveChild(el.LastChild);
            }

            // For inline elements, move leading/trailing spaces outside the element
            if (
                !isBlockElement
                && DefuddleConstants.InlineElements.Contains(tag)
                && el.Parent != null
            )
            {
                MoveWhitespaceOutside(el, doc, leading: true);
                MoveWhitespaceOutside(el, doc, leading: false);
            }

            // Ensure there's a space between inline elements if needed
            if (!isBlockElement)
            {
                var children = el.ChildNodes.ToList();
                var separated = new HashSet<INode>();
                for (var i = 0; i < children.Count - 1; i++)
                {
                    var current = children[i];
                    var next = children[i + 1];

                    // Only add space between elements or between element and text
                    if (current is IElement || next is IElement)
                    {
                        // sub/sup/code never take an inserted separator
                        if (IsTightInline(current) || IsTightInline(next))
                        {
                            continue;
                        }

                        var nextContent = next.TextContent ?? string.Empty;
                        var currentContent = current.TextContent ?? string.Empty;

                        // Don't add space if:
                        // 1. Next is a footnote reference: markers hug the preceding word
                        // 2. Next content starts with punctuation, a closing quote or bracket, or a dash
                        // 3. Current content ends with punctuation, an opening quote or bracket, or a dash
                        // 4. There's already a space
                        var nextIsFootnoteRef = IsFootnoteRef(next);
                        var nextStartsWithPunctuation = s_startsWithPunctuationRegex.IsMatch(
                            nextContent
                        );
                        var currentEndsWithPunctuation = s_endsWithPunctuationRegex.IsMatch(
                            currentContent
                        );
                        var hasSpace =
                            (
                                IsText(current)
                                && currentContent.EndsWith(" ", StringComparison.Ordinal)
                            )
                            || (
                                IsText(next)
                                && nextContent.StartsWith(" ", StringComparison.Ordinal)
                            );

                        // Only add space if none of the above conditions are true
                        if (
                            !nextIsFootnoteRef
                            && !nextStartsWithPunctuation
                            && !currentEndsWithPunctuation
                            && !hasSpace
                        )
                        {
                            if (children.Count < BulkSiblingThreshold)
                            {
                                el.InsertBefore(doc.CreateTextNode(" "), next);
                            }
                            else
                            {
                                separated.Add(next);
                            }
                        }
                    }
                }

                // Inserting the separators one at a time is quadratic on a parent with many children.
                if (separated.Count > 0)
                {
                    DefuddleDom.RebuildChildren(
                        el,
                        children.SelectMany(child =>
                            separated.Contains(child)
                                ? new[] { doc.CreateTextNode(" "), child }
                                : [child]
                        )
                    );
                }
            }
        }

        // Run both passes
        RemoveEmptyTextNodes(element);
        CleanupEmptyElements(element);
    }

    private static void StandardizeElements(
        IElement element,
        IDocument doc,
        Dictionary<string, double>? profile = null
    )
    {
        void Step(string name, Action action) => Measure(profile, "se:" + name, action);

        // Wrap raw $...$ and $$...$$ LaTeX delimiters in <math> elements so the math rules below can process them. Only
        // fires when MathJax/KaTeX scripts are present but haven't rendered (no JS execution).
        Step("wrapRawLatexDelimiters", () => DefuddleMathBase.WrapRawLatexDelimiters(element, doc));

        // Convert images from LaTeX rendering services into <math> elements.
        Step("convertLatexImages", () => ConvertLatexImages(element, doc));

        // Convert elements based on standardization rules
        foreach (var rule in s_elementStandardizationRules)
        {
            var selectorKey = rule.Selector.Substring(0, Math.Min(30, rule.Selector.Length));
            Step(selectorKey, () => ApplyRule(element, doc, rule));
        }

        // Fix invalid <code><pre> nesting left by sites that wrap <pre> in an outer <code> as a highlight container. After
        // codeBlockRules transforms the inner <pre>, the outer <code> still wraps it, producing
        // <code><pre><code>...</code></pre></code> instead of the standard <pre><code>...</code></pre>.
        foreach (var pre in element.QuerySelectorAll("code > pre").ToList())
        {
            var outerCode = pre.ParentElement;
            if (outerCode == null || outerCode.TagName != "CODE")
            {
                continue;
            }

            ReplaceWith(outerCode, pre);
        }

        // arXiv LaTeXML: Convert equation tables to <math> elements before attribute stripping
        foreach (
            var table in element
                .QuerySelectorAll(
                    "table.ltx_equation, table.ltx_eqn_table, table.ltx_equationgroup"
                )
                .ToList()
        )
        {
            var mathElements = table.QuerySelectorAll("math").ToList();
            if (mathElements.Count == 0)
            {
                continue;
            }

            var fragment = table.Owner!.CreateDocumentFragment();
            foreach (var mathEl in mathElements)
            {
                // Extract LaTeX from alttext or annotation
                var alttext = mathEl.GetAttribute("alttext");
                var annotation = mathEl.QuerySelector("annotation[encoding=\"application/x-tex\"]");
                var latex = !string.IsNullOrEmpty(alttext)
                    ? alttext!
                    : annotation?.TextContent.Trim() ?? string.Empty;
                if (latex.Length == 0)
                {
                    continue;
                }

                var isBlock =
                    mathEl.GetAttribute("display") == "block"
                    || table.ClassList.Contains("ltx_equation")
                    || table.ClassList.Contains("ltx_equationgroup");
                var cleanMath = (IElement)mathEl.Clone(true);
                cleanMath.SetAttribute("xmlns", "http://www.w3.org/1998/Math/MathML");
                cleanMath.SetAttribute("display", isBlock ? "block" : "inline");
                cleanMath.SetAttribute("data-latex", latex);
                if (!HasPresentationalMathContent(cleanMath))
                {
                    cleanMath.TextContent = latex;
                }

                DefuddleDom.AppendToFragment(fragment, cleanMath);
            }

            if (fragment.ChildNodes.Length > 0)
            {
                ReplaceWith(table, fragment);
            }
        }

        // arXiv LaTeXML: Remove hidden ltx_note_outer spans (CSS display:none on arxiv.org). These contain duplicated footnote
        // marks and "footnotemark:" text
        foreach (var outer in element.QuerySelectorAll("span.ltx_note_outer").ToList())
        {
            outer.Remove();
        }

        // arXiv LaTeXML: Unwrap ltx_ref_tag spans so cross-reference numbers are preserved. These spans get stripped to bare
        // spans during attribute stripping, then unwrapped, but their parent <a> links get removed by the exact selector
        // a[href^="#"][class*="ref" i]. Fix by unwrapping the link and keeping the text inline.
        foreach (var link in element.QuerySelectorAll("a.ltx_ref").ToList())
        {
            var refTag = link.QuerySelector("span.ltx_ref_tag, span.ltx_text.ltx_ref_tag");
            if (refTag != null)
            {
                // Replace the link with just the text content
                ReplaceWith(link, doc.CreateTextNode(link.TextContent));
            }
        }

        // Remove tables with no text and no media in any cell
        foreach (var table in element.QuerySelectorAll("table").ToList())
        {
            if (table.Parent == null)
            {
                continue;
            }

            var cells = table.QuerySelectorAll("td, th").ToList();
            if (
                cells.Count > 0
                && cells.All(cell => cell.TextContent.Trim().Length == 0)
                && table.QuerySelector("img, picture, video, audio, iframe, svg, math") == null
            )
            {
                table.Remove();
            }
        }

        // Unwrap single-column layout tables (used for styling/positioning, not data)
        foreach (var table in element.QuerySelectorAll("table").ToList())
        {
            if (table.Parent == null)
            {
                continue;
            }

            var directCells = table
                .QuerySelectorAll("td, th")
                .Where(cell => DefuddleDom.IsDirectTableChild(cell, table))
                .ToList();

            // Skip data tables that have direct header cells
            if (directCells.Any(cell => cell.TagName == "TH"))
            {
                continue;
            }

            var directRows = table
                .QuerySelectorAll("tr")
                .Where(row => DefuddleDom.IsDirectTableChild(row, table))
                .ToList();
            if (directRows.Count == 0)
            {
                continue;
            }

            // Check that every row has at most one direct cell
            var isSingleColumn = directRows.All(tr =>
                directCells.Count(cell => ReferenceEquals(cell.Parent, tr)) <= 1
            );
            if (!isSingleColumn)
            {
                continue;
            }

            var fragment = table.Owner!.CreateDocumentFragment();
            foreach (var cell in directCells)
            {
                DefuddleDom.MoveChildren(cell, fragment);
            }

            ReplaceWith(table, fragment);
        }

        // Add controls to video elements that don't have them
        foreach (var el in element.QuerySelectorAll("video:not([controls])").ToList())
        {
            el.SetAttribute("controls", string.Empty);
        }

        // Convert lite-youtube elements
        foreach (var el in element.QuerySelectorAll("lite-youtube").ToList())
        {
            var videoId = el.GetAttribute("videoid");
            if (string.IsNullOrEmpty(videoId))
            {
                continue;
            }

            var iframe = doc.CreateElement("iframe");
            iframe.SetAttribute("width", "560");
            iframe.SetAttribute("height", "315");
            iframe.SetAttribute("src", "https://www.youtube.com/embed/" + videoId);
            iframe.SetAttribute(
                "title",
                el.GetAttribute("videotitle") is { Length: > 0 } videoTitle
                    ? videoTitle
                    : "YouTube video player"
            );
            iframe.SetAttribute("frameborder", "0");
            iframe.SetAttribute(
                "allow",
                "accelerometer; autoplay; clipboard-write; encrypted-media; gyroscope; picture-in-picture; web-share"
            );
            iframe.SetAttribute("allowfullscreen", string.Empty);
            ReplaceWith(el, iframe);
        }

        // Verso (Lean docs) emits many adjacent command/output blocks. Merge contiguous transformed blocks back into one
        // readable block.
        MergeAdjacentVersoCodeBlocks(element);
    }

    // Converts images from LaTeX rendering services into <math> elements. Uses URL-based heuristics (not domain allowlists)
    // to detect encoded LaTeX, then falls back to alt text containing LaTeX commands.
    private static void ConvertLatexImages(IElement element, IDocument doc)
    {
        foreach (var img in element.QuerySelectorAll("img[src]").ToList())
        {
            var src = img.GetAttribute("src");
            if (string.IsNullOrEmpty(src))
            {
                continue;
            }

            var latex = DefuddleMathBase.ExtractLatexFromImageSrc(src!);

            // Fall back to alt text if it contains LaTeX commands
            if (string.IsNullOrEmpty(latex))
            {
                var alt = img.GetAttribute("alt") ?? string.Empty;
                if (DefuddleMathBase.LooksLikeLatexRe.IsMatch(alt))
                {
                    latex = alt;
                }
            }

            if (string.IsNullOrEmpty(latex))
            {
                continue;
            }

            var isBlock =
                s_beginRegex.IsMatch(latex!)
                || (
                    img.ParentElement?.LocalName.ToLowerInvariant() == "p"
                    && img.ParentElement.ChildNodes.Length == 1
                );
            var mathEl = DefuddleMath.CreateCleanMathEl(null, latex, isBlock, doc);
            ReplaceWith(img, mathEl);
        }
    }

    private static void ApplyRule(IElement element, IDocument doc, ElementStandardizationRule rule)
    {
        if (rule.FastCheck != null && element.QuerySelector(rule.FastCheck) == null)
        {
            return;
        }

        List<IElement> elements;
        try
        {
            elements = element.QuerySelectorAll(rule.Selector).ToList();
        }
        catch (DomException)
        {
            // Skip the rule gracefully when the selector is not supported.
            return;
        }

        foreach (var el in elements)
        {
            // A previous transform in this rule may have detached the element.
            if (el.Parent == null)
            {
                continue;
            }

            // If there's a transform function, use it to create the new element
            var transformed = rule.Transform(el, doc);
            ReplaceWith(el, transformed);
        }
    }

    private static bool HasPresentationalMathContent(IElement mathEl)
    {
        static bool IsPresentationalNode(INode node)
        {
            if (IsText(node))
            {
                return node.TextContent.Trim().Length > 0;
            }

            if (node is not IElement el)
            {
                return false;
            }

            var tag = el.LocalName.ToLowerInvariant();
            if (tag == "annotation" || tag == "annotation-xml")
            {
                return false;
            }

            if (tag == "semantics")
            {
                return el.ChildNodes.Any(IsPresentationalNode);
            }

            return true;
        }

        return mathEl.ChildNodes.Any(IsPresentationalNode);
    }

    private static void MergeAdjacentVersoCodeBlocks(IElement root)
    {
        static IElement? GetCodeNode(IElement pre)
        {
            IElement? code = null;
            foreach (var child in pre.Children)
            {
                if (child.LocalName.ToLowerInvariant() != "code")
                {
                    return null;
                }

                if (code != null)
                {
                    return null;
                }

                code = child;
            }

            return code;
        }

        static string GetLanguage(IElement code)
        {
            var dataLang = (code.GetAttribute("data-lang") ?? string.Empty).ToLowerInvariant();
            if (dataLang.Length > 0)
            {
                return dataLang;
            }

            var match = s_versoLanguageRegex.Match(code.GetAttribute("class") ?? string.Empty);
            return match.Success ? match.Groups[1].Value.ToLowerInvariant() : string.Empty;
        }

        // Only visit parents of verso code blocks, not every element in the tree
        var parents = new List<IElement>();
        foreach (var candidate in root.QuerySelectorAll("pre[data-verso-code=\"true\"]"))
        {
            var parent = candidate.ParentElement;
            if (parent != null && !parents.Any(p => ReferenceEquals(p, parent)))
            {
                parents.Add(parent);
            }
        }

        foreach (var container in parents)
        {
            var children = container.ChildNodes.ToList();
            for (var i = 0; i < children.Count; i++)
            {
                if (
                    children[i] is not IElement startNode
                    || startNode.LocalName.ToLowerInvariant() != "pre"
                )
                {
                    continue;
                }

                if (startNode.GetAttribute("data-verso-code") != "true")
                {
                    continue;
                }

                var startCode = GetCodeNode(startNode);
                if (startCode == null)
                {
                    continue;
                }

                var language = GetLanguage(startCode);
                if (language != "lean" && language != "lean4")
                {
                    continue;
                }

                var run = new List<(IElement Pre, IElement Code)> { (startNode, startCode) };
                var betweenWhitespace = new List<INode>();
                var j = i + 1;
                while (j < children.Count)
                {
                    var node = children[j];
                    if (IsText(node) && node.TextContent.Trim().Length == 0)
                    {
                        betweenWhitespace.Add(node);
                        j++;
                        continue;
                    }

                    if (node is not IElement pre || pre.LocalName.ToLowerInvariant() != "pre")
                    {
                        break;
                    }

                    if (pre.GetAttribute("data-verso-code") != "true")
                    {
                        break;
                    }

                    var code = GetCodeNode(pre);
                    if (code == null || GetLanguage(code) != language)
                    {
                        break;
                    }

                    run.Add((pre, code));
                    j++;
                }

                if (run.Count <= 1)
                {
                    continue;
                }

                var merged = string.Join(
                    "\n",
                    run.Select(r =>
                        s_trailingNewlineRegex.Replace(r.Code.TextContent, string.Empty)
                    )
                );
                merged = s_manyNewlinesRegex.Replace(merged, "\n\n");
                merged = s_edgeNewlinesRegex.Replace(merged, string.Empty);
                startCode.TextContent = merged;
                for (var k = 1; k < run.Count; k++)
                {
                    run[k].Pre.Remove();
                }

                foreach (var node in betweenWhitespace)
                {
                    node.Parent?.RemoveChild(node);
                }

                // Continue scanning after the merged run.
                i = j - 1;
            }
        }
    }

    private static void FlattenWrapperElements(IElement element, IDocument doc)
    {
        // Checks if an element directly contains inline content. This helps prevent unwrapping divs that visually act as
        // paragraphs.
        static bool HasDirectInlineContent(IElement el)
        {
            foreach (var child in el.ChildNodes)
            {
                // Check for non-empty text nodes
                if (IsText(child) && child.TextContent.Trim().Length > 0)
                {
                    return true;
                }

                // Check for element nodes that are considered inline
                if (
                    child is IElement childElement
                    && DefuddleConstants.InlineElements.Contains(
                        childElement.LocalName.ToLowerInvariant()
                    )
                )
                {
                    return true;
                }
            }

            return false;
        }

        static bool HasSemanticClass(IElement el)
        {
            var className = DefuddleDom.GetClassName(el);
            return className.Length > 0
                && s_semanticClassRegex.IsMatch(className.ToLowerInvariant());
        }

        static bool ShouldPreserveElement(IElement el)
        {
            var tagName = el.LocalName.ToLowerInvariant();

            // Preserve SVG elements and all their children
            if (IsSvgElement(el))
            {
                return true;
            }

            // Check if element should be preserved
            if (DefuddleConstants.PreserveElements.Contains(tagName))
            {
                return true;
            }

            // Preserve callout structure (div.callout[data-callout] and children)
            if (
                !string.IsNullOrEmpty(el.GetAttribute("data-callout"))
                || el.Closest("[data-callout]") != null
            )
            {
                return true;
            }

            // Check for semantic roles
            var role = el.GetAttribute("role");
            if (
                !string.IsNullOrEmpty(role)
                && (
                    role == "article"
                    || role == "main"
                    || role == "navigation"
                    || role == "banner"
                    || role == "contentinfo"
                )
            )
            {
                return true;
            }

            // Check for semantic classes
            if (HasSemanticClass(el))
            {
                return true;
            }

            // Check if element contains mixed content types that should be preserved
            foreach (var node in el.ChildNodes)
            {
                if (
                    node is IElement child
                    && (
                        DefuddleConstants.PreserveElements.Contains(
                            child.LocalName.ToLowerInvariant()
                        )
                        || child.GetAttribute("role") == "article"
                        || HasSemanticClass(child)
                    )
                )
                {
                    return true;
                }
            }

            return false;
        }

        // Replaces the element with its children
        static void ReplaceWithChildren(IElement el)
        {
            // Moving the children one by one into the parent is linear. Collecting them in a fragment and replacing the
            // element with it costs time proportional to the number of siblings for every element, which is quadratic on
            // a page with many sibling divs.
            var parent = el.Parent;
            if (parent == null)
            {
                return;
            }

            while (el.FirstChild != null)
            {
                parent.InsertBefore(el.FirstChild, el);
            }

            parent.RemoveChild(el);
        }

        // Processes a single element. With deferred set, the change to the element's place among its siblings is recorded there
        // and applied later in one pass.
        bool ProcessElement(IElement el, Dictionary<INode, List<INode>?>? deferred = null)
        {
            void Remove()
            {
                if (deferred != null)
                {
                    deferred[el] = [];
                }
                else
                {
                    el.Remove();
                }
            }

            void Unwrap()
            {
                if (deferred == null)
                {
                    ReplaceWithChildren(el);
                    return;
                }

                // The children stay in the element until the rebuild, which takes them from there.
                deferred[el] = null;
            }

            void Replace(INode replacement)
            {
                if (deferred == null)
                {
                    ReplaceWith(el, replacement);
                    return;
                }

                replacement.Parent?.RemoveChild(replacement);
                deferred[el] = [replacement];
            }

            // Skip processing if element has been removed or should be preserved
            if (el.Parent == null || ShouldPreserveElement(el))
            {
                return false;
            }

            var tagName = el.LocalName.ToLowerInvariant();

            // Case 1: Element is truly empty (no text content, no child elements) and not self-closing
            if (
                !DefuddleConstants.AllowedEmptyElements.Contains(tagName)
                && el.Children.Length == 0
                && el.TextContent.Trim().Length == 0
            )
            {
                Remove();
                return true;
            }

            // Case 2: Top-level element - be more aggressive
            if (ReferenceEquals(el.ParentElement, element))
            {
                var hasChildElement = false;
                var hasInlineChild = false;
                foreach (var child in el.ChildNodes)
                {
                    if (child is not IElement childElement)
                    {
                        continue;
                    }

                    hasChildElement = true;
                    if (
                        DefuddleConstants.InlineElements.Contains(
                            childElement.LocalName.ToLowerInvariant()
                        )
                    )
                    {
                        hasInlineChild = true;
                        break;
                    }
                }

                var hasOnlyBlockElements = hasChildElement && !hasInlineChild;
                if (hasOnlyBlockElements)
                {
                    Unwrap();
                    return true;
                }
            }

            // Case 3: Wrapper element - merge up aggressively
            if (!HasDirectInlineContent(el))
            {
                Unwrap();
                return true;
            }

            // Case 4: Element only contains text and/or inline elements - convert to paragraph
            var childNodes = el.ChildNodes;
            var hasOnlyInlineOrText =
                childNodes.Length > 0
                && childNodes.All(child =>
                    IsText(child)
                    || (
                        child is IElement childElement
                        && DefuddleConstants.InlineElements.Contains(
                            childElement.LocalName.ToLowerInvariant()
                        )
                    )
                );
            if (hasOnlyInlineOrText && el.TextContent.Trim().Length > 0)
            {
                var p = doc.CreateElement("p");

                // Move all children (including inline tags like <font>) to the new <p>
                while (el.FirstChild != null)
                {
                    p.AppendChild(el.FirstChild);
                }

                Replace(p);
                return true;
            }

            // Case 5: Element has single child - unwrap only if child is block-level
            if (el.Children.Length == 1)
            {
                var child = el.FirstElementChild!;
                var childTag = child.LocalName.ToLowerInvariant();

                // Only unwrap if the single child is a block element and not preserved
                if (
                    DefuddleConstants.BlockElementsSet.Contains(childTag)
                    && !ShouldPreserveElement(child)
                )
                {
                    Replace(child);
                    return true;
                }
            }

            return false;
        }

        // .NET-only, no upstream counterpart. The deferred edits of the parent of an element, when that parent has many children. Null when the element is
        // edited in place.
        static Dictionary<INode, List<INode>?>? DeferredFor(
            IElement el,
            Dictionary<INode, Dictionary<INode, List<INode>?>> edits
        )
        {
            var parent = el.Parent;
            if (parent == null)
            {
                return null;
            }

            if (edits.TryGetValue(parent, out var deferred))
            {
                return deferred;
            }

            if (parent.ChildNodes.Length < BulkSiblingThreshold)
            {
                return null;
            }

            return edits[parent] = [];
        }

        // .NET-only, no upstream counterpart. Rebuilds each parent's child list once, innermost parent first, so that an unwrapped element hands over its final
        // children.
        static void ApplyDeferred(Dictionary<INode, Dictionary<INode, List<INode>?>> edits)
        {
            foreach (
                var (parent, deferred) in edits.OrderByDescending(entry =>
                {
                    var depth = 0;
                    for (var node = entry.Key.Parent; node != null; node = node.Parent)
                    {
                        depth++;
                    }

                    return depth;
                })
            )
            {
                DefuddleDom.RebuildChildren(
                    parent,
                    parent
                        .ChildNodes.ToList()
                        .SelectMany(child =>
                            deferred.TryGetValue(child, out var replacement)
                                ? replacement ?? child.ChildNodes.ToList()
                                : [child]
                        )
                );
            }

            edits.Clear();
        }

        // First pass: Process top-level wrapper elements
        bool ProcessTopLevelElements()
        {
            var topElements = element
                .Children.Where(el =>
                    DefuddleConstants.BlockElementsSet.Contains(el.LocalName.ToLowerInvariant())
                )
                .ToList();
            var modified = false;
            var edits = new Dictionary<INode, Dictionary<INode, List<INode>?>>();
            foreach (var el in topElements)
            {
                if (ProcessElement(el, DeferredFor(el, edits)))
                {
                    modified = true;
                }
            }

            ApplyDeferred(edits);
            return modified;
        }

        // Counts nesting depth
        static int GetDepth(IElement el)
        {
            var depth = 0;
            var parent = el.ParentElement;
            while (parent != null)
            {
                if (
                    DefuddleConstants.BlockElementsSet.Contains(parent.LocalName.ToLowerInvariant())
                )
                {
                    depth++;
                }

                parent = parent.ParentElement;
            }

            return depth;
        }

        // Second pass: Process remaining wrapper elements from deepest to shallowest
        bool ProcessRemainingElements()
        {
            var levels = element
                .QuerySelectorAll(DefuddleConstants.BlockElementsSelector)
                .GroupBy(GetDepth)
                .OrderByDescending(level => level.Key);
            var modified = false;
            var edits = new Dictionary<INode, Dictionary<INode, List<INode>?>>();
            foreach (var level in levels)
            {
                // An element is never an ancestor of another one of the same depth, so the edits of a level do not depend on
                // each other. The next level reads the rebuilt child lists.
                foreach (var el in level.ToList())
                {
                    if (ProcessElement(el, DeferredFor(el, edits)))
                    {
                        modified = true;
                    }
                }

                ApplyDeferred(edits);
            }

            return modified;
        }

        // Final cleanup pass - aggressively flatten remaining wrapper elements
        bool FinalCleanup()
        {
            var remainingElements = element
                .QuerySelectorAll(DefuddleConstants.BlockElementsSelector)
                .ToList();
            var modified = false;
            var edits = new Dictionary<INode, Dictionary<INode, List<INode>?>>();
            foreach (var el in remainingElements)
            {
                // Check if element only contains paragraphs
                var children = el.Children;
                var onlyParagraphs =
                    children.Length > 0
                    && children.All(child => child.LocalName.ToLowerInvariant() == "p");

                // Unwrap if it only contains paragraphs OR is a non-preserved wrapper element
                if (onlyParagraphs || (!ShouldPreserveElement(el) && !HasDirectInlineContent(el)))
                {
                    // Deferring is the same as editing in place because the checks above read only the element and its
                    // children, and the one ancestor check (data-callout) never matches an element that gets unwrapped.
                    var deferred = DeferredFor(el, edits);
                    if (deferred != null)
                    {
                        deferred[el] = null;
                    }
                    else
                    {
                        ReplaceWithChildren(el);
                    }

                    modified = true;
                }
            }

            ApplyDeferred(edits);
            return modified;
        }

        // Execute all passes until no more changes
        bool keepProcessing;
        do
        {
            keepProcessing = false;
            if (ProcessTopLevelElements())
            {
                keepProcessing = true;
            }

            if (ProcessRemainingElements())
            {
                keepProcessing = true;
            }

            if (FinalCleanup())
            {
                keepProcessing = true;
            }
        } while (keepProcessing);
    }

    // Keep the extractor's own class tokens and drop the page's. Returns the new attribute value, or an empty string when
    // nothing survives.
    private static string FilterExtractorClasses(string value) =>
        string.Join(
            " ",
            value
                .Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)
                .Where(DefuddleComments.IsExtractorClass)
        );

    private static bool IsSvgElement(IElement element) =>
        element.Closest("svg") != null || element.NamespaceUri == "http://www.w3.org/2000/svg";

    // Strips attributes that carry no meaning once the page's CSS is gone. With extractorOutput set (HTML built by a site
    // extractor) only the classes the extractor itself emits are kept (see IsExtractorClass).
    private static void StripUnwantedAttributes(
        IElement element,
        bool debug,
        bool extractorOutput = false
    )
    {
        void ProcessElement(IElement el)
        {
            // SVG elements: preserve all rendering attributes but strip class (CSS is no longer available, so classes serve no
            // purpose)
            if (IsSvgElement(el))
            {
                if (!debug && el.HasAttribute("class"))
                {
                    el.RemoveAttribute("class");
                }

                return;
            }

            var tag = el.LocalName.ToLowerInvariant();
            foreach (var attr in el.Attributes.ToList())
            {
                var attrName = attr.Name.ToLowerInvariant();
                var attrValue = attr.Value;

                // Special cases for preserving specific attributes
                if (
                    (
                        attrName == "id"
                        && (
                            attrValue.StartsWith("fnref:", StringComparison.Ordinal) // Footnote reference
                            || attrValue.StartsWith("fn:", StringComparison.Ordinal) // Footnote content
                            || attrValue == "footnotes" // Footnotes container
                        )
                    )
                    // Preserve code block language classes, footnote backref class, and callout classes
                    || (
                        attrName == "class"
                        && (
                            (
                                tag == "code"
                                && attrValue.StartsWith("language-", StringComparison.Ordinal)
                            )
                            || attrValue == "footnote-backref"
                            || IsCalloutClass(attrValue)
                        )
                    )
                    // Marks the extractor output wrapper (emitted by BuildContentHtml).
                    || (extractorOutput && attrName == "data-defuddle")
                    // Transcript start times (emitted by BuildTranscript).
                    || (
                        extractorOutput
                        && attrName == "data-timestamp"
                        && el.ClassList.Contains("timestamp")
                    )
                )
                {
                    continue;
                }

                // Extractor markup classes survive. The page-authored classes sitting next to them in the same attribute do not.
                // Skipped in debug mode, which keeps every class so the structure stays inspectable.
                if (extractorOutput && !debug && attrName == "class")
                {
                    var kept = FilterExtractorClasses(attrValue);
                    if (kept.Length > 0)
                    {
                        if (kept != attrValue)
                        {
                            el.SetAttribute("class", kept);
                        }

                        continue;
                    }
                }

                // In debug mode, debug attributes and data- attributes survive too
                var allowed =
                    DefuddleConstants.AllowedAttributes.Contains(attrName)
                    || (
                        debug
                        && (
                            s_allowedAttributesDebug.Contains(attrName)
                            || attrName.StartsWith("data-", StringComparison.Ordinal)
                        )
                    );
                if (!allowed)
                {
                    el.RemoveAttribute(attr.Name);
                }
            }
        }

        ProcessElement(element);
        foreach (var descendant in element.QuerySelectorAll("*").ToList())
        {
            ProcessElement(descendant);
        }
    }

    // Matches /^callout(?:-|$)/.
    private static bool IsCalloutClass(string value) =>
        value == "callout" || value.StartsWith("callout-", StringComparison.Ordinal);

    private static void RemoveEmptyElements(IElement element)
    {
        static bool IsEmptyElement(IElement el)
        {
            if (DefuddleConstants.AllowedEmptyElements.Contains(el.LocalName.ToLowerInvariant()))
            {
                return false;
            }

            // Empty MathML nodes can be argument slots, spacing or matrix cells
            if (el.ParentElement?.Closest("math") != null)
            {
                return false;
            }

            if (
                el.LocalName.ToLowerInvariant() == "math"
                && el.GetAttribute("data-latex")?.TrimJs().Length > 0
            )
            {
                return false;
            }

            // Special case: divs that only contain spans with commas
            if (el.TagName == "DIV")
            {
                var children = el.Children;
                if (children.Length > 0)
                {
                    var allCommaSpans = true;
                    foreach (var child in children)
                    {
                        if (child.TagName != "SPAN")
                        {
                            allCommaSpans = false;
                            break;
                        }

                        var content = child.TextContent.Trim();
                        if (content != "," && content != string.Empty && content != " ")
                        {
                            allCommaSpans = false;
                            break;
                        }
                    }

                    if (allCommaSpans)
                    {
                        return true;
                    }
                }
            }

            var textContent = el.TextContent;
            if (textContent.Trim().Length > 0 || textContent.Contains(' '))
            {
                return false;
            }

            // Check if element has no meaningful children (no element children, only whitespace text)
            if (!el.HasChildNodes)
            {
                return true;
            }

            foreach (var node in el.ChildNodes)
            {
                // <br> elements are non-content spacers: treat them as empty
                if (node is IElement child && child.LocalName.ToLowerInvariant() == "br")
                {
                    continue;
                }

                if (node.NodeType != NodeType.Text)
                {
                    return false;
                }

                var nodeText = node.TextContent;
                if (nodeText.Trim().Length > 0 || nodeText.Contains(' '))
                {
                    return false;
                }
            }

            return true;
        }

        // Process deepest-first in a single pass by reversing the element list (document order reversed puts descendants first)
        var allElements = element.QuerySelectorAll("*").Reverse().ToList();
        foreach (var el in allElements)
        {
            if (el.ParentElement != null && IsEmptyElement(el))
            {
                el.Remove();
            }
        }
    }

    private static void StripExtraBrElements(IElement element)
    {
        var consecutiveBrs = new List<IElement>();

        // Collapses a run of consecutive br elements to two
        void ProcessBrs()
        {
            if (consecutiveBrs.Count > 2)
            {
                for (var i = 2; i < consecutiveBrs.Count; i++)
                {
                    consecutiveBrs[i].Remove();
                }
            }

            consecutiveBrs = [];
        }

        foreach (var currentNode in element.GetElementsByTagName("br").ToList())
        {
            var isConsecutive = false;
            if (consecutiveBrs.Count > 0)
            {
                var lastBr = consecutiveBrs[consecutiveBrs.Count - 1];
                if (ReferenceEquals(SkipWhitespace(currentNode, previous: true), lastBr))
                {
                    isConsecutive = true;
                }
            }

            if (isConsecutive)
            {
                consecutiveBrs.Add(currentNode);
            }
            else
            {
                ProcessBrs();
                consecutiveBrs = [currentNode];
            }
        }

        ProcessBrs();

        // Remove <br> elements (or groups of <br>) between block-level elements, and trailing <br> inside blocks. CMS editors
        // often insert standalone <br> as spacers between paragraphs, figures, and headings. These are redundant because block
        // elements already produce spacing.
        foreach (var br in element.GetElementsByTagName("br").ToList())
        {
            var parent = br.ParentElement;
            if (parent == null)
            {
                continue;
            }

            if (br.Closest("pre, code") != null)
            {
                continue;
            }

            var parentTag = parent.LocalName.ToLowerInvariant();

            // Case 1: <br> (or consecutive group) between block-level siblings
            if (DefuddleConstants.BlockLevelElements.Contains(parentTag) || parentTag == "body")
            {
                var group = new List<IElement> { br };
                var scan = SkipWhitespace(br, previous: false);
                while (
                    scan is IElement scanElement && scanElement.LocalName.ToLowerInvariant() == "br"
                )
                {
                    group.Add(scanElement);
                    scan = SkipWhitespace(scanElement, previous: false);
                }

                var prev = SkipWhitespace(group[0], previous: true);
                var next = SkipWhitespace(group[group.Count - 1], previous: false);
                var prevIsBlock =
                    prev is IElement prevElement
                    && DefuddleConstants.BlockLevelElements.Contains(
                        prevElement.LocalName.ToLowerInvariant()
                    );
                var nextIsBlock =
                    next is IElement nextElement
                    && DefuddleConstants.BlockLevelElements.Contains(
                        nextElement.LocalName.ToLowerInvariant()
                    );

                if ((prevIsBlock && nextIsBlock) || (prevIsBlock && next == null) || prev == null)
                {
                    foreach (var b in group)
                    {
                        b.Remove();
                    }

                    continue;
                }
            }

            // Case 2: trailing <br> inside a block element, e.g. <p>Some text. <br></p>
            if (
                DefuddleConstants.BlockLevelElements.Contains(parentTag)
                && SkipWhitespace(br, previous: false) == null
            )
            {
                br.Remove();
            }
        }
    }

    // Walks siblings in one direction, skipping whitespace-only text nodes.
    private static INode? SkipWhitespace(INode node, bool previous)
    {
        var sibling = previous ? DefuddleDom.PreviousSibling(node) : DefuddleDom.NextSibling(node);
        while (
            sibling != null
            && sibling.NodeType == NodeType.Text
            && string.IsNullOrWhiteSpace(sibling.TextContent)
        )
        {
            sibling = previous
                ? DefuddleDom.PreviousSibling(sibling)
                : DefuddleDom.NextSibling(sibling);
        }

        return sibling;
    }
}
