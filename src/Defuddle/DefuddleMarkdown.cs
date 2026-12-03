// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using AngleSharp.Dom;

namespace Defuddle;

/// <summary>Converts the extracted content to markdown. Maps to <c>defuddle/src/markdown.ts</c>.</summary>
internal static class DefuddleMarkdown
{
    /// <summary>When Turndown throws, defuddle returns this message followed by the raw HTML.</summary>
    public const string PartialConversionPrefix = "Partial conversion completed with errors";

    private static readonly TimeSpan RegexTimeout = TimeSpan.FromSeconds(2);

    private const RegexOptions Ignore = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant;

    private static readonly Regex WidthDescriptor = new(
        @"^([0-9]+)w,?\z",
        RegexOptions.None,
        RegexTimeout
    );
    private static readonly Regex DensityDescriptor = new(
        @"^[0-9]+(?:\.[0-9]+)?x,?\z",
        RegexOptions.None,
        RegexTimeout
    );
    private static readonly Regex EntityLike = new(
        @"&(?=#[0-9]+;|#x[0-9a-f]+;|[a-z][0-9a-z]*;)",
        Ignore,
        RegexTimeout
    );
    private static readonly Regex ControlOrAngle = new(
        @"[<>\u0000-\u001f\u007f]",
        RegexOptions.None,
        RegexTimeout
    );
    private static readonly Regex AnyWhitespace = new(@"\s", RegexOptions.None, RegexTimeout);
    private static readonly Regex Parentheses = new(@"([()])", RegexOptions.None, RegexTimeout);
    private static readonly Regex LineBreaks = new(@"[\r\n]+", RegexOptions.None, RegexTimeout);
    private static readonly Regex FootnoteIdUnsafe = new(
        @"[^a-z0-9_-]",
        RegexOptions.None,
        RegexTimeout
    );
    private static readonly Regex BacktickRun = new(@"`+", RegexOptions.None, RegexTimeout);
    private static readonly Regex LeadingSpaces = new(@"\s*\n\s*", RegexOptions.None, RegexTimeout);
    private static readonly Regex BlankLines = new(@"\n\s*\n", RegexOptions.None, RegexTimeout);
    private static readonly Regex MathTagBlock = new(
        @"<(?=[!?/]|[a-z][a-z0-9-]*(?:[\s/>]|\z)|[a-z][a-z0-9+.-]*:)",
        Ignore,
        RegexTimeout
    );
    private static readonly Regex MathTagInline = new(
        @"<(?=[!?/]|[a-z][a-z0-9-]*[\s/>]|[a-z][a-z0-9+.-]*:)",
        Ignore,
        RegexTimeout
    );
    private static readonly Regex BracketBeforeLink = new(
        @"\](?=[(:[])",
        RegexOptions.None,
        RegexTimeout
    );
    private static readonly Regex LiteralMathCommand = new(
        @"\\(?:text[a-z]*|mbox|hbox|vbox|verb|url|href|operatorname|tag|label|ref|eqref)(?![a-z])",
        Ignore,
        RegexTimeout
    );
    private static readonly Regex BlankQuoteLineRun = new(
        @"^([ \t]*>[ \t>]*)(?:\n[ \t]*>[ \t>]*)+$",
        RegexOptions.Multiline,
        RegexTimeout
    );
    private static readonly Regex Wbr = new(@"<wbr\s*/?>", Ignore, RegexTimeout);
    private static readonly Regex TitleLine = new(
        @"^# [^\r\n\u2028\u2029]+\n+",
        RegexOptions.None,
        RegexTimeout
    );
    private static readonly Regex EmptyLinkLine = new(
        @"^[ \t]*(?<!!)\[\]\([^)]+\)[ \t]*\n",
        RegexOptions.Multiline,
        RegexTimeout
    );
    private static readonly Regex EmptyLink = new(
        @"(?<!!)\[\]\([^)]+\)",
        RegexOptions.None,
        RegexTimeout
    );
    private static readonly Regex ListMarker = new(
        @"^\s*(?:[-*+]|[0-9]+[.)])\s",
        RegexOptions.None,
        RegexTimeout
    );

    // Inline math opens with $ before a non-space and closes with $ after one, not before a digit, so
    // `$10<br>Children $5` isn't math.
    private static readonly Regex CellOneLine = new(
        @"```[\s\S]*?```|\$\$[\s\S]*?\$\$|\$(?=\S)(?:[^$]*?\S)?\$(?![0-9])",
        RegexOptions.None,
        RegexTimeout
    );
    private static readonly Regex NewlineRun = new(@"\n+", RegexOptions.None, RegexTimeout);
    private static readonly Regex TrailingNewlines = new(@"\n+\z", RegexOptions.None, RegexTimeout);
    private static readonly Regex InputTag = new(@"<input[^>]*>", RegexOptions.None, RegexTimeout);
    private static readonly Regex FootnoteSuffix = new(
        @"-[0-9]+\z",
        RegexOptions.None,
        RegexTimeout
    );
    private static readonly Regex NbspEntity = new(
        @"&amp;nbsp;|&nbsp;",
        RegexOptions.None,
        RegexTimeout
    );

    // A fence delimiter, after any blockquote markers and list indentation. Maps to FENCE_LINE of
    // utils/code-fences.ts.
    private static readonly Regex FenceLine = new(
        @"^(?:[ \t]*>)*[ \t]*(`{3,}|~{3,})([^\r\n]*)\r?\z",
        RegexOptions.None,
        RegexTimeout
    );

    // Invalid CommonMark names expose the tag as Markdown text.
    private static readonly Regex HtmlTagName = new(
        @"^[A-Za-z][A-Za-z0-9-]*\z",
        RegexOptions.None,
        RegexTimeout
    );
    private static readonly Regex HtmlAttributeName = new(
        @"^[A-Za-z_:][A-Za-z0-9_.:-]*\z",
        RegexOptions.None,
        RegexTimeout
    );

    // Inline HTML still parses Markdown; blank lines end HTML blocks.
    private static readonly Regex MarkdownUnsafeChars = new(
        @"[\n\r&<>""'`\\\[\]]",
        RegexOptions.None,
        RegexTimeout
    );

    private static readonly HashSet<string> VoidElements = new(StringComparer.Ordinal)
    {
        "area",
        "base",
        "br",
        "col",
        "embed",
        "hr",
        "img",
        "input",
        "link",
        "meta",
        "param",
        "source",
        "track",
        "wbr",
    };

