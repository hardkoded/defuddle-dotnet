// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using AngleSharp.Dom;

namespace Defuddle;

/// <summary>DOM and string helpers of the content extractor. Maps to <c>defuddle/src/utils/dom.ts</c>.</summary>
internal static class DefuddleDom
{
    /// <summary>Escapes the characters that are special in HTML text and attribute values. Maps to <c>escapeHtml</c>.</summary>
    public static string EscapeHtml(string text) =>
        text.Replace("&", "&amp;")
            .Replace("<", "&lt;")
            .Replace(">", "&gt;")
            .Replace("\"", "&quot;");

    /// <summary>Parses an HTML string into a fragment owned by <paramref name="document"/>. Maps to <c>parseHTML</c>.</summary>
    public static IDocumentFragment ParseHtml(IDocument document, string html)
    {
        var fragment = document.CreateDocumentFragment();
        if (html.Length == 0)
        {
            return fragment;
        }

        // A template parses table rows and cells on their own, which a div drops.
        var template = (AngleSharp.Html.Dom.IHtmlTemplateElement)document.CreateElement("template");
        template.InnerHtml = html;
        var container = template.Content;
        foreach (var child in container.ChildNodes.ToArray())
        {
            fragment.AppendChild(child);
        }

        return fragment;
    }

    /// <summary>Checks for a dangerous protocol (javascript:, blob:, non-image data:). Maps to <c>isDangerousUrl</c>.</summary>
    public static bool IsDangerousUrl(string url, bool allowInlineImage = true)
    {
        var builder = new StringBuilder(url.Length);
        foreach (var c in url)
        {
            if (!(TurndownDom.IsJsWhitespace(c) || c <= '\u001f'))
            {
                builder.Append(char.ToLowerInvariant(c));
            }
        }

        var normalized = builder.ToString();
        if (
            normalized.StartsWith("javascript:", StringComparison.Ordinal)
            || normalized.StartsWith("blob:", StringComparison.Ordinal)
        )
        {
            return true;
        }

        if (normalized.StartsWith("data:", StringComparison.Ordinal))
        {
            return !(
                allowInlineImage && normalized.StartsWith("data:image/", StringComparison.Ordinal)
            );
        }

        return false;
    }

    /// <summary>
    /// Moves all child nodes from source to target. Clears target first, then moves each child node from source. Maps to
    /// <c>transferContent</c>.
    /// </summary>
    public static void TransferContent(INode source, INode target)
    {
        while (target.FirstChild != null)
        {
            target.RemoveChild(target.FirstChild);
        }

        while (source.FirstChild != null)
        {
            target.AppendChild(source.FirstChild);
        }
    }

    /// <summary>Safely gets an element's class name as a string. Maps to <c>getClassName</c>.</summary>
    public static string GetClassName(IElement element) =>
        element.GetAttribute("class") ?? string.Empty;

    /// <summary>Checks if an element belongs directly to an ancestor table, not to an intervening nested table. Maps to <c>isDirectTableChild</c>.</summary>
    public static bool IsDirectTableChild(IElement element, IElement ancestor)
    {
        var parent = element.ParentElement;
        while (parent != null && !ReferenceEquals(parent, ancestor))
        {
            if (parent.NodeName == "TABLE")
            {
                return false;
            }

            parent = parent.ParentElement;
        }

        return ReferenceEquals(parent, ancestor);
    }

    /// <summary>Reads an element's inner HTML. Maps to <c>serializeHTML</c>.</summary>
    public static string SerializeHtml(IElement element) => element.InnerHtml;

    private static readonly Regex s_plainCssIdent = new(
        @"^(?:--|-?[a-zA-Z_])[a-zA-Z0-9_-]*\z",
        RegexOptions.None,
        TimeSpan.FromSeconds(2)
    );

    private static readonly Regex s_cssQuoted = new(
        @"[""\\]",
        RegexOptions.None,
        TimeSpan.FromSeconds(2)
    );

    private static readonly Regex s_cssControl = new(
        @"[\x01-\x1f\x7f]",
        RegexOptions.None,
        TimeSpan.FromSeconds(2)
    );

    /// <summary>
    /// Builds a selector matching a class token or ID, or <c>null</c> if DOM engines can't round-trip the value. Maps to
    /// <c>classOrIdSelector</c>.
    /// </summary>
    public static string? ClassOrIdSelector(string attribute, string value)
    {
        // NUL and non-ASCII whitespace don't round-trip through selectors in every DOM engine.
        if (
            value.Length == 0
            || value.Any(c =>
                c == '\0'
                || (TurndownDom.IsJsWhitespace(c) && c is not (>= '\t' and <= '\r' or ' '))
                || c == '\v'
            )
        )
        {
            return null;
        }

        if (s_plainCssIdent.IsMatch(value))
        {
            return (attribute == "class" ? "." : "#") + value;
        }

        var escaped = s_cssControl.Replace(s_cssQuoted.Replace(value, "\\$&"), match =>
            "\\" + ((int)match.Value[0]).ToString("x", CultureInfo.InvariantCulture) + " "
        );
        return "["
            + attribute
            + (attribute == "class" ? "~" : string.Empty)
            + "=\""
            + escaped
            + "\"]";
    }

