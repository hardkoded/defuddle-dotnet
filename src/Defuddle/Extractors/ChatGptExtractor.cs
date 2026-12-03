// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using AngleSharp.Dom;

namespace Defuddle;

/// <summary>Extracts ChatGPT conversations. Maps to <c>ChatGPTExtractor</c> in <c>defuddle/src/extractors/chatgpt.ts</c>.</summary>
internal sealed class ChatGPTExtractor : ConversationExtractor
{
    private static readonly TimeSpan s_regexTimeout = TimeSpan.FromSeconds(2);

    // Look for spans containing citation links (a[target=_blank][rel=noopener]), replacing the entire structure. Also capture
    // an optional preceding ZeroWidthSpace.
    private static readonly Regex s_citationPattern = new(
        "(&ZeroWidthSpace;)?(<span[^>]*?>\\s*(?:<span[^>]*?>\\s*)*<a(?=[^>]*?href=\"([^\"]+)\")(?=[^>]*?target=\"_blank\")(?=[^>]*?rel=\"noopener\")[^>]*?>[\\s\\S]*?</a>\\s*(?:</span>\\s*)+)",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant,
        s_regexTimeout
    );

    private static readonly Regex s_emptyParagraph = new(
        @"<p[^>]*>\s*</p>",
        RegexOptions.CultureInvariant,
        s_regexTimeout
    );

    private static readonly Regex s_trailingColon = new(
        @":\s*\z",
        RegexOptions.CultureInvariant,
        s_regexTimeout
    );

    private static readonly Regex s_www = new(
        @"^www\.",
        RegexOptions.CultureInvariant,
        s_regexTimeout
    );

    private readonly IHtmlCollection<IElement> _turns;
    private List<ConversationFootnote> _footnotes = [];
    private int _footnoteCounter;
    private List<ConversationMessage>? _cachedMessages;

    public ChatGPTExtractor(
        IDocument document,
        string url,
        IReadOnlyList<JsonNode?>? schemaOrgData,
        ExtractorOptions? options
    )
        : base(document, url, schemaOrgData, options)
    {
        _turns = document.QuerySelectorAll("[data-testid^=\"conversation-turn-\"]");
    }

    public override bool CanExtract() => _turns.Length > 0;

    protected override IReadOnlyList<ConversationMessage> ExtractMessages()
    {
        if (_cachedMessages != null)
        {
            return _cachedMessages;
        }

        var messages = new List<ConversationMessage>();
        _footnotes = [];
        _footnoteCounter = 0;

        foreach (var turn in _turns)
        {
            // Get the localized author text from the sr-only heading and clean it
            var authorElement = turn.QuerySelector("h4.sr-only, h5.sr-only, h6.sr-only");
            var authorText = s_trailingColon.Replace(
                (authorElement?.TextContent ?? string.Empty).Trim(),
                string.Empty
            );

            // ChatGPT can split one assistant turn into multiple message elements
            var messageEls = turn.QuerySelectorAll("[data-message-author-role]")
                .Where(el =>
                    ReferenceEquals(el.Closest("[data-testid^=\"conversation-turn-\"]"), turn)
                )
                .ToList();
            var messageEl = messageEls.FirstOrDefault();
            var currentAuthorRole = messageEl?.GetAttribute("data-message-author-role")
                ?? string.Empty;

            // Assistant turns may have content before and after the Thought section, so merge all message content fragments for
            // the turn.
            var contentHtmlParts = messageEls
                .SelectMany(el =>
                {
                    var contentElements = GetMessageContentElements(el);
                    return contentElements.Count > 0
                        ? contentElements.Select(contentEl => contentEl.InnerHtml)
                        : [el.InnerHtml];
                })
                .ToList();
            var messageContent = string.Join(
                "\n",
                contentHtmlParts.Count > 0 ? contentHtmlParts : [turn.InnerHtml]
            );
            messageContent = messageContent.Replace("​", string.Empty);

            // Remove specific elements from the message content
            var tempDiv = Document.CreateElement("div");
            tempDiv.AppendChild(DefuddleDom.ParseHtml(Document, messageContent));
            foreach (var el in tempDiv.QuerySelectorAll("h4.sr-only, h5.sr-only, h6.sr-only"))
            {
                el.Remove();
            }

            messageContent = tempDiv.InnerHtml;

            // Process inline references using regex to find the containers
            messageContent = s_citationPattern.Replace(messageContent, ReplaceCitation);

            var cleanupDiv = Document.CreateElement("div");
            cleanupDiv.AppendChild(DefuddleDom.ParseHtml(Document, messageContent));
            foreach (var el in cleanupDiv.QuerySelectorAll("span[data-state=\"closed\"]"))
            {
                el.Remove();
            }

            messageContent = cleanupDiv.InnerHtml;

            // Clean up any stray empty paragraph tags
            messageContent = s_emptyParagraph.Replace(messageContent, string.Empty);

            messages.Add(
                new ConversationMessage
                {
                    Author = authorText,
                    Content = messageContent.Trim(),
                    Metadata = new Dictionary<string, string>
                    {
                        ["role"] = currentAuthorRole.Length > 0 ? currentAuthorRole : "unknown",
                    },
                }
            );
        }

        _cachedMessages = messages;
        return messages;
    }

