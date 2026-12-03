// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

using System.Text;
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
        var container = document.CreateElement("div");
        container.InnerHtml = html;
        var fragment = document.CreateDocumentFragment();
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
