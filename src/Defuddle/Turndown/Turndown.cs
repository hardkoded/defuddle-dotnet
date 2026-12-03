// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using AngleSharp.Dom;
using AngleSharp.Html.Parser;

namespace Defuddle;

/// <summary>Options of <see cref="TurndownService"/>. Maps to the Turndown options that defuddle sets.</summary>
internal sealed class TurndownOptions
{
    public string HeadingStyle { get; set; } = "setext";

    public string Hr { get; set; } = "* * *";

    public string BulletListMarker { get; set; } = "*";

    public string CodeBlockStyle { get; set; } = "indented";

    public string Fence { get; set; } = "```";

    public string EmDelimiter { get; set; } = "_";

    public string StrongDelimiter { get; set; } = "**";

    public string Br { get; set; } = "  ";

    public bool PreformattedCode { get; set; }

    /// <summary>Renders a node that is kept. Maps to <c>keepReplacement</c>.</summary>
    public Func<string, INode, TurndownOptions, string> KeepReplacement { get; set; } =
        (_, node, _) =>
        {
            var html = ((IElement)node).OuterHtml;
            return TurndownService.IsBlock(node) ? "\n\n" + html + "\n\n" : html;
        };
}

/// <summary>A Turndown rule: a filter and a replacement.</summary>
internal sealed class TurndownRule
{
    public TurndownRule(
        Func<INode, TurndownOptions, bool> filter,
        Func<string, INode, TurndownOptions, string> replacement
    )
    {
        Filter = filter;
        Replacement = replacement;
    }

    public Func<INode, TurndownOptions, bool> Filter { get; }

    public Func<string, INode, TurndownOptions, string> Replacement { get; }

    public static TurndownRule ForTags(
        Func<string, INode, TurndownOptions, string> replacement,
        params string[] tagNames
    ) =>
        new(
            (node, _) =>
                node.NodeType == NodeType.Element
                && Array.IndexOf(tagNames, TurndownDom.NodeName(node).ToLowerInvariant()) >= 0,
            replacement
        );
}

/// <summary>
/// Converts HTML to Markdown. Maps to <c>turndown</c> (<c>TurndownService</c>), the library defuddle
/// uses to render its content as markdown.
/// </summary>
internal sealed class TurndownService
{
    private static readonly TimeSpan RegexTimeout = TimeSpan.FromSeconds(2);

    private static readonly (Regex Pattern, string Replacement)[] Escapes =
    {
        (new Regex(@"\\", RegexOptions.None, RegexTimeout), @"\\"),
        (new Regex(@"\*", RegexOptions.None, RegexTimeout), @"\*"),
        (new Regex(@"^-", RegexOptions.None, RegexTimeout), @"\-"),
        (new Regex(@"^\+ ", RegexOptions.None, RegexTimeout), @"\+ "),
        (new Regex(@"^(=+)", RegexOptions.None, RegexTimeout), @"\$1"),
        (new Regex(@"^(#{1,6}) ", RegexOptions.None, RegexTimeout), @"\$1 "),
        (new Regex(@"`", RegexOptions.None, RegexTimeout), @"\`"),
        (new Regex(@"^~~~", RegexOptions.None, RegexTimeout), @"\~~~"),
        (new Regex(@"\[", RegexOptions.None, RegexTimeout), @"\["),
        (new Regex(@"\]", RegexOptions.None, RegexTimeout), @"\]"),
        (new Regex(@"^>", RegexOptions.None, RegexTimeout), @"\>"),
        (new Regex(@"_", RegexOptions.None, RegexTimeout), @"\_"),
        (new Regex(@"^([0-9]+)\. ", RegexOptions.None, RegexTimeout), @"$1\. "),
    };

    private readonly List<TurndownRule> _rules = new();
    private readonly List<TurndownRule> _keep = new();
    private readonly List<TurndownRule> _remove = new();
    private IElement? _root;

    public TurndownService(TurndownOptions? options = null)
    {
        Options = options ?? new TurndownOptions();
        _rules.AddRange(TurndownRules.Defaults());
    }

    public TurndownOptions Options { get; }

    /// <summary>Replaces <see cref="Escape(string)"/>. Defaults to the Turndown escape.</summary>
    public Func<string, string>? EscapeOverride { get; set; }

