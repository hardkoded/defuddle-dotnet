// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

using System.Text.RegularExpressions;
using AngleSharp.Dom;

namespace Defuddle;

/// <summary>Standardizes callouts. Maps to <c>defuddle/src/elements/callouts.ts</c>.</summary>
internal static class DefuddleCallouts
{
    private static readonly HashSet<string> s_admonitionTypes =
    [
        "info",
        "warning",
        "note",
        "tip",
        "danger",
        "caution",
        "important",
        "abstract",
        "success",
        "question",
        "failure",
        "bug",
        "example",
        "quote",
    ];

    private static readonly Regex s_displayNone = new(
        @"display\s*:\s*none\s*;?",
        RegexOptions.IgnoreCase,
        TimeSpan.FromSeconds(2)
    );

    /// <summary>
    /// Standardizes callout elements from various sources. Runs early in the pipeline (before selector removal) so
    /// <c>.alert</c> and similar classes don't get stripped. Maps to <c>standardizeCallouts</c>.
    /// </summary>
    public static void StandardizeCallouts(IElement element)
    {
        var doc = element.Owner;
        if (doc == null)
        {
            return;
        }

        // Obsidian callouts already use data-callout and .callout-content, but collapsed ones need to be expanded so
        // removeHiddenElements doesn't strip their content.
        foreach (
            var el in element
                .QuerySelectorAll(".callout.is-collapsed, .callout.is-collapsible")
                .ToList()
        )
        {
            var isCollapsed = el.ClassList.Contains("is-collapsed");
            el.ClassList.Remove("is-collapsed", "is-collapsible");

            // Ensure data-callout-fold is set for the markdown converter
            if (!el.HasAttribute("data-callout-fold"))
            {
                el.SetAttribute("data-callout-fold", isCollapsed ? "-" : "+");
            }

            el.QuerySelector(".callout-fold")?.Remove();

            // The browser may have applied inline display:none to .callout-content while the callout was collapsed
            var content = el.QuerySelector(".callout-content");
            var style = content?.GetAttribute("style");
            if (!string.IsNullOrEmpty(style))
            {
                var cleaned = s_displayNone.Replace(style!, string.Empty).Trim();
                if (cleaned.Length > 0)
                {
                    content!.SetAttribute("style", cleaned);
                }
                else
                {
                    content!.RemoveAttribute("style");
                }
            }
        }

        // GitHub markdown alerts (div.markdown-alert)
        foreach (var el in element.QuerySelectorAll(".markdown-alert").ToList())
        {
            var typeClass = el.ClassList.FirstOrDefault(c =>
                c.StartsWith("markdown-alert-", StringComparison.Ordinal) && c != "markdown-alert"
            );
            var type = typeClass != null ? typeClass.Substring("markdown-alert-".Length) : "note";
            var title = Capitalize(type);

            // Remove the icon/title element before transferring content
            el.QuerySelector(".markdown-alert-title")?.Remove();

            Replace(el, CreateCallout(doc, type, title, el));
        }

        // Callout asides (aside.callout-*)
        foreach (var el in element.QuerySelectorAll("aside[class*=\"callout\"]").ToList())
        {
            var typeClass = el.ClassList.FirstOrDefault(c =>
                c.StartsWith("callout-", StringComparison.Ordinal)
            );
            var type = typeClass != null ? typeClass.Substring("callout-".Length) : "note";
            var contentEl = el.QuerySelector(".callout-content");
            Replace(el, CreateCallout(doc, type, Capitalize(type), contentEl ?? el));
        }

        // Hugo/Docsy admonitions (div.admonition)
        foreach (var el in element.QuerySelectorAll(".admonition").ToList())
        {
            // Skip if already processed as a callout
            if (!string.IsNullOrEmpty(el.GetAttribute("data-callout")))
            {
                continue;
            }

            // Type from class: info, warning, note, tip, danger, etc.
            var type = el.ClassList.FirstOrDefault(s_admonitionTypes.Contains) ?? "note";

            // Title from .admonition-title
            var titleEl = el.QuerySelector(".admonition-title");
            var title = titleEl?.TextContent.TrimJs();
            if (string.IsNullOrEmpty(title))
            {
                title = Capitalize(type);
            }

            titleEl?.Remove();

            // Content from .admonition-content or .details-content, fall back to the element itself
            var contentEl = el.QuerySelector(".admonition-content")
                ?? el.QuerySelector(".details-content")
                ?? el;

            Replace(el, CreateCallout(doc, type, title!, contentEl));
        }

        // Bootstrap alerts (div.alert.alert-*)
        foreach (var el in element.QuerySelectorAll(".alert[class*=\"alert-\"]").ToList())
        {
            var typeClass = el.ClassList.FirstOrDefault(c =>
                c.StartsWith("alert-", StringComparison.Ordinal) && c != "alert-dismissible"
            );
            var type = typeClass != null ? typeClass.Substring("alert-".Length) : "note";

            // Extract title from .alert-heading or .alert-title, fall back to type
            var titleEl = el.QuerySelector(".alert-heading, .alert-title");
            var title = titleEl?.TextContent.TrimJs();
            if (string.IsNullOrEmpty(title))
            {
                title = Capitalize(type);
            }

            titleEl?.Remove();

            Replace(el, CreateCallout(doc, type, title!, el));
        }
    }

    private static string Capitalize(string type) =>
        type.Length == 0 ? type : char.ToUpperInvariant(type[0]) + type.Substring(1);

    // Like Element.replaceWith, which does nothing on a node without a parent.
    private static void Replace(IElement element, IElement replacement) =>
        element.Parent?.ReplaceChild(replacement, element);

    private static IElement CreateCallout(
        IDocument doc,
        string type,
        string title,
        IElement contentSource
    )
    {
        var callout = doc.CreateElement("div");
        callout.SetAttribute("data-callout", type);
        callout.ClassName = "callout";

        var titleDiv = doc.CreateElement("div");
        titleDiv.ClassName = "callout-title";
        var titleInner = doc.CreateElement("div");
        titleInner.ClassName = "callout-title-inner";
        titleInner.TextContent = title;
        titleDiv.AppendChild(titleInner);
        callout.AppendChild(titleDiv);

        var contentDiv = doc.CreateElement("div");
        contentDiv.ClassName = "callout-content";
        DefuddleDom.TransferContent(contentSource, contentDiv);
        callout.AppendChild(contentDiv);

        return callout;
    }
}