    private static readonly Regex BangBeforeImage = new(
        @"!(?=!\[|\[!\[)",
        RegexOptions.None,
        RegexTimeout
    );
    private static readonly Regex ThreeNewlines = new(@"\n{3,}", RegexOptions.None, RegexTimeout);
    private static readonly Regex EscapeAngleStart = new(
        @"<(?=/?[A-Za-z][A-Za-z0-9-]*(?:\s|/?>))",
        RegexOptions.None,
        RegexTimeout
    );
    private static readonly Regex EscapeAngleTail = new(
        @"<(?=[^<>\s]*\z)",
        RegexOptions.None,
        RegexTimeout
    );
    private static readonly Regex AutolinkLike = new(
        @"<([^<>\s]+)>",
        RegexOptions.None,
        RegexTimeout
    );
    private static readonly Regex YoutubeSource = new(
        @"(?:youtube\.com|youtube-nocookie\.com|youtu\.be)",
        RegexOptions.None,
        RegexTimeout
    );
    private static readonly Regex TwitterSource = new(
        @"(?:twitter\.com|x\.com)",
        RegexOptions.None,
        RegexTimeout
    );
    private static readonly Regex YoutubeMatch = new(
        @"(?:https?://)?(?:www\.)?(?:youtube\.com|youtube-nocookie\.com|youtu\.be)/(?:embed/|watch\?v=)?([a-zA-Z0-9_-]+)",
        RegexOptions.None,
        RegexTimeout
    );
    private static readonly Regex TweetDirect = new(
        @"(?:https?://)?(?:www\.)?(?:twitter\.com|x\.com)/([A-Za-z0-9_]+)/status/([0-9]+)",
        RegexOptions.None,
        RegexTimeout
    );
    private static readonly Regex TweetEmbed = new(
        @"(?:https?://)?(?:platform\.)?twitter\.com/embed/Tweet\.html\?.*?id=([0-9]+)",
        RegexOptions.None,
        RegexTimeout
    );
    private static readonly Regex LanguageClass = new(
        @"language-([A-Za-z0-9_]+)",
        RegexOptions.None,
        RegexTimeout
    );
    private static readonly Regex EnumerateTag = new(
        @"^<span class=""ltx_tag ltx_tag_item"">[0-9]+\.</span>\s*",
        RegexOptions.None,
        RegexTimeout
    );
    private static readonly Regex CalloutType = new(@"^[a-z0-9_-]+\z", Ignore, RegexTimeout);
    private static readonly Regex LatexSource = new(
        @"\\[a-zA-Z]+|[_^{}]|[$&]|\\\\|\\begin\{",
        RegexOptions.None,
        RegexTimeout
    );
    private static readonly Regex HyphenatedWords = new(
        @"[a-zA-Z]{3,}-[a-zA-Z]{2,}",
        RegexOptions.None,
        RegexTimeout
    );
    private static readonly Regex LatexEnvironment = new(
        @"\\begin\{[^}]+\}",
        RegexOptions.None,
        RegexTimeout
    );
    private static readonly Regex BareMatrix = new(
        @"^\\begin\{matrix\}([\s\S]*?)\\end\{matrix\}\z",
        RegexOptions.None,
        RegexTimeout
    );
    private static readonly Regex Letter = new(@"[\p{L}\p{N}]", RegexOptions.None, RegexTimeout);
    private static readonly Regex BackrefTail = new(@"\s*↩︎\z", RegexOptions.None, RegexTimeout);

    private static readonly HashSet<string> MathMlNodeNames = new(StringComparer.Ordinal)
    {
        "annotation",
        "maction",
        "math",
        "menclose",
        "merror",
        "mfenced",
        "mfrac",
        "mi",
        "mmultiscripts",
        "mn",
        "mo",
        "mover",
        "mpadded",
        "mphantom",
        "mprescripts",
        "mroot",
        "mrow",
        "ms",
        "mspace",
        "msqrt",
        "mstyle",
        "msub",
        "msubsup",
        "msup",
        "mtable",
        "mtd",
        "mtext",
        "mtr",
        "munder",
        "munderover",
        "none",
        "semantics",
    };

    private static readonly HashSet<string> ComplexMathMlNodeNames = new(StringComparer.Ordinal)
    {
        "menclose",
        "mfrac",
        "mmultiscripts",
        "mover",
        "mroot",
        "msqrt",
        "msub",
        "msubsup",
        "msup",
        "mtable",
        "mtd",
        "mtr",
        "munder",
        "munderover",
    };

    private static readonly string[] TableAllowedAttributes =
    {
        "src",
        "href",
        "style",
        "align",
        "width",
        "height",
        "rowspan",
        "colspan",
        "bgcolor",
        "scope",
        "valign",
        "headers",
    };

    /// <summary>Converts the HTML of the extracted content to markdown. Maps to <c>createMarkdownContent</c>.</summary>
    public static string CreateMarkdownContent(string content) =>
        CreateMarkdownContent(content, null);

    // Tests pass a failing converter, as upstream tests do by mocking Turndown.
    internal static string CreateMarkdownContent(string content, Func<string, string>? convert)
    {
        var turndownService = CreateService();
        try
        {
            // Strip <wbr> tags: word break hints that are invisible in browsers but would insert
            // unwanted spaces during the conversion.
            content = Wbr.Replace(content, string.Empty);
            var markdown = convert?.Invoke(content) ?? turndownService.Turndown(content);

            // Remove the title from the beginning of the content if it exists.
            var titleMatch = TitleLine.Match(markdown);
            if (titleMatch.Success)
            {
                markdown = markdown.Substring(titleMatch.Length);
            }

            markdown = TransformOutsideCodeFences(markdown, text =>
            {
                // Remove empty links such as [](example.com), and the lines they leave empty, but not
                // image links.
                text = EmptyLinkLine.Replace(text, string.Empty);
                text = EmptyLink.Replace(text, string.Empty);

                // Add a space between an exclamation mark and image syntax, so "Yey!![IMG](url)"
                // does not read as part of the image markup.
                text = BangBeforeImage.Replace(text, "! ");

                // Remove consecutive newlines more than two.
                text = ThreeNewlines.Replace(text, "\n\n");

                // Collapse runs of blank blockquote lines that start with a >.
                return BlankQuoteLineRun.Replace(text, "$1");
            });
            return markdown.TrimJs();
        }
        catch (Exception exception)
            when (exception is not OperationCanceledException and not OutOfMemoryException)
        {
            var fence = new string('`', Math.Max(3, LongestBacktickRun(content) + 1));
            return PartialConversionPrefix
                + ". Original HTML:\n\n"
                + fence
                + "html\n"
                + content
                + "\n"
                + fence;
        }
    }

    // Marks the lines of a Markdown document that belong to fenced code blocks, delimiters included. Maps to
    // fencedLines of utils/code-fences.ts.
    internal static bool[] FencedLines(IReadOnlyList<string> lines)
    {
        string? openFence = null;
        var result = new bool[lines.Count];
        for (var i = 0; i < lines.Count; i++)
        {
            var match = FenceLine.Match(lines[i]);
            if (openFence == null)
            {
                // A backtick fence's info string can't hold a backtick, so "```a```" is inline code.
                if (
                    match.Success
                    && !(match.Groups[1].Value[0] == '`' && match.Groups[2].Value.Contains('`'))
                )
                {
                    openFence = match.Groups[1].Value;
                }

                result[i] = openFence != null;
                continue;
            }

            if (
                match.Success
                && match.Groups[1].Value[0] == openFence[0]
                && match.Groups[1].Length >= openFence.Length
                && match.Groups[2].Value.TrimJs().Length == 0
            )
            {
                openFence = null;
            }

            result[i] = true;
        }

        return result;
    }