    public static bool IsBlock(INode node) =>
        node.NodeType == NodeType.Element
        && TurndownDom.BlockElements.Contains(TurndownDom.NodeName(node));

    /// <summary>Converts an HTML string to markdown.</summary>
    public string Turndown(string input)
    {
        if (input.Length == 0)
        {
            return string.Empty;
        }

        // DOM parsers arrange elements in the <head> and <body>. Wrapping in a custom element
        // ensures elements are reliably arranged in a single element.
        var document = new HtmlParser().ParseDocument(
            "<x-turndown id=\"turndown-root\">" + input + "</x-turndown>"
        );
        var root = document.GetElementById("turndown-root")!;

        // The conversion recurses over the tree, and a stack overflow cannot be caught.
        if (DefuddleDom.IsDeeperThan(root, 2 * DefuddleDom.MaxDepth))
        {
            throw new InvalidOperationException("The HTML nests too deeply to convert.");
        }

        return Turndown(root);
    }

    /// <summary>Adds a rule. The latest rule added wins.</summary>
    public TurndownService AddRule(TurndownRule rule)
    {
        _rules.Insert(0, rule);
        return this;
    }

    /// <summary>Keeps the nodes that match as HTML.</summary>
    public TurndownService Keep(params string[] tagNames)
    {
        _keep.Insert(0, TurndownRule.ForTags(Options.KeepReplacement, tagNames));
        return this;
    }

    /// <summary>Removes the nodes that match.</summary>
    public TurndownService Remove(params string[] tagNames)
    {
        _remove.Insert(0, TurndownRule.ForTags((_, _, _) => string.Empty, tagNames));
        return this;
    }

    /// <summary>Escapes markdown syntax.</summary>
    public string Escape(string value)
    {
        if (EscapeOverride != null)
        {
            return EscapeOverride(value);
        }

        return BaseEscape(value);
    }

    public static string BaseEscape(string value)
    {
        foreach (var (pattern, replacement) in Escapes)
        {
            value = pattern.Replace(value, replacement);
        }

        return value;
    }

    private string Turndown(IElement root)
    {
        CollapseWhitespace(
            root,
            IsBlock,
            TurndownDom.IsVoid,
            Options.PreformattedCode ? TurndownDom.IsPreOrCode : TurndownDom.IsPre
        );
        var previousRoot = _root;
        _root = root;
        string output;
        try
        {
            output = Process(root);
        }
        finally
        {
            _root = previousRoot;
        }

        return output.TrimStart('\t', '\r', '\n').TrimEndJs();
    }

    private string Process(INode parent)
    {
        // A builder, as joining into a new string for every child takes quadratic time.
        var output = new StringBuilder();
        foreach (var node in parent.ChildNodes.ToArray())
        {
            var replacement = string.Empty;
            if (node.NodeType == NodeType.Text)
            {
                replacement = IsCode(node)
                    ? node.NodeValue ?? string.Empty
                    : Escape(node.NodeValue ?? string.Empty);
            }
            else if (node.NodeType == NodeType.Element)
            {
                replacement = ReplacementForNode(node);
            }

            Join(output, replacement);
        }

        return output.ToString();
    }

    private string ReplacementForNode(INode node)
    {
        var rule = ForNode(node);
        var content = Process(node);
        var (leading, trailing) = FlankingWhitespace(node);
        if (leading.Length > 0 || trailing.Length > 0)
        {
            content = content.TrimJs();
        }

        return leading + rule.Replacement(content, node, Options) + trailing;
    }

    private TurndownRule ForNode(INode node)
    {
        if (IsBlank(node))
        {
            return new TurndownRule(
                (_, _) => true,
                (_, n, _) => IsBlock(n) ? "\n\n" : string.Empty
            );
        }

        foreach (var list in new[] { _rules, _keep, _remove })
        {
            foreach (var rule in list)
            {
                if (rule.Filter(node, Options))
                {
                    return rule;
                }
            }
        }

        return new TurndownRule(
            (_, _) => true,
            (content, n, _) => IsBlock(n) ? "\n\n" + content + "\n\n" : content
        );
    }