    protected override IReadOnlyList<ConversationFootnote> GetFootnotes() => _footnotes;

    protected override ConversationMetadata GetMetadata()
    {
        var title = GetTitle();
        var messages = ExtractMessages();
        return new ConversationMetadata
        {
            Title = title,
            Site = "ChatGPT",
            Url = Url,
            MessageCount = messages.Count,
            Description = $"ChatGPT conversation with {messages.Count} messages",
        };
    }

    private static List<IElement> GetMessageContentElements(IElement messageEl)
    {
        const string contentSelector = ".markdown, .whitespace-pre-wrap";
        var candidates = new List<IElement>();
        if (messageEl.Matches(contentSelector))
        {
            candidates.Add(messageEl);
        }

        candidates.AddRange(messageEl.QuerySelectorAll(contentSelector));
        return candidates
            .Where(candidate =>
                !candidates.Any(other =>
                    !ReferenceEquals(other, candidate) && other.Contains(candidate)
                )
            )
            .ToList();
    }

    private string ReplaceCitation(Match match)
    {
        var url = match.Groups[3].Value;
        string domain;
        var fragmentText = string.Empty;
        try
        {
            if (!Uri.TryCreate(url, UriKind.Absolute, out var parsed))
            {
                throw new UriFormatException(url);
            }

            // Extract domain without www.
            domain = s_www.Replace(parsed.IdnHost, string.Empty);

            // Extract and decode the fragment text if it exists
            var hashParts = url.Split(["#:~:text="], StringSplitOptions.None);
            if (hashParts.Length > 1)
            {
                fragmentText = DecodeUriComponent(hashParts[1]);
                fragmentText = fragmentText.Replace("%2C", ",");
                var parts = fragmentText.Split(',');
                if (parts.Length > 1 && parts[0].Trim().Length > 0)
                {
                    fragmentText = $" — {parts[0].Trim()}...";
                }
                else if (parts[0].Trim().Length > 0)
                {
                    fragmentText = $" — {fragmentText.Trim()}";
                }
                else
                {
                    fragmentText = string.Empty;
                }
            }
        }
        catch (Exception exception)
            when (exception
                    is UriFormatException
                        or FormatException
                        or System.Text.DecoderFallbackException
            )
        {
            domain = url;
            fragmentText = string.Empty;
        }

        // Check if this URL already exists in our footnotes
        var footnoteIndex = _footnotes.FindIndex(fn => fn.Url == url);
        int footnoteNumber;
        if (footnoteIndex == -1)
        {
            _footnoteCounter++;
            footnoteNumber = _footnoteCounter;
            _footnotes.Add(
                new ConversationFootnote
                {
                    Url = url,
                    Text =
                        $"<a href=\"{DefuddleDom.EscapeHtml(url)}\">{DefuddleDom.EscapeHtml(domain)}</a>{DefuddleDom.EscapeHtml(fragmentText)}",
                }
            );
        }
        else
        {
            footnoteNumber = footnoteIndex + 1;
        }

        // Return just the footnote reference, replacing the ZWS (if captured) and the entire span structure
        return $"<sup id=\"fnref:{footnoteNumber}\"><a href=\"#fn:{footnoteNumber}\">{footnoteNumber}</a></sup>";
    }

    /// <summary>Strict <c>decodeURIComponent</c>: malformed escapes and invalid UTF-8 throw.</summary>
    private static string DecodeUriComponent(string value)
    {
        var bytes = new List<byte>(value.Length);
        var i = 0;
        while (i < value.Length)
        {
            if (value[i] == '%')
            {
                if (
                    i + 2 >= value.Length
                    || !Uri.IsHexDigit(value[i + 1])
                    || !Uri.IsHexDigit(value[i + 2])
                )
                {
                    throw new FormatException("URI malformed");
                }

                bytes.Add(Convert.ToByte(value.Substring(i + 1, 2), 16));
                i += 3;
            }
            else
            {
                var end = value.IndexOf('%', i);
                if (end < 0)
                {
                    end = value.Length;
                }

                bytes.AddRange(System.Text.Encoding.UTF8.GetBytes(value.Substring(i, end - i)));
                i = end;
            }
        }

        return new System.Text.UTF8Encoding(false, true).GetString([.. bytes]);
    }

    private string GetTitle()
    {
        // Try to get the page title first
        var pageTitle = Document.Title?.Trim();
        if (!string.IsNullOrEmpty(pageTitle) && pageTitle != "ChatGPT")
        {
            return pageTitle!;
        }

        // Fall back to first user message
        var firstUserTurn = _turns.Length > 0 ? _turns[0].QuerySelector(".text-message") : null;
        if (firstUserTurn != null)
        {
            var text = firstUserTurn.TextContent ?? string.Empty;

            // Truncate to first 50 characters if longer
            return text.Length > 50 ? text.Substring(0, 50) + "..." : text;
        }

        return "ChatGPT Conversation";
    }
}
