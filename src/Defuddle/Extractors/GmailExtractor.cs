// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

using System.Globalization;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using AngleSharp.Dom;

namespace Defuddle;

/// <summary>
/// Extracts Gmail threads. Maps to <c>GmailExtractor</c> in <c>defuddle/src/extractors/gmail.ts</c>.
/// Gmail's class names are obfuscated but stable, and identical in every UI locale (<c>.adn.ads</c> message row,
/// <c>h2.hP</c> subject, <c>.gD</c> sender, <c>.g3</c> date, <c>.a3s</c> body). Match on them, never on visible text.
/// </summary>
internal sealed class GmailExtractor : BaseExtractor
{
    // Everything that is not message text. The removal pipeline never sees extractor
    // output, so this is the only chance to strip any of it.
    private static readonly string s_removeSelectors = string.Join(
        ", ",
        [
            // Quoted history. Every message is rendered separately, so quotes are duplicates.
            // Matched structurally because the attribution line ("On … wrote:") is localized.
            ".gmail_quote", // Gmail desktop and mobile
            ".gmail_attr",
            ".gmail_extra",
            "blockquote[type=\"cite\"]", // Apple Mail, Thunderbird, Outlook
            ".moz-cite-prefix",
            "blockquote[style*=\"border-left\"]", // Gmail mobile quote without a class
            ".yahoo_quoted", // Yahoo Mail
            // Gmail UI widgets, injected inside the body and so surviving the .a3s boundary.
            ".a6S", // image hover toolbar (Download / Add to Drive / Save to Photos)
            ".adL", // block collapsed behind the "…" button: quoted history, repeated signatures
            ".h5", // that collapsed block when not wrapped in .adL
            ".adm", // the "…" toggle and its container
            ".ajR",
            ".ajT",
            ".h4",
            ".yj6qo", // zero-height spacer around collapsed blocks
        ]
    );

    private const string MediaSelector =
        "img, picture, video, audio, iframe, svg, canvas, object, embed";

    // Tags that wrap part of a visual line, so line splitting has to see through them.
    // Extends the shared set with legacy and replaced-element tags that arbitrary
    // sender HTML still uses.
    private static readonly HashSet<string> s_inlineTags =
    [
        .. DefuddleConstants.InlineElements,
        "bdi",
        "bdo",
        "big",
        "img",
        "kbd",
        "label",
        "s",
        "samp",
        "strike",
        "tt",
        "var",
        "wbr",
    ];

    private static readonly Regex s_quoteLine = new(
        // JavaScript's \s, which also matches U+00A0 and the Unicode spaces that .NET's ECMAScript \s leaves out.
        @"^[ \t-\r\u00a0\u1680\u2000-\u200a\u2028\u2029\u202f\u205f\u3000\ufeff]*>",
        RegexOptions.None,
        TimeSpan.FromSeconds(2)
    );

    private static readonly string[] s_yearlessFormats = ["MMM d", "MMMM d"];

    private static readonly Regex s_titleSuffix = new(
        @" - [^-]+ - Gmail\z",
        RegexOptions.None,
        TimeSpan.FromSeconds(2)
    );

    public GmailExtractor(
        IDocument document,
        string url,
        IReadOnlyList<JsonNode?>? schemaOrgData,
        ExtractorOptions? options
    )
        : base(document, url, schemaOrgData, options) { }

    public override bool CanExtract() => Document.QuerySelector(".adn.ads") != null;