    // Applies a text transform to a Markdown document without changing its fenced code blocks. Maps to
    // transformOutsideCodeFences of utils/code-fences.ts.
    internal static string TransformOutsideCodeFences(
        string markdown,
        Func<string, string> transform
    )
    {
        var lines = markdown.Split('\n');
        var inFence = FencedLines(lines);
        if (Array.IndexOf(inFence, true) < 0)
        {
            return transform(markdown);
        }

        // A private use character that the document does not contain.
        var privateUse = ((char)0xE000).ToString();
        var marker = privateUse;
        while (markdown.Contains(marker))
        {
            marker += privateUse;
        }

        var blocks = new Dictionary<string, string>(StringComparer.Ordinal);
        var outside = new List<string>();
        for (var i = 0; i < lines.Length; i++)
        {
            if (!inFence[i])
            {
                outside.Add(lines[i]);
                continue;
            }

            var start = i;
            while (i + 1 < lines.Length && inFence[i + 1])
            {
                i++;
            }

            var placeholder = marker + blocks.Count.ToString(CultureInfo.InvariantCulture) + marker;
            outside.Add(placeholder);
            blocks[placeholder] = string.Join("\n", lines, start, i - start + 1);
        }

        return string.Join(
            "\n",
            transform(string.Join("\n", outside))
                .Split('\n')
                .Select(line => blocks.TryGetValue(line, out var block) ? block : line)
        );
    }

    private static string EscapeEntityLike(string value) => EntityLike.Replace(value, "&amp;");

    private static string FormatMarkdownLinkDestination(string href)
    {
        if (DefuddleDom.IsDangerousUrl(href))
        {
            return string.Empty;
        }

        href = EscapeEntityLike(href).Replace("\\", "\\\\");
        href = ControlOrAngle.Replace(href, match => Uri.EscapeDataString(match.Value));
        if (!AnyWhitespace.IsMatch(href))
        {
            return Parentheses.Replace(href, "\\$1");
        }

        return "<" + href + ">";
    }

    private static string FormatMarkdownLinkTitle(string? title)
    {
        if (string.IsNullOrEmpty(title))
        {
            return string.Empty;
        }

        return " \""
            + DefuddleDom.EscapeHtml(LineBreaks.Replace(title!, " ")).Replace("\\", "\\\\")
            + "\"";
    }

    private static string FormatFootnoteId(string id) =>
        FootnoteIdUnsafe.Replace(id.ToLowerInvariant(), match =>
            "%" + ((int)match.Value[0]).ToString("x4", CultureInfo.InvariantCulture)
        );

    private static string DecodeFragment(string fragment)
    {
        try
        {
            return DefuddleMathBase.DecodeUriComponent(fragment);
        }
        catch (UriFormatException)
        {
            return fragment;
        }
    }

    private static int LongestBacktickRun(string code)
    {
        var longest = 0;
        foreach (Match match in BacktickRun.Matches(code))
        {
            longest = Math.Max(longest, match.Length);
        }

        return longest;
    }

    private static string FormatFencedCode(string code, string language = "")
    {
        var cleanCode = code.TrimJs();
        var safeLanguage = language.TrimJs();
        var firstWhitespace = safeLanguage.IndexOfAny(new[] { ' ', '\t', '\r', '\n', '\f', '\v' });
        if (firstWhitespace >= 0)
        {
            safeLanguage = safeLanguage.Substring(0, firstWhitespace);
        }

        safeLanguage = safeLanguage.Replace("`", string.Empty);

        // Table cells flatten fences into code spans, so count every backtick run.
        var fence = new string('`', Math.Max(3, LongestBacktickRun(cleanCode) + 1));
        return "\n" + fence + safeLanguage + "\n" + cleanCode + "\n" + fence + "\n";
    }

    private static string FormatCodeSpan(string code)
    {
        var text = LeadingSpaces.Replace(code, " ").TrimJs();
        var fence = new string('`', LongestBacktickRun(text) + 1);
        return fence + " " + text + " " + fence;
    }

    private static string FormatMath(string latex, bool block)
    {
        // Markdown without math support still parses HTML and links inside $...$.
        var tag = block ? MathTagBlock : MathTagInline;
        var safeLatex = BracketBeforeLink.Replace(
            tag.Replace(BlankLines.Replace(latex, "\n"), "< "),
            "] "
        );

        // Preserve significant spaces in text and literal arguments.
        if (safeLatex != latex && LiteralMathCommand.IsMatch(latex))
        {
            return block ? "\n" + FormatFencedCode(latex) + "\n" : FormatCodeSpan(latex);
        }

        return block ? "\n$$\n" + safeLatex + "\n$$\n" : "$" + safeLatex + "$";
    }

    private static string FormatEmbed(string url) =>
        "\n![](" + FormatMarkdownLinkDestination(url) + ")\n";

    // The href of a link around the image inside the figure, if any.
    private static string GetImageLinkHref(IElement img, IElement figure)
    {
        for (var parent = img.Parent; parent != null && parent != figure; parent = parent.Parent)
        {
            if (parent is IElement element && TurndownDom.NodeName(element) == "A")
            {
                return element.GetAttribute("href") ?? string.Empty;
            }
        }

        return string.Empty;
    }

    private static string EncodeMarkdownUnsafe(string value) =>
        MarkdownUnsafeChars.Replace(value, match =>
            "&#" + ((int)match.Value[0]).ToString(CultureInfo.InvariantCulture) + ";"
        );

    private static string SerializeInertHtml(INode node)
    {
        if (node.NodeType == NodeType.Text)
        {
            return EncodeMarkdownUnsafe(node.TextContent);
        }

        if (node is not IElement element)
        {
            return string.Empty;
        }

        var localName = element.LocalName;
        var lowerName = localName.ToLowerInvariant();
        if (lowerName is "noembed" or "noframes")
        {
            return string.Empty;
        }

        var children = string.Concat(element.ChildNodes.Select(SerializeInertHtml));

        // Raw-text elements are replaced so character references are decoded.
        var name = lowerName is "xmp" or "plaintext" ? "pre" : localName;
        if (!HtmlTagName.IsMatch(name))
        {
            return children;
        }

        var attributes = string.Concat(
            element
                .Attributes.Where(attribute => HtmlAttributeName.IsMatch(attribute.Name))
                .Select(attribute =>
                    " " + attribute.Name + "=\"" + EncodeMarkdownUnsafe(attribute.Value) + "\""
                )
        );
        return VoidElements.Contains(name.ToLowerInvariant())
            ? "<" + name + attributes + ">"
            : "<" + name + attributes + ">" + children + "</" + name + ">";
    }

    // Direct conversion can receive unsanitized HTML.
    private static string SanitizedOuterHtml(IElement element)
    {
        var clone = (IElement)element.Clone(true);
        return DefuddleDom.StripUnsafeElements(clone) ? string.Empty : SerializeInertHtml(clone);
    }

