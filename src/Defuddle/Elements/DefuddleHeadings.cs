// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

using System.Text.RegularExpressions;
using AngleSharp.Dom;

namespace Defuddle;

/// <summary>Heading standardization. Maps to <c>defuddle/src/elements/headings.ts</c>.</summary>
internal static class DefuddleHeadings
{
    // Footnote references produced by standardizeFootnotes
    private const string FootnoteRefMarker = "sup[id^=\"fnref:\"]";
    private const string FootnoteRef = FootnoteRefMarker + " > a[href^=\"#fn:\"]";

    private static readonly Regex s_permalinkSymbol = new(
        "^[#¶§🔗﻿]\\z",
        RegexOptions.None,
        TimeSpan.FromSeconds(2)
    );

    /// <summary>The heading rules. Maps to <c>headingRules</c>.</summary>
    public static readonly IReadOnlyList<ElementStandardizationRule> HeadingRules =
    [
        // Simplify headings by removing internal navigation elements
        new(Selector: "h1, h2, h3, h4, h5, h6", Element: "keep", Transform: TransformHeading),
    ];

    /// <summary>
    /// Removes permalink anchors from headings and definition terms. Handles symbols (#, ¶, §, 🔗), empty links, and
    /// class-based anchors. Maps to <c>removePermalinkAnchors</c>.
    /// </summary>
    public static void RemovePermalinkAnchors(IElement element)
    {
        foreach (
            var link in element
                .QuerySelectorAll(
                    "h1 a, h2 a, h3 a, h4 a, h5 a, h6 a, a.permalink, a.anchor-link, a.heading-anchor"
                )
                .ToList()
        )
        {
            if (IsPermalinkAnchor(link))
            {
                link.Remove();
            }
        }
    }

    /// <summary>Maps to <c>isPermalinkAnchor</c>.</summary>
    public static bool IsPermalinkAnchor(IElement node)
    {
        if (node.LocalName.ToLowerInvariant() != "a")
        {
            return false;
        }

        if (node.Matches(FootnoteRef))
        {
            return false;
        }

        var href = node.GetAttribute("href") ?? string.Empty;
        var title = (node.GetAttribute("title") ?? string.Empty).ToLowerInvariant();
        var className = (node.GetAttribute("class") ?? string.Empty).ToLowerInvariant();
        var text = node.TextContent.TrimJs();

        if (href.StartsWith("#", StringComparison.Ordinal))
        {
            return true;
        }

        if (title.Contains("permalink", StringComparison.Ordinal))
        {
            return true;
        }

        var isPermalinkClass =
            className.Contains("permalink", StringComparison.Ordinal)
            || className.Contains("heading-anchor", StringComparison.Ordinal)
            || className.Contains("anchor-link", StringComparison.Ordinal);
        if (isPermalinkClass)
        {
            return true;
        }

        return s_permalinkSymbol.IsMatch(text);
    }

    // Headings are flattened to text, except for math and footnote references
    private static void AppendHeadingContent(INode source, IElement target)
    {
        foreach (var node in source.ChildNodes.ToList())
        {
            if (node.NodeType == NodeType.Text)
            {
                target.AppendChild(node);
            }
            else if (node is IElement el)
            {
                if (el.Matches("math") || el.Matches(FootnoteRefMarker))
                {
                    target.AppendChild(el);
                }
                else
                {
                    AppendHeadingContent(el, target);
                }
            }
        }
    }

    private static bool IsHeadingNavElement(IElement node)
    {
        var tag = node.LocalName.ToLowerInvariant();
        if (tag == "button")
        {
            return true;
        }

        if (tag == "a" && IsPermalinkAnchor(node))
        {
            return true;
        }

        if (node.ClassList.Contains("anchor") || node.ClassList.Contains("permalink-widget"))
        {
            return true;
        }

        return (tag == "span" || tag == "div")
            && node.QuerySelectorAll("a").Any(a => IsPermalinkAnchor(a));
    }

    private static string TrimStartJs(string value)
    {
        var start = 0;
        while (start < value.Length && value.Substring(start, 1).TrimJs().Length == 0)
        {
            start++;
        }

        return value.Substring(start);
    }

    private static IElement TransformHeading(IElement el, IDocument doc)
    {
        var newHeading = doc.CreateElement(el.LocalName.ToLowerInvariant());

        // Copy allowed attributes from original heading
        foreach (var attr in el.Attributes)
        {
            if (DefuddleConstants.AllowedAttributes.Contains(attr.Name))
            {
                newHeading.SetAttribute(attr.Name, attr.Value);
            }
        }

        // Fast path: no child elements means no nav elements to remove
        if (el.Children.Length == 0)
        {
            newHeading.TextContent = el.TextContent.TrimJs();
            return newHeading;
        }

        // Clone the element so we can modify it without affecting the original
        var clone = (IElement)el.Clone(true);
        var toRemove = clone.QuerySelectorAll("*").Where(IsHeadingNavElement).ToList();

        // Keep the first navigation element in case it holds the whole title
        var fallback = toRemove.Count > 0 ? (IElement)toRemove[0].Clone(true) : null;

        // A wrapper holding the whole title can also hold its permalink
        if (fallback != null)
        {
            var stripped = (IElement)fallback.Clone(true);
            foreach (var a in stripped.QuerySelectorAll("a").ToList())
            {
                if (IsPermalinkAnchor(a))
                {
                    a.Remove();
                }
            }

            if (stripped.TextContent.TrimJs().Length > 0)
            {
                DefuddleDom.TransferContent(stripped, fallback);
            }
        }

        foreach (var element in toRemove)
        {
            element.Remove();
        }

        var source = clone.TextContent.TrimJs().Length == 0 && fallback != null ? fallback : clone;
        AppendHeadingContent(source, newHeading);

        var firstChild = newHeading.FirstChild;
        var lastChild = newHeading.LastChild;
        if (firstChild is IText first)
        {
            first.Data = TrimStartJs(first.Data);
        }

        if (lastChild is IText last)
        {
            last.Data = last.Data.TrimEndJs();
        }

        return newHeading;
    }
}