    public override ExtractorResult Extract()
    {
        var messages = ExtractMessages();
        var rows =
            Options.IncludeReplies == IncludeReplies.None ? messages.Take(1).ToList() : messages;

        // An email thread is linear, so every message is a top-level comment.
        var commentData = rows.Select(m => new CommentData
        {
            Author = m.Author,
            Date = m.Date,
            Content = m.Content,
            Depth = 0,
        });
        var commentsHtml = DefuddleComments.BuildCommentTree(commentData);

        // Not BuildContentHtml(): a thread is comments-only, so its post block and
        // "Comments" heading would come out empty.
        var contentHtml =
            $"<article data-defuddle><div class=\"gmail comments\">{commentsHtml}</div></article>";

        var subject = GetSubject();
        var first = messages.Count > 0 ? messages[0] : null;
        var count = messages.Count.ToString(CultureInfo.InvariantCulture);

        var extracted = new Dictionary<string, string> { ["messageCount"] = count };
        if (!string.IsNullOrEmpty(first?.Email))
        {
            extracted["postAuthor"] = first!.Email;
        }

        return new ExtractorResult
        {
            Content = contentHtml,
            ContentHtml = contentHtml,
            ExtractedContent = extracted,
            Variables = new Dictionary<string, string>
            {
                ["title"] = subject,
                ["author"] = first?.Author ?? string.Empty,
                ["site"] = "Gmail",
                ["published"] = ToIsoDate(first?.Date),
                ["description"] = !string.IsNullOrEmpty(first?.Author)
                    ? $"Gmail thread from {first!.Author} with {count} messages"
                    : $"Gmail thread with {count} messages",
            },
        };
    }

    private static bool IsBlank(INode node)
    {
        if (node is not IElement element)
        {
            return (node.TextContent ?? string.Empty).TrimJs().Length == 0;
        }

        if ((node.TextContent ?? string.Empty).TrimJs().Length != 0)
        {
            return false;
        }

        // Textless, but media still counts as content. QuerySelector only sees
        // descendants, so the element itself has to be tested separately.
        return !(element.Matches(MediaSelector) || element.QuerySelector(MediaSelector) != null);
    }

    // Removing quotes and chrome strands the <br> run that separated them from the
    // message. Only the trailing edge goes. Blank lines between paragraphs are the
    // message's own spacing.
    private static void TrimTrailingBlanks(INode el)
    {
        while (el.LastChild != null && IsBlank(el.LastChild))
        {
            el.RemoveChild(el.LastChild);
        }

        // The survivor holds text or media, but its own trailing edge still needs it.
        if (el.LastChild is IElement last)
        {
            TrimTrailingBlanks(last);
        }
    }

    // Plain-text messages (Apple Mail, most phone clients) quote with literal "> " lines
    // and no wrapper for REMOVE_SELECTORS to match, and Gmail collapses only the tail of
    // them. Drop every "> " line: it is a plain-text convention, not a localized string.
    private static void StripPlainTextQuotes(IElement root)
    {
        // One line can span several nodes (a quoted line with an autolinked address is
        // text + <a> + text), so collect whole runs and test their combined text. The
        // terminating <br> joins its run so a dropped line takes its break with it.
        var lines = new List<List<INode>>();
        var line = new List<INode>();

        void EndLine()
        {
            lines.Add(line);
            line = [];
        }

        // Which wrappers to descend into, in one upward sweep from each <br>. Asking each
        // wrapper QuerySelector('br') instead rescans its subtree, twice on a hit.
        var splitsLines = new HashSet<INode>();
        foreach (var br in root.QuerySelectorAll("br"))
        {
            for (
                var p = br.ParentElement as INode;
                p != null && p != root && !splitsLines.Contains(p);
                p = p.Parent
            )
            {
                splitsLines.Add(p);
            }
        }

        void Walk(INode parent)
        {
            foreach (var node in parent.ChildNodes.ToArray())
            {
                if (node is not IElement element)
                {
                    line.Add(node);
                    continue;
                }

                var tag = element.LocalName.ToLowerInvariant();
                if (tag == "br")
                {
                    line.Add(node);
                    EndLine();
                }
                else if (s_inlineTags.Contains(tag))
                {
                    // An inline wrapper with no <br> belongs to the current line whole.
                    if (splitsLines.Contains(node))
                    {
                        Walk(node);
                    }
                    else
                    {
                        line.Add(node);
                    }
                }
                else
                {
                    // A block child both ends the enclosing line and starts fresh.
                    EndLine();
                    Walk(node);
                    EndLine();
                }
            }
        }

        Walk(root);
        EndLine();

        // Mutate only after the walk so removals cannot disturb the traversal.
        foreach (var nodes in lines)
        {
            var text = string.Concat(nodes.Select(node => node.TextContent ?? string.Empty));
            if (!s_quoteLine.IsMatch(text))
            {
                continue;
            }

            foreach (var node in nodes)
            {
                node.Parent?.RemoveChild(node);
            }
        }
    }