    private static string GetBestImageSrc(IElement node)
    {
        var srcset = node.GetAttribute("srcset");
        if (!string.IsNullOrEmpty(srcset))
        {
            var bestUrl = string.Empty;
            var bestWidth = 0;

            // Tokenize by whitespace instead of splitting on commas, because CDN image URLs can
            // contain commas in the URL path. Any token matching `Nw` is a width descriptor; the
            // preceding tokens form the URL.
            var tokens = srcset!
                .TrimJs()
                .Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
            var urlParts = new List<string>();
            foreach (var token in tokens)
            {
                var widthMatch = WidthDescriptor.Match(token);
                if (widthMatch.Success)
                {
                    if (
                        int.TryParse(
                            widthMatch.Groups[1].Value,
                            NumberStyles.None,
                            CultureInfo.InvariantCulture,
                            out var width
                        )
                        && urlParts.Count > 0
                        && width > bestWidth
                    )
                    {
                        var url = string.Join(" ", urlParts);
                        if (url.StartsWith(",", StringComparison.Ordinal))
                        {
                            url = url.Substring(1).TrimStart();
                        }

                        if (url.Length > 0 && !DefuddleDom.IsDangerousUrl(url))
                        {
                            bestWidth = width;
                            bestUrl = url;
                        }
                    }

                    urlParts.Clear();
                }
                else if (DensityDescriptor.IsMatch(token))
                {
                    // Density descriptor (e.g. 2x): not used for selection.
                    urlParts.Clear();
                }
                else
                {
                    urlParts.Add(token);
                }
            }

            if (bestUrl.Length > 0)
            {
                return bestUrl;
            }
        }

        return node.GetAttribute("src") ?? string.Empty;
    }