    private bool IsCode(INode node)
    {
        // The root is not a code node: Turndown only reads the flag of the nodes it converts.
        for (var current = node; current != null && current != _root; current = current.Parent)
        {
            if (current.NodeType == NodeType.Element && TurndownDom.NodeName(current) == "CODE")
            {
                return true;
            }
        }

        return false;
    }

    private static bool IsBlank(INode node)
    {
        var element = (IElement)node;
        return !TurndownDom.IsVoid(node)
            && !TurndownDom.IsMeaningfulWhenBlank(node)
            && TurndownDom.IsJsWhitespaceOnly(node.TextContent)
            && element.QuerySelector(TurndownDom.VoidSelector) == null
            && element.QuerySelector(TurndownDom.MeaningfulWhenBlankSelector) == null;
    }

    private (string Leading, string Trailing) FlankingWhitespace(INode node)
    {
        if (IsBlock(node) || (Options.PreformattedCode && IsCode(node)))
        {
            return (string.Empty, string.Empty);
        }

        var edges = TurndownDom.EdgeWhitespace(node.TextContent);
        var leading = edges.Leading;
        var trailing = edges.Trailing;

        // Abandon leading ASCII whitespace if left-flanked by ASCII whitespace.
        if (edges.LeadingAscii.Length > 0 && IsFlankedByWhitespace(left: true, node))
        {
            leading = edges.LeadingNonAscii;
        }

        // Abandon trailing ASCII whitespace if right-flanked by ASCII whitespace.
        if (edges.TrailingAscii.Length > 0 && IsFlankedByWhitespace(left: false, node))
        {
            trailing = edges.TrailingNonAscii;
        }

        return (leading, trailing);
    }

    private bool IsFlankedByWhitespace(bool left, INode node)
    {
        var sibling = left ? DefuddleDom.PreviousSibling(node) : DefuddleDom.NextSibling(node);
        if (sibling == null)
        {
            return false;
        }

        if (sibling.NodeType == NodeType.Text)
        {
            return EdgeIsSpace(sibling.NodeValue ?? string.Empty, left);
        }

        if (Options.PreformattedCode && TurndownDom.NodeName(sibling) == "CODE")
        {
            return false;
        }

        if (sibling.NodeType == NodeType.Element && !IsBlock(sibling))
        {
            return EdgeIsSpace(sibling.TextContent, left);
        }

        return false;
    }

    private static bool EdgeIsSpace(string value, bool left) =>
        value.Length > 0 && (left ? value[value.Length - 1] : value[0]) == ' ';

    /// <summary>Joins a replacement to the output with the right number of new lines.</summary>
    private static void Join(StringBuilder output, string replacement)
    {
        var length = output.Length;
        while (length > 0 && output[length - 1] == '\n')
        {
            length--;
        }

        var s2 = replacement.TrimStart('\n');
        var newlines = Math.Max(output.Length - length, replacement.Length - s2.Length);
        output.Length = length;
        output.Append('\n', Math.Min(newlines, 2)).Append(s2);
    }

    // collapse-whitespace by Luc Thevenard (MIT), as bundled in Turndown.
    private static void CollapseWhitespace(
        IElement element,
        Func<INode, bool> isBlock,
        Func<INode, bool> isVoid,
        Func<INode, bool> isPre
    )
    {
        if (element.FirstChild == null || isPre(element))
        {
            return;
        }

        IText? prevText = null;
        var keepLeadingWs = false;
        INode? prev = null;
        var node = Next(prev, element, isPre);
        while (node != element)
        {
            if (node!.NodeType == NodeType.Text || node.NodeType == NodeType.CharacterData)
            {
                var textNode = (ICharacterData)node;
                var text = TurndownDom.CollapseAsciiWhitespace(textNode.Data);
                if (
                    (prevText == null || prevText.Data.EndsWith(" ", StringComparison.Ordinal))
                    && !keepLeadingWs
                    && text.Length > 0
                    && text[0] == ' '
                )
                {
                    text = text.Substring(1);
                }

                if (text.Length == 0)
                {
                    node = Remove(node);
                    continue;
                }

                textNode.Data = text;
                prevText = node as IText;
            }
            else if (node.NodeType == NodeType.Element)
            {
                if (isBlock(node) || TurndownDom.NodeName(node) == "BR")
                {
                    if (prevText != null)
                    {
                        prevText.Data = TurndownDom.TrimOneTrailingSpace(prevText.Data);
                    }

                    prevText = null;
                    keepLeadingWs = false;
                }
                else if (isVoid(node) || isPre(node))
                {
                    // Avoid trimming space around non-block, non-BR void elements and inline PRE.
                    prevText = null;
                    keepLeadingWs = true;
                }
                else if (prevText != null)
                {
                    // Drop protection if set previously.
                    keepLeadingWs = false;
                }
            }
            else
            {
                node = Remove(node);
                continue;
            }

            var nextNode = Next(prev, node, isPre);
            prev = node;
            node = nextNode;
        }

        if (prevText != null)
        {
            prevText.Data = TurndownDom.TrimOneTrailingSpace(prevText.Data);
            if (prevText.Data.Length == 0)
            {
                Remove(prevText);
            }
        }
    }

