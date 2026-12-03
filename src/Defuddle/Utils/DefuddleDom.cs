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

    /// <summary>
    /// Extraction recurses over the element tree, and a stack overflow cannot be caught. Real pages rarely exceed a depth of
    /// 100.
    /// </summary>
    public const int MaxDepth = 512;

    /// <summary>
    /// Whether the elements under <paramref name="root"/>, template contents included, nest deeper than
    /// <paramref name="limit"/>. Found without recursion so a hostile document cannot overflow the stack.
    /// </summary>
    public static bool IsDeeperThan(INode root, int limit)
    {
        var stack = new Stack<(INode Node, int Depth)>();
        stack.Push((root, 1));
        while (stack.Count > 0)
        {
            var (node, depth) = stack.Pop();
            if (depth > limit)
            {
                return true;
            }

            PushChildren(node, depth + 1);
            if (node is AngleSharp.Html.Dom.IHtmlTemplateElement template)
            {
                PushChildren(template.Content, depth + 1);
            }
        }

        return false;

        void PushChildren(INode parent, int depth)
        {
            for (var child = parent.FirstChild; child != null; child = child.NextSibling)
            {
                if (child is IElement)
                {
                    stack.Push((child, depth));
                }
            }
        }
    }

    /// <summary>The text of a tree, scripts and styles left out, collected without recursion.</summary>
    public static string GetPlainText(INode root)
    {
        var text = new StringBuilder();
        var stack = new Stack<INode>();
        stack.Push(root);
        while (stack.Count > 0)
        {
            var node = stack.Pop();
            if (node.NodeType == NodeType.Text)
            {
                text.Append(node.TextContent);
                continue;
            }

            if (node is IElement { LocalName: "script" or "style" or "noscript" or "template" })
            {
                continue;
            }

            for (var child = node.LastChild; child != null; child = child.PreviousSibling)
            {
                stack.Push(child);
            }
        }

        return text.ToString().TrimJs();
    }

    /// <summary>One entry found by <see cref="SrcsetEntries"/>: the text before the descriptor and the descriptor.</summary>
    public readonly record struct SrcsetEntry(int Index, int Length, string Url, string Descriptor);

    /// <summary>
    /// Finds the entries of a srcset, a URL followed by whitespace and a width or density descriptor. Finds what the
    /// pattern <c>(.+?)\s+([0-9]+(?:\.[0-9]+)?[wx])</c> finds, in linear time: a hostile srcset with long runs of
    /// whitespace or very long lines makes that pattern take quadratic time. With <paramref name="widthsOnly"/> only
    /// <c>w</c> descriptors count.
    /// </summary>
    public static List<SrcsetEntry> SrcsetEntries(string srcset, bool widthsOnly = false)
    {
        var entries = new List<SrcsetEntry>();
        var start = 0;
        while (start < srcset.Length)
        {
            if (srcset[start] == '\n')
            {
                start++;
                continue;
            }

            // The URL part cannot contain a line feed, so a start that fails here fails the rest of its line too.
            var lineEnd = srcset.IndexOf('\n', start);
            if (lineEnd < 0)
            {
                lineEnd = srcset.Length;
            }

            var found = false;
            var e = start + 1;
            while (e <= lineEnd && e < srcset.Length)
            {
                if (!char.IsWhiteSpace(srcset[e]))
                {
                    e++;
                    continue;
                }

                var q = e;
                while (q < srcset.Length && char.IsWhiteSpace(srcset[q]))
                {
                    q++;
                }

                var end = MatchSrcsetDescriptor(srcset, q, widthsOnly);
                if (end >= 0)
                {
                    entries.Add(
                        new SrcsetEntry(
                            start,
                            end - start,
                            srcset.Substring(start, e - start),
                            srcset.Substring(q, end - q)
                        )
                    );
                    start = end;
                    found = true;
                    break;
                }

                // Every e inside this whitespace run reaches the same q, so none of them matches either.
                e = q;
            }

            if (!found)
            {
                start = lineEnd + 1;
            }
        }

        return entries;
    }

    // Returns the end of a [0-9]+(\.[0-9]+)?[wx] descriptor at index, or -1.
    private static int MatchSrcsetDescriptor(string text, int index, bool widthsOnly)
    {
        var i = index;
        while (i < text.Length && text[i] is >= '0' and <= '9')
        {
            i++;
        }

        if (i == index)
        {
            return -1;
        }

        if (i + 1 < text.Length && text[i] == '.' && text[i + 1] is >= '0' and <= '9')
        {
            i++;
            while (i < text.Length && text[i] is >= '0' and <= '9')
            {
                i++;
            }
        }

        if (i < text.Length && (text[i] == 'w' || (!widthsOnly && text[i] == 'x')))
        {
            return i + 1;
        }

        return -1;
    }

    /// <summary>
    /// The srcset up to its last width or density descriptor. The patterns that read the entries find nothing after it, and
    /// would take quadratic time to learn that from a long tail.
    /// </summary>
    public static string ThroughLastSrcsetDescriptor(string srcset)
    {
        for (var end = srcset.Length - 1; end > 1; end--)
        {
            if (srcset[end] is not ('w' or 'x'))
            {
                continue;
            }

            var start = end;
            while (start > 0 && (srcset[start - 1] is >= '0' and <= '9' or '.'))
            {
                start--;
            }

            if (start < end && start > 0 && TurndownDom.IsJsWhitespace(srcset[start - 1]))
            {
                return srcset.Substring(0, end + 1);
            }
        }

        return string.Empty;
    }

    /// <summary>
    /// Parses an HTML string into a fragment owned by <paramref name="document"/>. Maps to <c>parseHTML</c>. HTML that nests
    /// deeper than <see cref="MaxDepth"/> becomes its plain text.
    /// </summary>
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
        if (IsDeeperThan(container, MaxDepth))
        {
            fragment.AppendChild(document.CreateTextNode(GetPlainText(container)));
            return fragment;
        }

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

    // Unlike upstream, a leading "--" is not plain: AngleSharp rejects ".--name".
    private static readonly Regex s_plainCssIdent = new(
        @"^-?[a-zA-Z_][a-zA-Z0-9_-]*\z",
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

    /// <summary>
    /// Replaces all the child nodes of a parent with <paramref name="children"/>, in one linear pass. AngleSharp searches the
    /// parent's child list on every insert, replace and remove, so changing many siblings one at a time takes quadratic time.
    /// .NET-only.
    /// </summary>
    internal static void RebuildChildren(INode parent, IEnumerable<INode> children)
    {
        var nodes = children.ToList();
        while (parent.FirstChild != null)
        {
            parent.RemoveChild(parent.FirstChild);
        }

        foreach (var node in nodes)
        {
            parent.AppendChild(node);
        }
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