    private static TurndownService CreateService()
    {
        var turndownService = new TurndownService(
            new TurndownOptions
            {
                HeadingStyle = "atx",
                Hr = "---",
                BulletListMarker = "-",
                CodeBlockStyle = "fenced",
                EmDelimiter = "*",
                PreformattedCode = true,
                KeepReplacement = (_, node, _) =>
                {
                    var html = SanitizedOuterHtml((IElement)node);
                    return TurndownService.IsBlock(node) ? "\n\n" + html + "\n\n" : html;
                },
            }
        );

        // Escape tag-like sequences (e.g. a post titled "Monte<video>") in text nodes so CommonMark
        // renderers do not parse them as raw HTML and swallow the following content. Only escape "<"
        // that opens an HTML tag. Email/URL autolinks and "a < b" are left intact.
        turndownService.EscapeOverride = value =>
        {
            var escaped = TurndownService.BaseEscape(value);
            if (!escaped.Contains('<'))
            {
                return escaped;
            }

            escaped = EscapeAngleStart.Replace(escaped, "\\<");

            // A tag or autolink can span adjacent text nodes.
            escaped = EscapeAngleTail.Replace(escaped, "\\<", 1);
            return AutolinkLike.Replace(escaped, match =>
                DefuddleDom.IsDangerousUrl(match.Groups[1].Value, false)
                    ? "\\" + match.Value
                    : match.Value
            );
        };

        string EscapeInlineText(string value) =>
            EscapeEntityLike(
                TurndownService.BaseEscape(LineBreaks.Replace(value, " ")).Replace("<", "\\<")
            );

        // Rules added later win, so they are added in the order of upstream.
        turndownService.AddRule(
            new TurndownRule(
                (node, _) => TurndownDom.NodeName(node) == "TABLE",
                (content, node, _) => TableReplacement(turndownService, content, (IElement)node)
            )
        );

        turndownService.Remove("style", "script");

        // Keep iframes, video, audio, sup, and sub elements.
        turndownService.Keep("iframe", "video", "audio", "sup", "sub", "svg", "math");

        turndownService.AddRule(TurndownRule.ForTags((content, _, _) => content, "button"));

        turndownService.AddRule(
            TurndownRule.ForTags(
                (content, node, _) =>
                {
                    // Remove trailing newlines/spaces from content.
                    content = content.TrimJs();

                    // A ul/ol directly inside another ul/ol (not in a li).
                    var parentName =
                        node.Parent == null ? string.Empty : TurndownDom.NodeName(node.Parent);
                    if (parentName == "UL" || parentName == "OL")
                    {
                        // Tab indentation for malformed markup.
                        return string.Join(
                                "\n",
                                content
                                    .Split('\n')
                                    .Select(line => line.Length > 0 ? "\t" + line : line)
                            ) + "\n";
                    }

                    // Add a newline before the list if it's a top-level list.
                    return "\n" + content + "\n";
                },
                "ul",
                "ol"
            )
        );

        // Lists with tab indentation.
        turndownService.AddRule(TurndownRule.ForTags(ListItemReplacement, "li"));

        turndownService.AddRule(
            TurndownRule.ForTags(
                (content, node, _) =>
                {
                    var element = (IElement)node;

                    // A gallery's own figures convert one by one.
                    if (element.QuerySelector("figure") != null)
                    {
                        return content;
                    }

                    var images = element.QuerySelectorAll("img").ToList();
                    var figcaption = element.QuerySelector("figcaption");
                    if (images.Count == 0)
                    {
                        return content;
                    }

                    // If the figure contains <p> elements outside of <figcaption>, it is a content
                    // wrapper (e.g. Medium's layout), not an image figure.
                    var hasParagraphsOutsideFigcaption = element
                        .QuerySelectorAll("p")
                        .Any(p =>
                        {
                            var ancestor = p.Parent;
                            while (ancestor != null && ancestor != node)
                            {
                                if (TurndownDom.NodeName(ancestor) == "FIGCAPTION")
                                {
                                    return false;
                                }

                                ancestor = ancestor.Parent;
                            }

                            return true;
                        });
                    if (hasParagraphsOutsideFigcaption)
                    {
                        return content;
                    }

                    var imageMarkdown = string.Join(
                        "\n\n",
                        images
                            .Select(img =>
                            {
                                var alt = EscapeInlineText(img.GetAttribute("alt") ?? string.Empty);
                                var src = FormatMarkdownLinkDestination(GetBestImageSrc(img));
                                if (src.Length == 0)
                                {
                                    return alt;
                                }

                                var href = GetImageLinkHref(img, element);
                                var image = "![" + alt + "](" + src + ")";
                                return href.Length > 0
                                    ? "[" + image + "](" + FormatMarkdownLinkDestination(href) + ")"
                                    : image;
                            })
                            .Where(image => image.Length > 0)
                    );
                    var caption = string.Empty;
                    if (figcaption != null)
                    {
                        var tagSpan = figcaption.QuerySelector(".ltx_tag_figure");
                        var tagText = tagSpan?.TextContent.TrimJs() ?? string.Empty;
                        var captionMarkdown = turndownService.Turndown(figcaption.InnerHtml);

                        // Combine tag and processed caption.
                        caption = (EscapeInlineText(tagText) + " " + captionMarkdown).TrimJs();
                    }

                    return imageMarkdown + "\n\n" + caption + "\n\n";
                },
                "figure"
            )
        );

        // Prefer the highest-resolution image from srcset over the small fallback in src.
        turndownService.AddRule(
            TurndownRule.ForTags(
                (content, node, _) =>
                {
                    var element = (IElement)node;
                    var alt = EscapeInlineText(element.GetAttribute("alt") ?? string.Empty);
                    var src = FormatMarkdownLinkDestination(GetBestImageSrc(element));
                    var titlePart = FormatMarkdownLinkTitle(element.GetAttribute("title"));
                    return src.Length > 0
                        ? "![" + alt + "](" + src + titlePart + ")"
                        : string.Empty;
                },
                "img"
            )
        );

        // Use Obsidian format for YouTube embeds and tweets.
        turndownService.AddRule(
            new TurndownRule(
                (node, _) =>
                {
                    var src = (node as IElement)?.GetAttribute("src");
                    return !string.IsNullOrEmpty(src)
                        && (YoutubeSource.IsMatch(src!) || TwitterSource.IsMatch(src!));
                },
                (content, node, _) =>
                {
                    var src = ((IElement)node).GetAttribute("src");
                    if (!string.IsNullOrEmpty(src))
                    {
                        var youtubeMatch = YoutubeMatch.Match(src!);
                        if (youtubeMatch.Success && youtubeMatch.Groups[1].Length > 0)
                        {
                            return FormatEmbed(
                                "https://www.youtube.com/watch?v=" + youtubeMatch.Groups[1].Value
                            );
                        }

                        // Direct URL: /user/status/id.
                        var tweetDirectMatch = TweetDirect.Match(src!);
                        if (tweetDirectMatch.Success)
                        {
                            return FormatEmbed(
                                "https://x.com/"
                                    + tweetDirectMatch.Groups[1].Value
                                    + "/status/"
                                    + tweetDirectMatch.Groups[2].Value
                            );
                        }

                        // Platform embed: ?id=.
                        var tweetEmbedMatch = TweetEmbed.Match(src!);
                        if (tweetEmbedMatch.Success)
                        {
                            return FormatEmbed(
                                "https://x.com/i/status/" + tweetEmbedMatch.Groups[1].Value
                            );
                        }
                    }

                    return content;
                }
            )
        );

        turndownService.AddRule(
            TurndownRule.ForTags((content, _, _) => "==" + content + "==", "mark")
        );

        turndownService.AddRule(
            new TurndownRule(
                (node, _) =>
                {
                    var name = TurndownDom.NodeName(node);
                    return name == "DEL" || name == "S" || name == "STRIKE";
                },
                (content, _, _) => "~~" + content + "~~"
            )
        );

        turndownService.AddRule(
            TurndownRule.ForTags(
                (content, node, _) =>
                {
                    var element = (IElement)node;
                    var href = element.GetAttribute("href");
                    if (string.IsNullOrEmpty(href))
                    {
                        return content;
                    }

                    var title = FormatMarkdownLinkTitle(element.GetAttribute("title"));
                    var destination = FormatMarkdownLinkDestination(href!);
                    if (destination.Length == 0)
                    {
                        return content;
                    }

                    return "[" + content + "](" + destination + title + ")";
                },
                "a"
            )
        );

        // A rule for complex link structures.
        turndownService.AddRule(
            new TurndownRule(
                (node, _) =>
                    TurndownDom.NodeName(node) == "A"
                    && node.ChildNodes.Length > 1
                    && node.ChildNodes.Any(child =>
                    {
                        var name = TurndownDom.NodeName(child);
                        return name.Length == 2
                            && name[0] == 'H'
                            && name[1] >= '1'
                            && name[1] <= '6';
                    }),
                (content, node, _) =>
                {
                    var element = (IElement)node;
                    var href = element.GetAttribute("href");
                    var title = element.GetAttribute("title");

                    // Extract the heading, keeping the heading tag.
                    var headingNode = element.QuerySelector("h1, h2, h3, h4, h5, h6");
                    var headingContent =
                        headingNode != null
                            ? turndownService.Turndown(headingNode.OuterHtml)
                            : string.Empty;

                    // Remove the heading from the content.
                    headingNode?.Remove();

                    // Convert the remaining content.
                    var remainingContent = turndownService.Turndown(element.InnerHtml);

                    var markdown = headingContent + "\n\n" + remainingContent + "\n\n";
                    var destination = FormatMarkdownLinkDestination(href ?? string.Empty);
                    if (destination.Length > 0)
                    {
                        markdown +=
                            "[View original](" + destination + FormatMarkdownLinkTitle(title) + ")";
                    }

                    return markdown;
                }
            )
        );

        turndownService.AddRule(
            new TurndownRule(
                (node, _) =>
                    TurndownDom.NodeName(node) == "OL"
                    && ((IElement)node).ClassList.Contains("ltx_enumerate"),
                (content, node, _) =>
                {
                    var items = ((IElement)node).Children.Select(
                        (item, index) =>
                        {
                            var itemContent = EnumerateTag.Replace(item.InnerHtml, string.Empty);
                            return (index + 1).ToString(CultureInfo.InvariantCulture)
                                + ". "
                                + turndownService.Turndown(itemContent);
                        }
                    );
                    return "\n\n" + string.Join("\n\n", items) + "\n\n";
                }
            )
        );

        turndownService.AddRule(
            new TurndownRule(
                (node, _) =>
                {
                    var id = (node as IElement)?.GetAttribute("id");
                    return TurndownDom.NodeName(node) == "SUP"
                        && id != null
                        && id.StartsWith("fnref:", StringComparison.Ordinal);
                },
                (content, node, _) =>
                {
                    var element = (IElement)node;
                    var referenceId = element.GetAttribute("id")!.Substring("fnref:".Length);

                    // Nested conversions may not contain the footnote definition.
                    var linkHref = element.QuerySelector("a[href^=\"#fn:\"]")?.GetAttribute("href");
                    var linkedId = DecodeFragment(
                        linkHref == null ? string.Empty : linkHref.Substring("#fn:".Length)
                    );
                    var ownerDocument = element.Owner;
                    var primaryId =
                        linkedId.Length > 0 ? linkedId
                        : ownerDocument?.GetElementById("fn:" + referenceId) != null ? referenceId
                        : FootnoteSuffix.Replace(referenceId, string.Empty);
                    return "[^" + FormatFootnoteId(primaryId) + "]";
                }
            )
        );

        // Footnotes list.
        turndownService.AddRule(
            new TurndownRule(
                (node, _) =>
                    TurndownDom.NodeName(node) == "OL"
                    && node.Parent is IElement parent
                    && parent.GetAttribute("id") == "footnotes",
                (content, node, _) =>
                {
                    var references = ((IElement)node)
                        .Children.ToArray()
                        .Select(li =>
                        {
                            string? id = null;
                            var liId = li.GetAttribute("id");
                            if (liId != null)
                            {
                                if (liId.StartsWith("fn:", StringComparison.Ordinal))
                                {
                                    id = ReplaceFirst(liId, "fn:", string.Empty);
                                }
                                else
                                {
                                    var tail = liId.Split('/').Last();
                                    var index = tail.IndexOf(
                                        "cite_note-",
                                        StringComparison.Ordinal
                                    );
                                    id =
                                        index >= 0 && tail.Length > index + "cite_note-".Length
                                            ? tail.Substring(index + "cite_note-".Length)
                                            : liId;
                                }
                            }

                            // Remove the leading sup element if its content matches the footnote id.
                            var supElement = li.QuerySelector("sup");
                            if (supElement != null && supElement.TextContent.TrimJs() == id)
                            {
                                supElement.Remove();
                            }

                            var referenceContent = turndownService.Turndown(li.InnerHtml);

                            // Remove the backlink from the footnote content.
                            var cleanedContent = BackrefTail
                                .Replace(referenceContent, string.Empty)
                                .TrimJs();
                            return "[^"
                                + FormatFootnoteId(id ?? string.Empty)
                                + "]: "
                                + cleanedContent;
                        });
                    return "\n\n" + string.Join("\n\n", references) + "\n\n";
                }
            )
        );

        // General removal rules for various website elements.
        turndownService.AddRule(
            new TurndownRule(
                (node, _) =>
                {
                    if (node is not IElement element)
                    {
                        return false;
                    }

                    // Remove the Defuddle backlink from the footnote content.
                    if (element.GetAttribute("href")?.Contains("#fnref") == true)
                    {
                        return true;
                    }

                    return element.ClassList.Contains("footnote-backref");
                },
                (_, _, _) => string.Empty
            )
        );

        turndownService.AddRule(
            new TurndownRule(
                (node, _) => TurndownDom.NodeName(node) == "PRE",
                (content, node, _) =>
                {
                    var codeElement = ((IElement)node).QuerySelector("code");
                    if (codeElement == null)
                    {
                        return content;
                    }

                    var language = NullIfEmpty(codeElement.GetAttribute("data-lang"))
                        ?? NullIfEmpty(codeElement.GetAttribute("data-language"))
                        ?? NullIfEmpty(
                            codeElement.GetAttribute("class") is { } className
                            && LanguageClass.Match(className) is { Success: true } match
                                ? match.Groups[1].Value
                                : null
                        )
                        ?? ((IElement)node).GetAttribute("data-language")
                        ?? string.Empty;
                    return FormatFencedCode(codeElement.TextContent, language);
                }
            )
        );

        turndownService.AddRule(
            new TurndownRule(
                (node, _) =>
                    TurndownDom.NodeName(node).ToLowerInvariant() == "math"
                    || (
                        node is IElement element
                        && (
                            element.ClassList.Contains("mwe-math-element")
                            || element.ClassList.Contains("mwe-math-fallback-image-inline")
                            || element.ClassList.Contains("mwe-math-fallback-image-display")
                        )
                    ),
                (content, node, _) => MathReplacement((IElement)node)
            )
        );

        turndownService.AddRule(
            new TurndownRule(
                (node, _) =>
                    node is IElement element
                    && (element.ClassList.Contains("math") || element.ClassList.Contains("katex")),
                (content, node, _) =>
                {
                    var element = (IElement)node;

                    // Try to find the original LaTeX content.
                    // 1. Check the data-latex attribute.
                    var latex = element.GetAttribute("data-latex");

                    // 2. If there is no data-latex, try .katex-mathml.
                    if (string.IsNullOrEmpty(latex))
                    {
                        var mathml = element.QuerySelector(
                            ".katex-mathml annotation[encoding=\"application/x-tex\"]"
                        );
                        latex = mathml?.TextContent ?? string.Empty;
                    }

                    // 3. If there is still no content, use the text content as fallback.
                    if (string.IsNullOrEmpty(latex))
                    {
                        latex = element.TextContent.TrimJs();
                    }

                    // Determine if it is an inline formula.
                    var mathElement = element.QuerySelector(".katex-mathml math");
                    var isInline =
                        element.ClassList.Contains("math-inline")
                        || (mathElement != null && mathElement.GetAttribute("display") != "block");
                    return FormatMath(latex!, !isInline);
                }
            )
        );

        // All callout types (GitHub alerts, Bootstrap alerts, callout asides) are standardized to
        // div.callout[data-callout].
        turndownService.AddRule(
            new TurndownRule(
                (node, _) =>
                    node is IElement element
                    && !string.IsNullOrEmpty(element.GetAttribute("data-callout"))
                    && element.ClassList.Contains("callout"),
                (content, node, _) =>
                {
                    var element = (IElement)node;
                    var rawType = NullIfEmpty(element.GetAttribute("data-callout")) ?? "note";
                    var type = CalloutType.IsMatch(rawType) ? rawType : "note";

                    // Fold indicator: "-" means collapsed, "+" means collapsible but open, absent means not foldable.
                    var fold = element.GetAttribute("data-callout-fold");
                    var foldIndicator = fold == "-" || fold == "+" ? fold : string.Empty;

                    // Extract the title from .callout-title-inner.
                    var titleInner = element
                        .QuerySelector(".callout-title-inner")
                        ?.TextContent.TrimJs();
                    var title = EscapeInlineText(
                        NullIfEmpty(titleInner)
                            ?? char.ToUpperInvariant(type[0]) + type.Substring(1)
                    );

                    // Remove the title from the DOM so it does not appear in the content.
                    element.QuerySelector(".callout-title")?.Remove();

                    // Convert again without the title element.
                    var contentElement = element.QuerySelector(".callout-content");
                    var calloutContent = turndownService.Turndown(
                        contentElement != null ? contentElement.InnerHtml : element.InnerHtml
                    );
                    var lines = calloutContent.TrimJs().Split('\n');
                    var quotedContent = string.Join("\n", lines.Select(line => "> " + line));
                    return "\n\n> [!"
                        + type
                        + "]"
                        + foldIndicator
                        + " "
                        + title
                        + "\n"
                        + quotedContent
                        + "\n\n";
                }
            )
        );

        return turndownService;
    }

