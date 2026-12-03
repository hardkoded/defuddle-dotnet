// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

using System.Globalization;
using System.Text.RegularExpressions;
using AngleSharp.Dom;

namespace Defuddle;

/// <summary>The default rules of Turndown. Maps to <c>rules</c> in <c>turndown</c>.</summary>
internal static class TurndownRules
{
    private static readonly TimeSpan RegexTimeout = TimeSpan.FromSeconds(2);

    private static readonly Regex Newlines = new(@"\r?\n|\r", RegexOptions.None, RegexTimeout);
    private static readonly Regex BackticksRuns = new(@"`+", RegexOptions.None, RegexTimeout);
    private static readonly Regex CodeExtraSpace = new(
        @"^`|^ .*?[^ ].* \z|`\z",
        RegexOptions.Singleline,
        RegexTimeout
    );
    private static readonly Regex AttributeNewlines = new(
        @"(\n+\s*)+",
        RegexOptions.None,
        RegexTimeout
    );
    private static readonly Regex LanguageClass = new(
        @"language-(\S+)",
        RegexOptions.None,
        RegexTimeout
    );

    public static IEnumerable<TurndownRule> Defaults()
    {
        // Order matters: the first rule that matches wins.
        yield return TurndownRule.ForTags((content, _, _) => "\n\n" + content + "\n\n", "p");
        yield return TurndownRule.ForTags((_, _, options) => options.Br + "\n", "br");
        yield return TurndownRule.ForTags(Heading, "h1", "h2", "h3", "h4", "h5", "h6");
        yield return TurndownRule.ForTags(Blockquote, "blockquote");
        yield return TurndownRule.ForTags(List, "ul", "ol");
        yield return TurndownRule.ForTags(ListItem, "li");
        yield return new TurndownRule(
            (node, options) => options.CodeBlockStyle == "indented" && IsPreWithCode(node),
            (_, node, _) =>
                "\n\n    " + node.FirstChild!.TextContent.Replace("\n", "\n    ") + "\n\n"
        );
        yield return new TurndownRule(
            (node, options) => options.CodeBlockStyle == "fenced" && IsPreWithCode(node),
            FencedCodeBlock
        );
        yield return TurndownRule.ForTags((_, _, options) => "\n\n" + options.Hr + "\n\n", "hr");
        yield return new TurndownRule(
            (node, _) =>
                TurndownDom.NodeName(node) == "A"
                && !string.IsNullOrEmpty(((IElement)node).GetAttribute("href")),
            InlineLink
        );
        yield return TurndownRule.ForTags(
            (content, _, options) =>
                content.TrimJs().Length == 0
                    ? string.Empty
                    : options.EmDelimiter + content + options.EmDelimiter,
            "em",
            "i"
        );
        yield return TurndownRule.ForTags(
            (content, _, options) =>
                content.TrimJs().Length == 0
                    ? string.Empty
                    : options.StrongDelimiter + content + options.StrongDelimiter,
            "strong",
            "b"
        );
        yield return new TurndownRule(
            (node, _) =>
            {
                var hasSiblings =
                    DefuddleDom.PreviousSibling(node) != null
                    || DefuddleDom.NextSibling(node) != null;
                var isCodeBlock =
                    node.Parent != null
                    && TurndownDom.NodeName(node.Parent) == "PRE"
                    && !hasSiblings;
                return TurndownDom.NodeName(node) == "CODE" && !isCodeBlock;
            },
            Code
        );
        yield return TurndownRule.ForTags(Image, "img");
    }

    public static string CleanAttribute(string? attribute) =>
        string.IsNullOrEmpty(attribute)
            ? string.Empty
            : AttributeNewlines.Replace(attribute!, "\n");

    private static bool IsPreWithCode(INode node) =>
        TurndownDom.NodeName(node) == "PRE"
        && node.FirstChild != null
        && TurndownDom.NodeName(node.FirstChild) == "CODE";

    private static string Heading(string content, INode node, TurndownOptions options)
    {
        var level = node.NodeName[1] - '0';
        if (options.HeadingStyle == "setext" && level < 3)
        {
            var underline = new string(level == 1 ? '=' : '-', content.Length);
            return "\n\n" + content + "\n" + underline + "\n\n";
        }

        return "\n\n" + new string('#', level) + " " + content + "\n\n";
    }

    private static string Blockquote(string content, INode node, TurndownOptions options)
    {
        content = content.Trim('\n');
        content = string.Join("\n", content.Split('\n').Select(line => "> " + line));
        return "\n\n" + content + "\n\n";
    }