    // Keep this list in sync with UnsafeElementSelector.
    private static readonly HashSet<string> s_unsafeElementTags =
    [
        "SCRIPT",
        "STYLE",
        "NOSCRIPT",
        "TEMPLATE",
        "FRAME",
        "FRAMESET",
        "OBJECT",
        "EMBED",
        "APPLET",
        "BASE",
        "ANIMATE",
        "SET",
        "ANIMATEMOTION",
        "ANIMATETRANSFORM",
        "ANIMATECOLOR",
        "DISCARD",
    ];

    // Iframes are kept for embeds and math scripts for LaTeX. Styles can load remote resources, SMIL can change sanitized URLs
    // and templates hide content from descendant traversal.
    private const string UnsafeElementSelector =
        "script:not([type^=\"math/\"]), style, noscript, template, frame, frameset, object, embed, applet, base, "
        + "animate, set, animatemotion, animatetransform, animatecolor, discard, "
        + "animateMotion, animateTransform, animateColor, math title";

    private static bool IsUnsafeElement(IElement element)
    {
        var tag = element.TagName.ToUpperInvariant();
        if (tag == "SCRIPT")
        {
            return !(element.GetAttribute("type") ?? string.Empty)
                .ToLowerInvariant()
                .StartsWith("math/", StringComparison.Ordinal);
        }

        if (tag == "TITLE")
        {
            return element.Closest("math") != null;
        }

        return s_unsafeElementTags.Contains(tag);
    }

    /// <summary>
    /// Removes dangerous elements and attributes. Returns <c>true</c> if the root is unsafe and must not be serialized. Maps to
    /// <c>stripUnsafeElements</c>.
    /// </summary>
    public static bool StripUnsafeElements(IElement root)
    {
        // QuerySelectorAll excludes the root.
        var unsafeRoot = IsUnsafeElement(root);
        if (unsafeRoot)
        {
            foreach (var attribute in root.Attributes.ToList())
            {
                root.RemoveAttribute(attribute.NamespaceUri, attribute.LocalName);
            }

            while (root.FirstChild != null)
            {
                root.RemoveChild(root.FirstChild);
            }

            if (root is AngleSharp.Html.Dom.IHtmlTemplateElement template)
            {
                while (template.Content.FirstChild != null)
                {
                    template.Content.RemoveChild(template.Content.FirstChild);
                }
            }
        }

        foreach (var element in root.QuerySelectorAll(UnsafeElementSelector).ToList())
        {
            element.Remove();
        }

        foreach (var element in new[] { root }.Concat(root.QuerySelectorAll("*")).ToList())
        {
            foreach (var attribute in element.Attributes.ToList())
            {
                var name = attribute.Name.ToLowerInvariant();
                if (name.StartsWith("on", StringComparison.Ordinal) || name == "srcdoc")
                {
                    element.RemoveAttribute(attribute.NamespaceUri, attribute.LocalName);
                }
                else if (name is "href" or "src" or "action" or "formaction" or "xlink:href")
                {
                    // SVG data URLs can run scripts in iframes.
                    var allowInlineImage = !(
                        name == "src"
                        && string.Equals(
                            element.TagName,
                            "IFRAME",
                            StringComparison.OrdinalIgnoreCase
                        )
                    );
                    if (IsDangerousUrl(attribute.Value, allowInlineImage))
                    {
                        element.RemoveAttribute(attribute.NamespaceUri, attribute.LocalName);
                    }
                }
            }
        }

        return unsafeRoot;
    }

    /// <summary>The start of the text of an element, for debug output. Maps to <c>textPreview</c>.</summary>
    public static string TextPreview(IElement element)
    {
        var text = element.TextContent.TrimJs();
        return text.Length > 200 ? text.Substring(0, 200) : text;
    }

    /// <summary>Unwraps an element: replaces it with its child nodes.</summary>
    internal static void ReplaceWithChildren(IElement element) =>
        element.Replace([.. element.ChildNodes]);

    /// <summary>
    /// <c>new Date(value).toISOString().split('T')[0]</c>. Throws <see cref="FormatException"/> where JavaScript throws a
    /// <c>RangeError</c> for an invalid date.
    /// </summary>
    internal static string ToIsoDateString(string value)
    {
        if (
            !DateTimeOffset.TryParse(
                value,
                System.Globalization.CultureInfo.InvariantCulture,
                System.Globalization.DateTimeStyles.AssumeUniversal,
                out var date
            )
        )
        {
            throw new FormatException("Invalid time value");
        }

        return date.UtcDateTime.ToString(
            "yyyy-MM-dd",
            System.Globalization.CultureInfo.InvariantCulture
        );
    }
}