    private static string? NullIfEmpty(string? value) => string.IsNullOrEmpty(value) ? null : value;

    private static string ReplaceFirst(string value, string search, string replacement)
    {
        var index = value.IndexOf(search, StringComparison.Ordinal);
        return index < 0
            ? value
            : value.Substring(0, index) + replacement + value.Substring(index + search.Length);
    }

    /// <summary>Checks that an element belongs to the ancestor table, not to a nested one. Maps to <c>isDirectTableChild</c>.</summary>
    private static bool IsDirectTableChild(IElement element, INode ancestor)
    {
        var parent = element.Parent;
        while (parent != null && parent != ancestor)
        {
            if (TurndownDom.NodeName(parent) == "TABLE")
            {
                return false;
            }

            parent = parent.Parent;
        }

        return parent == ancestor;
    }

    // A task list item starts with its checkbox, directly or inside a loose item's first paragraph. The
    // task-list-item class doesn't survive the attribute strip, so the position is what marks it.
    private static IElement? GetLeadingCheckbox(IElement li)
    {
        var parent = li;
        for (var depth = 0; depth < 2; depth++)
        {
            var first = parent.ChildNodes.FirstOrDefault(child =>
                !(child.NodeType == NodeType.Text && child.TextContent.TrimJs().Length == 0)
            );
            if (first is not IElement element)
            {
                return null;
            }

            var name = TurndownDom.NodeName(element);
            if (name == "INPUT")
            {
                return string.Equals(
                    element.GetAttribute("type"),
                    "checkbox",
                    StringComparison.OrdinalIgnoreCase
                )
                    ? element
                    : null;
            }

            if (name != "P")
            {
                return null;
            }

            parent = element;
        }

        return null;
    }