    private static string List(string content, INode node, TurndownOptions options)
    {
        var parent = node.Parent;
        if (
            parent != null
            && TurndownDom.NodeName(parent) == "LI"
            && ((IElement)parent).LastElementChild == node
        )
        {
            return "\n" + content;
        }

        return "\n\n" + content + "\n\n";
    }

    private static string ListItem(string content, INode node, TurndownOptions options)
    {
        content = content.TrimStart('\n').TrimEndNewlinesToOne().Replace("\n", "\n    ");
        var prefix = options.BulletListMarker + "   ";
        var parent = (IElement)node.Parent!;
        if (TurndownDom.NodeName(parent) == "OL")
        {
            var start = parent.GetAttribute("start");
            var index = 0;
            foreach (var child in parent.Children)
            {
                if (child == node)
                {
                    break;
                }

                index++;
            }

            prefix =
                (!string.IsNullOrEmpty(start) ? ParseJsNumber(start!) + index : index + 1).ToString(
                    CultureInfo.InvariantCulture
                ) + ".  ";
        }

        return prefix
            + content
            + (
                DefuddleDom.NextSibling(node) != null
                && !content.EndsWith("\n", StringComparison.Ordinal)
                    ? "\n"
                    : string.Empty
            );
    }

    // Number(start) for the integers an attribute can hold. NaN is not representable: it prints as such.
    private static double ParseJsNumber(string value) =>
        double.TryParse(
            value.TrimJs(),
            NumberStyles.Float,
            CultureInfo.InvariantCulture,
            out var parsed
        )
            ? parsed
            : double.NaN;

    private static string FencedCodeBlock(string content, INode node, TurndownOptions options)
    {
        var codeElement = (IElement)node.FirstChild!;
        var className = codeElement.GetAttribute("class") ?? string.Empty;
        var languageMatch = LanguageClass.Match(className);
        var language = languageMatch.Success ? languageMatch.Groups[1].Value : string.Empty;
        var code = codeElement.TextContent;
        var fenceChar = options.Fence[0];
        var fenceSize = 3;
        var fenceInCode = new Regex(
            "^" + Regex.Escape(fenceChar.ToString()) + "{3,}",
            RegexOptions.Multiline,
            RegexTimeout
        );
        foreach (Match match in fenceInCode.Matches(code))
        {
            if (match.Length >= fenceSize)
            {
                fenceSize = match.Length + 1;
            }
        }

        var fence = new string(fenceChar, fenceSize);
        if (code.EndsWith("\n", StringComparison.Ordinal))
        {
            code = code.Substring(0, code.Length - 1);
        }

        return "\n\n" + fence + language + "\n" + code + "\n" + fence + "\n\n";
    }

    private static string InlineLink(string content, INode node, TurndownOptions options)
    {
        var element = (IElement)node;
        var href = element.GetAttribute("href") ?? string.Empty;
        href = Regex.Replace(href, @"([()])", @"\$1", RegexOptions.None, RegexTimeout);
        var title = CleanAttribute(element.GetAttribute("title"));
        if (title.Length > 0)
        {
            title = " \"" + title.Replace("\"", "\\\"") + "\"";
        }

        return "[" + content + "](" + href + title + ")";
    }

    private static string Code(string content, INode node, TurndownOptions options)
    {
        if (content.Length == 0)
        {
            return string.Empty;
        }

        content = Newlines.Replace(content, " ");
        var extraSpace = CodeExtraSpace.IsMatch(content) ? " " : string.Empty;
        var delimiter = "`";
        var runs = new HashSet<string>(
            BackticksRuns.Matches(content).Cast<Match>().Select(m => m.Value)
        );
        while (runs.Contains(delimiter))
        {
            delimiter += "`";
        }

        return delimiter + extraSpace + content + extraSpace + delimiter;
    }

    private static string Image(string content, INode node, TurndownOptions options)
    {
        var element = (IElement)node;
        var alt = CleanAttribute(element.GetAttribute("alt"));
        var src = element.GetAttribute("src") ?? string.Empty;
        var title = CleanAttribute(element.GetAttribute("title"));
        var titlePart = title.Length > 0 ? " \"" + title + "\"" : string.Empty;
        return src.Length > 0 ? "![" + alt + "](" + src + titlePart + ")" : string.Empty;
    }

    private static string TrimEndNewlinesToOne(this string value)
    {
        var end = value.Length;
        while (end > 0 && value[end - 1] == '\n')
        {
            end--;
        }

        return end == value.Length ? value : value.Substring(0, end) + "\n";
    }
}