    private static INode? Remove(INode node)
    {
        var next = DefuddleDom.NextSibling(node) ?? node.Parent;
        node.Parent?.RemoveChild(node);
        return next;
    }

    private static INode? Next(INode? prev, INode current, Func<INode, bool> isPre)
    {
        if ((prev != null && prev.Parent == current) || isPre(current))
        {
            return DefuddleDom.NextSibling(current) ?? current.Parent;
        }

        return current.FirstChild ?? DefuddleDom.NextSibling(current) ?? current.Parent;
    }
}

/// <summary>DOM helpers of Turndown.</summary>
internal static class TurndownDom
{
    public static readonly HashSet<string> BlockElements = new(StringComparer.Ordinal)
    {
        "ADDRESS",
        "ARTICLE",
        "ASIDE",
        "AUDIO",
        "BLOCKQUOTE",
        "BODY",
        "CANVAS",
        "CENTER",
        "DD",
        "DIR",
        "DIV",
        "DL",
        "DT",
        "FIELDSET",
        "FIGCAPTION",
        "FIGURE",
        "FOOTER",
        "FORM",
        "FRAMESET",
        "H1",
        "H2",
        "H3",
        "H4",
        "H5",
        "H6",
        "HEADER",
        "HGROUP",
        "HR",
        "HTML",
        "ISINDEX",
        "LI",
        "MAIN",
        "MENU",
        "NAV",
        "NOFRAMES",
        "NOSCRIPT",
        "OL",
        "OUTPUT",
        "P",
        "PRE",
        "SECTION",
        "TABLE",
        "TBODY",
        "TD",
        "TFOOT",
        "TH",
        "THEAD",
        "TR",
        "UL",
    };

    public const string VoidSelector =
        "area,base,br,col,command,embed,hr,img,input,keygen,link,meta,param,source,track,wbr";

    public const string MeaningfulWhenBlankSelector =
        "a,table,thead,tbody,tfoot,th,td,iframe,script,audio,video";

    private static readonly HashSet<string> VoidElements = new(StringComparer.Ordinal)
    {
        "AREA",
        "BASE",
        "BR",
        "COL",
        "COMMAND",
        "EMBED",
        "HR",
        "IMG",
        "INPUT",
        "KEYGEN",
        "LINK",
        "META",
        "PARAM",
        "SOURCE",
        "TRACK",
        "WBR",
    };

    private static readonly HashSet<string> MeaningfulWhenBlankElements = new(
        StringComparer.Ordinal
    )
    {
        "A",
        "TABLE",
        "THEAD",
        "TBODY",
        "TFOOT",
        "TH",
        "TD",
        "IFRAME",
        "SCRIPT",
        "AUDIO",
        "VIDEO",
    };

    private const string HtmlNamespace = "http://www.w3.org/1999/xhtml";

    /// <summary>The DOM <c>nodeName</c>: upper case for HTML elements, as written for foreign ones.</summary>
    public static string NodeName(INode node)
    {
        if (node is IElement element)
        {
            return element.NamespaceUri == HtmlNamespace
                ? element.LocalName.ToUpperInvariant()
                : element.LocalName;
        }

        return node.NodeType == NodeType.Text ? "#text" : node.NodeName;
    }