    private static string ListItemReplacement(string content, INode node, TurndownOptions options)
    {
        // Handle task list items.
        var checkbox = GetLeadingCheckbox((IElement)node);
        var taskListMarker = string.Empty;
        if (checkbox != null)
        {
            // Remove the checkbox from the content since we add a markdown checkbox.
            content = InputTag.Replace(content, string.Empty, 1);
            taskListMarker = checkbox.HasAttribute("checked") ? "[x] " : "[ ] ";
        }

        var lines = TrailingNewlines.Replace(content, string.Empty).Split('\n');
        var inFence = FencedLines(lines);

        // Keep one blank line between the item's blocks, so a paragraph, quote, table or code block after
        // the first line stays its own block. A nested list can follow its line directly, which keeps
        // tight lists tight. The lines are walked backwards to know the next line with content.
        var kept = new List<string>(lines.Length);
        string? next = null;
        for (var i = lines.Length - 1; i >= 0; i--)
        {
            var line = lines[i];
            if (line.Length > 0 || inFence[i])
            {
                kept.Add(i == 0 ? line : "\t" + line);
            }
            else if (i > 0 && lines[i - 1].Length > 0 && next != null && !ListMarker.IsMatch(next))
            {
                kept.Add(string.Empty);
            }

            if (line.Length > 0)
            {
                next = line;
            }
        }

        kept.Reverse();
        content = string.Join("\n", kept);

        var prefix = options.BulletListMarker + " ";
        var parent = node.Parent;

        if (parent is IElement parentElement && TurndownDom.NodeName(parent) == "OL")
        {
            var start = parentElement.GetAttribute("start");
            var index = 1;
            var position = 0;
            foreach (var child in parentElement.Children)
            {
                position++;
                if (child == node)
                {
                    index = position;
                    break;
                }
            }

            double number = index;
            if (!string.IsNullOrEmpty(start))
            {
                number = double.TryParse(
                    start!.TrimJs(),
                    NumberStyles.Float,
                    CultureInfo.InvariantCulture,
                    out var parsed
                )
                    ? parsed + index - 1
                    : double.NaN;
            }

            prefix = number.ToString(CultureInfo.InvariantCulture) + ". ";
        }

        return prefix
            + taskListMarker
            + content.TrimJs()
            + (
                DefuddleDom.NextSibling(node) != null
                && !content.EndsWith("\n", StringComparison.Ordinal)
                    ? "\n"
                    : string.Empty
            );
    }

    private static string TableReplacement(
        TurndownService turndownService,
        string content,
        IElement node
    )
    {
        // Check if it is an equation table (ArXiv, Wikipedia).
        if (
            node.ClassList.Contains("ltx_equation")
            || node.ClassList.Contains("ltx_eqn_table")
            || node.ClassList.Contains("numblk")
        )
        {
            return HandleNestedEquations(node);
        }

        // Detect layout tables (used for styling/positioning, not data).
        var hasNestedTables = node.QuerySelectorAll("table").Any(t => t != node);
        var directCells = node.QuerySelectorAll("td, th")
            .Where(el => IsDirectTableChild(el, node))
            .ToList();

        var captionElement = node.Children.FirstOrDefault(child =>
            TurndownDom.NodeName(child) == "CAPTION"
        );
        var caption =
            captionElement != null
                ? turndownService.Turndown(captionElement.InnerHtml).TrimJs()
                : string.Empty;
        var captionPrefix = caption.Length > 0 ? caption + "\n\n" : string.Empty;

        if (hasNestedTables || directCells.Count <= 1)
        {
            var directRows = node.QuerySelectorAll("tr")
                .Where(el => IsDirectTableChild(el, node))
                .ToList();
            var cellCounts = directRows
                .Select(tr => directCells.Count(cell => cell.Parent == tr))
                .ToList();
            var isSingleColumn =
                directRows.Count > 0 && cellCounts.Distinct().Count() == 1 && cellCounts[0] <= 1;

            // Layout tables are used for positioning, not data: a single column, or any table whose
            // cells embed nested tables. Flatten the cells' content; each nested data table is then
            // rendered as its own markdown table.
            if (isSingleColumn || hasNestedTables)
            {
                return "\n\n"
                    + captionPrefix
                    + turndownService.Turndown(
                        string.Concat(directCells.Select(cell => cell.InnerHtml))
                    )
                    + "\n\n";
            }
        }

        // Check if the table has colspan or rowspan.
        var hasComplexStructure = node.QuerySelectorAll("td, th")
            .Any(cell => cell.HasAttribute("colspan") || cell.HasAttribute("rowspan"));
        if (hasComplexStructure)
        {
            return "\n\n" + CleanupTableHtml(node) + "\n\n";
        }

        // Process simple tables. As upstream's DOM, the rows and cells are all the descendants in document
        // order (there are no nested tables here).
        var rows = node.QuerySelectorAll("tr")
            .Select(row =>
                row.QuerySelectorAll("td, th")
                    .Select(cell => FormatCell(turndownService.Turndown(cell.InnerHtml)))
                    .ToList()
            )
            .ToList();
        if (rows.Count == 0)
        {
            return content;
        }

        // A markdown table's width is fixed by its separator row; size every row to the widest one.
        var columnCount = rows.Max(r => r.Count);
        if (columnCount == 0)
        {
            return content;
        }

        string FormatRow(List<string> cells)
        {
            var padded = cells.Concat(
                Enumerable.Repeat(string.Empty, Math.Max(0, columnCount - cells.Count))
            );
            return "| " + string.Join(" | ", padded) + " |";
        }

        var separatorRow = "| " + string.Join(" | ", Enumerable.Repeat("---", columnCount)) + " |";
        var tableContent = string.Join(
            "\n",
            new[] { FormatRow(rows[0]), separatorRow }.Concat(rows.Skip(1).Select(FormatRow))
        );
        return "\n\n" + captionPrefix + tableContent + "\n\n";
    }

    // A Markdown table row is one line, so a cell's lines join with <br>, except inside math and code,
    // which stay on one line.
    private static string FormatCell(string markdown)
    {
        var oneLineSegments = CellOneLine.Replace(markdown, segment =>
            LeadingSpaces.Replace(segment.Value, " ")
        );
        var joined = string.Join(
            "<br>",
            NewlineRun
                .Split(oneLineSegments)
                .Select(line => line.TrimJs())
                .Where(line => line.Length > 0)
        );

        // Escape pipe characters.
        return joined.Replace("|", "\\|");
    }

    private static string HandleNestedEquations(IElement element)
    {
        var mathElements = element.QuerySelectorAll("math");
        if (mathElements.Length == 0)
        {
            return string.Empty;
        }

        return string.Join(
            "\n\n",
            mathElements.Select(mathElement =>
            {
                var annotation = mathElement.QuerySelector(
                    "annotation[encoding=\"application/x-tex\"]"
                );
                var latex = NullIfEmpty(annotation?.TextContent.TrimJs())
                    ?? NullIfEmpty(mathElement.GetAttribute("alttext")?.TrimJs());
                if (!string.IsNullOrEmpty(latex))
                {
                    var isInline =
                        mathElement.Closest(".ltx_eqn_inline, .mwe-math-element-inline") != null;
                    return FormatMath(latex!, !isInline);
                }

                return string.Empty;
            })
        );
    }

    private static string CleanupTableHtml(IElement element)
    {
        // Clean a clone of the table to avoid modifying the original DOM.
        var tableClone = (IElement)element.Clone(true);
        CleanElement(tableClone);
        return DefuddleDom.StripUnsafeElements(tableClone)
            ? string.Empty
            : SerializeInertHtml(tableClone);
    }

