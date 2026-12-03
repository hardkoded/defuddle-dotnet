// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

using System.Text.RegularExpressions;
using AngleSharp.Dom;

namespace Defuddle;

/// <summary>Heading standardization. Maps to <c>defuddle/src/elements/headings.ts</c>.</summary>
internal static class DefuddleHeadings
{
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

        var href = node.GetAttribute("href") ?? string.Empty;
        var title = (node.GetAttribute("title") ?? string.Empty).ToLowerInvariant();
        var className = (node.GetAttribute("class") ?? string.Empty).ToLowerInvariant();
        var text = node.TextContent.Trim();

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
            newHeading.TextContent = el.TextContent.Trim();
            return newHeading;
        }

        // Clone the element so we can modify it without affecting the original
        var clone = (IElement)el.Clone(true);

        // Single pass: collect navigation text and build removal list
        var navigationText = new List<(IElement Element, string Text)>();
        var toRemove = new List<IElement>();
        foreach (var child in clone.QuerySelectorAll("*").ToList())
        {
            if (!IsHeadingNavElement(child))
            {
                continue;
            }

            SetNavigationText(navigationText, child, child.TextContent.Trim());

            // If this element contains the only text content of its parent, store its text to be used for the parent
            var parent = child.ParentElement;
            if (
                parent != null
                && !ReferenceEquals(parent, clone)
                && parent.TextContent.Trim() == child.TextContent.Trim()
            )
            {
                SetNavigationText(navigationText, parent, child.TextContent.Trim());
            }

            toRemove.Add(child);
        }

        // Remove navigation elements
        foreach (var element in toRemove)
        {
            element.Remove();
        }

        // Get the text content after removing navigation elements
        var textContent = clone.TextContent.Trim();

        // If we lost all text content but had navigation text, use that instead
        if (textContent.Length == 0 && navigationText.Count > 0)
        {
            textContent = navigationText[0].Text;
        }

        newHeading.TextContent = textContent;
        return newHeading;
    }

    // Map.set keeps the first insertion position of a key and replaces its value.
    private static void SetNavigationText(
        List<(IElement Element, string Text)> map,
        IElement key,
        string text
    )
    {
        var index = map.FindIndex(entry => ReferenceEquals(entry.Element, key));
        if (index >= 0)
        {
            map[index] = (key, text);
        }
        else
        {
            map.Add((key, text));
        }
    }
}