    public static bool IsVoid(INode node) =>
        node.NodeType == NodeType.Element && VoidElements.Contains(NodeName(node));

    public static bool IsMeaningfulWhenBlank(INode node) =>
        node.NodeType == NodeType.Element && MeaningfulWhenBlankElements.Contains(NodeName(node));

    public static bool IsPre(INode node) => NodeName(node) == "PRE";

    public static bool IsPreOrCode(INode node)
    {
        var name = NodeName(node);
        return name == "PRE" || name == "CODE";
    }

    /// <summary>JavaScript <c>\s</c>.</summary>
    public static bool IsJsWhitespace(char c) =>
        c == ' '
        || (c >= '\t' && c <= '\r')
        || c == '\u00a0'
        || c == '\u1680'
        || (c >= '\u2000' && c <= '\u200a')
        || c == '\u2028'
        || c == '\u2029'
        || c == '\u202f'
        || c == '\u205f'
        || c == '\u3000'
        || c == '\ufeff';

    public static bool IsJsWhitespaceOnly(string value)
    {
        foreach (var c in value)
        {
            if (!IsJsWhitespace(c))
            {
                return false;
            }
        }

        return true;
    }

    public static string TrimJs(this string value)
    {
        var start = 0;
        var end = value.Length;
        while (start < end && IsJsWhitespace(value[start]))
        {
            start++;
        }

        while (end > start && IsJsWhitespace(value[end - 1]))
        {
            end--;
        }

        return value.Substring(start, end - start);
    }

    public static string TrimEndJs(this string value)
    {
        var end = value.Length;
        while (end > 0 && IsJsWhitespace(value[end - 1]))
        {
            end--;
        }

        return value.Substring(0, end);
    }

    private static bool IsAsciiWhitespace(char c) =>
        c == ' ' || c == '\t' || c == '\r' || c == '\n';

    /// <summary><c>text.replace(/[ \r\n\t]+/g, ' ')</c>.</summary>
    public static string CollapseAsciiWhitespace(string value)
    {
        var builder = new StringBuilder(value.Length);
        var inRun = false;
        foreach (var c in value)
        {
            if (IsAsciiWhitespace(c))
            {
                if (!inRun)
                {
                    builder.Append(' ');
                }

                inRun = true;
            }
            else
            {
                builder.Append(c);
                inRun = false;
            }
        }

        return builder.ToString();
    }

    /// <summary><c>value.replace(/ $/, '')</c>.</summary>
    public static string TrimOneTrailingSpace(string value) =>
        value.Length > 0 && value[value.Length - 1] == ' '
            ? value.Substring(0, value.Length - 1)
            : value;

    public static (
        string Leading,
        string LeadingAscii,
        string LeadingNonAscii,
        string Trailing,
        string TrailingNonAscii,
        string TrailingAscii
    ) EdgeWhitespace(string value)
    {
        var start = 0;
        while (start < value.Length && IsJsWhitespace(value[start]))
        {
            start++;
        }

        if (start == value.Length)
        {
            // Whitespace only: the leading edge takes the whole string.
            var asciiLength = 0;
            while (asciiLength < value.Length && IsAsciiWhitespace(value[asciiLength]))
            {
                asciiLength++;
            }

            return (
                value,
                value.Substring(0, asciiLength),
                value.Substring(asciiLength),
                string.Empty,
                string.Empty,
                string.Empty
            );
        }

        var end = value.Length;
        while (end > start && IsJsWhitespace(value[end - 1]))
        {
            end--;
        }

        var leading = value.Substring(0, start);
        var leadingAscii = 0;
        while (leadingAscii < leading.Length && IsAsciiWhitespace(leading[leadingAscii]))
        {
            leadingAscii++;
        }

        var trailing = value.Substring(end);
        var trailingAscii = 0;
        while (
            trailingAscii < trailing.Length
            && IsAsciiWhitespace(trailing[trailing.Length - 1 - trailingAscii])
        )
        {
            trailingAscii++;
        }

        return (
            leading,
            leading.Substring(0, leadingAscii),
            leading.Substring(leadingAscii),
            trailing,
            trailing.Substring(0, trailing.Length - trailingAscii),
            trailing.Substring(trailing.Length - trailingAscii)
        );
    }
}