    private static void CleanElement(IElement element)
    {
        foreach (var attribute in element.Attributes.ToArray())
        {
            if (Array.IndexOf(TableAllowedAttributes, attribute.Name) < 0)
            {
                element.RemoveAttribute(attribute.Name);
            }
        }

        foreach (var child in element.Children)
        {
            CleanElement(child);
        }
    }

    private static string MathReplacement(IElement node)
    {
        var latex = ExtractLatex(node);

        // Remove leading and trailing whitespace.
        latex = latex.TrimJs();

        // Check if the math element is within a table.
        var isInTable = node.Closest("table") != null;

        // Check if it is an inline or block math element.
        if (
            !isInTable
            && (
                node.GetAttribute("display") == "block"
                || node.ClassList.Contains("mwe-math-fallback-image-display")
                || IsOnlyMathInParagraph(node)
                || (
                    node.Parent is IElement parent
                    && parent.ClassList.Contains("mwe-math-element")
                    && DefuddleDom.PreviousSibling(parent) is IElement previous
                    && TurndownDom.NodeName(previous).ToLowerInvariant() == "p"
                )
            )
        )
        {
            latex = FormatBlockLatex(latex);
            return FormatMath(latex, true);
        }

        // For inline math, ensure there is a space before and after only if needed.
        var prevNode = DefuddleDom.PreviousSibling(node);
        var nextNode = DefuddleDom.NextSibling(node);
        var prevText = prevNode?.TextContent ?? string.Empty;
        var nextText = nextNode?.TextContent ?? string.Empty;
        var prevChar = prevText.Length > 0 ? prevText.Substring(prevText.Length - 1) : string.Empty;
        var nextChar = nextText.Length > 0 ? nextText.Substring(0, 1) : string.Empty;
        var isStartOfLine =
            prevNode == null
            || (prevNode.NodeType == NodeType.Text && prevText.TrimJs().Length == 0);
        var isEndOfLine =
            nextNode == null
            || (nextNode.NodeType == NodeType.Text && nextText.TrimJs().Length == 0);

        // Turndown already moves edge whitespace outside the element.
        var text = node.TextContent;
        var leftSpace =
            !isStartOfLine
            && !(text.Length > 0 && TurndownDom.IsJsWhitespace(text[0]))
            && Letter.IsMatch(prevChar)
                ? " "
                : string.Empty;
        var rightSpace =
            !isEndOfLine
            && !(text.Length > 0 && TurndownDom.IsJsWhitespace(text[text.Length - 1]))
            && Letter.IsMatch(nextChar)
                ? " "
                : string.Empty;
        return leftSpace + FormatMath(latex, false) + rightSpace;
    }

    private static string ExtractLatex(IElement element)
    {
        var annotation = element.QuerySelector("annotation[encoding=\"application/x-tex\"]");
        if (annotation != null && annotation.TextContent.TrimJs().Length > 0)
        {
            return annotation.TextContent.TrimJs();
        }

        var latex = element.GetAttribute("data-latex");
        var alttext = element.GetAttribute("alttext");
        var hasMathMl = HasMathMlChildren(element);
        var hasComplexMathMl = HasComplexMathMlChildren(element);
        if (
            !string.IsNullOrEmpty(latex)
            && (!hasMathMl || IsTrustworthyLatexAttribute(latex!, hasComplexMathMl))
        )
        {
            return latex!.TrimJs();
        }

        if (
            !string.IsNullOrEmpty(alttext)
            && (!hasMathMl || IsTrustworthyLatexAttribute(alttext!, hasComplexMathMl))
        )
        {
            return alttext!.TrimJs();
        }

        // Fallback: convert MathML to LaTeX for renderers like MathJax SVG that embed no LaTeX.
        if (TurndownDom.NodeName(element).ToLowerInvariant() == "math" && hasMathMl)
        {
            var converted = ConvertMathMlToLatex(element);
            if (converted.Length > 0)
            {
                return converted;
            }
        }

        if (!string.IsNullOrEmpty(latex))
        {
            return latex!.TrimJs();
        }

        if (!string.IsNullOrEmpty(alttext))
        {
            return alttext!.TrimJs();
        }

        return string.Empty;
    }

    private static string ConvertMathMlToLatex(IElement element)
    {
        try
        {
            return DefuddleMathMlToLatex
                .Convert(NbspEntity.Replace(element.OuterHtml, "&#xA0;"))
                .TrimJs();
        }
        catch (FormatException)
        {
            // The conversion failed.
            return string.Empty;
        }
    }

    private static bool HasMathMlChildren(IElement element) =>
        element.Children.Any(child =>
            child.NamespaceUri == "http://www.w3.org/1998/Math/MathML"
            || MathMlNodeNames.Contains(TurndownDom.NodeName(child).ToLowerInvariant())
        );

    private static bool HasComplexMathMlChildren(IElement element)
    {
        if (ComplexMathMlNodeNames.Contains(TurndownDom.NodeName(element).ToLowerInvariant()))
        {
            return true;
        }

        return element.Children.Any(HasComplexMathMlChildren);
    }

    private static bool IsLikelyLatexSource(string value) => LatexSource.IsMatch(value);

    private static bool IsTrustworthyLatexAttribute(string value, bool hasComplexMathMl)
    {
        if (IsLikelyLatexSource(value))
        {
            return true;
        }

        var trimmed = value.TrimJs();
        if (trimmed.Length == 0)
        {
            return false;
        }

        if (hasComplexMathMl)
        {
            return false;
        }

        // Rendered prose fragments such as "fan-outfan-in" can be written into data-latex by
        // upstream normalizers. Keep simple symbolic text, but prefer MathML for hyphenated word fragments.
        return !HyphenatedWords.IsMatch(trimmed);
    }

    private static bool HasLatexEnvironment(string value) => LatexEnvironment.IsMatch(value);

    private static string FormatBlockLatex(string value)
    {
        var latex = value.TrimJs();
        if (latex.Length == 0)
        {
            return latex;
        }

        // mathml-to-latex wraps an unfenced <mtable> in a bare matrix environment. In block math
        // these are aligned equation systems rather than matrices, so realign at the & columns.
        var bareMatrix = BareMatrix.Match(latex);
        if (bareMatrix.Success && !HasLatexEnvironment(bareMatrix.Groups[1].Value))
        {
            return "\\begin{aligned}\n" + bareMatrix.Groups[1].Value.TrimJs() + "\n\\end{aligned}";
        }

        if (HasLatexEnvironment(latex))
        {
            return latex;
        }

        if (latex.Contains("\\\\") || latex.Contains('&'))
        {
            return "\\begin{aligned}\n" + latex + "\n\\end{aligned}";
        }

        return latex;
    }

    private static bool IsOnlyMathInParagraph(IElement element)
    {
        if (
            element.Parent is not IElement parent
            || TurndownDom.NodeName(parent).ToLowerInvariant() != "p"
        )
        {
            return false;
        }

        var elementChildren = parent.Children.ToArray();
        if (elementChildren.Length != 1 || elementChildren[0] != element)
        {
            return false;
        }

        return parent.ChildNodes.All(child =>
            child == element
            || (child.NodeType == NodeType.Text && child.TextContent.TrimJs().Length == 0)
        );
    }
}