    // Local calendar parts, not UTC: the title carries no timezone, so it parses as
    // local time and converting to UTC rolls an evening timestamp into the next day west
    // of Greenwich. Locale-formatted titles that fail to parse yield '' rather than a
    // wrong date.
    private static string ToIsoDate(string? date)
    {
        // `new Date()` reads English only. .NET also reads dates such as "2026年5月13日 23:02" with the invariant culture.
        if (string.IsNullOrEmpty(date) || date!.Any(c => c > '\x7f' && char.IsLetter(c)))
        {
            return string.Empty;
        }

        // `new Date()` reads a month and a day without a year as a date of 2001, where .NET assumes the current year.
        if (
            DateTime.TryParseExact(
                date,
                s_yearlessFormats,
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out var yearless
            )
        )
        {
            return new DateTime(2001, yearless.Month, 1)
                .AddDays(yearless.Day - 1)
                .ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        }

        // A time without a date is invalid for `new Date()`. NoCurrentDateDefault leaves it in year 1 instead of today.
        return
            DateTime.TryParse(
                date,
                CultureInfo.InvariantCulture,
                DateTimeStyles.AssumeLocal | DateTimeStyles.NoCurrentDateDefault,
                out var parsed
            )
            && parsed.Year > 1
            ? parsed.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
            : string.Empty;
    }

    private List<GmailMessage> ExtractMessages()
    {
        var messages = new List<GmailMessage>();
        foreach (var row in Document.QuerySelectorAll(".adn.ads"))
        {
            var sender = row.QuerySelector(".gD");
            var senderName = sender?.GetAttribute("name")?.TrimJs();
            var author =
                !string.IsNullOrEmpty(senderName) ? senderName!
                : sender?.TextContent?.TrimJs() is { Length: > 0 } text ? text
                : "Unknown";
            var email = sender?.GetAttribute("email")?.TrimJs() ?? string.Empty;
            var content = GetMessageBody(row);
            if (content.Length == 0)
            {
                continue;
            }

            messages.Add(
                new GmailMessage
                {
                    Author = author,
                    Email = email,
                    Date = GetDate(row),
                    Content = content,
                }
            );
        }

        return messages;
    }

    private static string GetDate(IElement row)
    {
        var dateEl = row.QuerySelector(".g3");
        var title = dateEl?.GetAttribute("title")?.TrimJs();
        if (!string.IsNullOrEmpty(title))
        {
            return title!;
        }

        return dateEl?.TextContent?.TrimJs() ?? string.Empty;
    }

    private static string GetMessageBody(IElement row)
    {
        var body = row.QuerySelector(".a3s");
        if (body == null)
        {
            return string.Empty;
        }

        // Clone so we strip quoted history and chrome without mutating the live page.
        var clone = (IElement)body.Clone(true);
        foreach (var el in clone.QuerySelectorAll(s_removeSelectors))
        {
            el.Remove();
        }

        StripPlainTextQuotes(clone);
        TrimTrailingBlanks(clone);
        return clone.InnerHtml.TrimJs();
    }

    private string GetSubject()
    {
        var subject = Document.QuerySelector("h2.hP")?.TextContent?.TrimJs();
        if (!string.IsNullOrEmpty(subject))
        {
            return subject!;
        }

        // Fall back to the document title: "<subject> - <account> - Gmail"
        var pageTitle = Document.Title?.TrimJs() ?? string.Empty;
        var stripped = s_titleSuffix.Replace(pageTitle, string.Empty).TrimJs();
        return stripped.Length > 0 ? stripped : "Gmail thread";
    }

    private sealed class GmailMessage
    {
        public string Author { get; init; } = string.Empty;

        public string Email { get; init; } = string.Empty;

        public string Date { get; init; } = string.Empty;

        public string Content { get; init; } = string.Empty;
    }
}
