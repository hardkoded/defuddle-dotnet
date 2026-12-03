// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using AngleSharp.Dom;

namespace Defuddle;

/// <summary>Extracts Grok conversations. Maps to <c>GrokExtractor</c> in <c>defuddle/src/extractors/grok.ts</c>.</summary>
internal sealed class GrokExtractor : ConversationExtractor
{
    private static readonly TimeSpan s_regexTimeout = TimeSpan.FromSeconds(2);

    // Regex to find <a> tags, capture href and link text. A JavaScript dot does not match line terminators, including the U+2028 and U+2029 separators.
    private static readonly Regex s_linkPattern = new(
        "<a\\s+(?:[^>]*?\\s+)?href=\"([^\"]*)\"[^>]*>([^\\n\\r\\u2028\\u2029]*?)</a>",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant,
        s_regexTimeout
    );

    private static readonly Regex s_httpUrl = new(
        "^https?://",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant,
        s_regexTimeout
    );

    private static readonly Regex s_www = new(
        @"^www\.",
        RegexOptions.CultureInvariant,
        s_regexTimeout
    );

    private static readonly Regex s_grokSuffix = new(
        @"\s-\s*Grok\z",
        RegexOptions.CultureInvariant,
        s_regexTimeout
    );

    // Note: This selector relies heavily on CSS utility classes and may break if Grok's UI changes.
    private const string MessageContainerSelector =
        ".relative.group.flex.flex-col.justify-center.w-full";

    private readonly IHtmlCollection<IElement> _messageBubbles;
    private List<ConversationFootnote> _footnotes = [];
    private int _footnoteCounter;

    public GrokExtractor(
        IDocument document,
        string url,
        IReadOnlyList<JsonNode?>? schemaOrgData,
        ExtractorOptions? options
    )
        : base(document, url, schemaOrgData, options)
    {
        _messageBubbles = document.QuerySelectorAll(MessageContainerSelector);
    }

    public override bool CanExtract() => _messageBubbles.Length > 0;

    protected override IReadOnlyList<ConversationMessage> ExtractMessages()
    {
        var messages = new List<ConversationMessage>();
        _footnotes = [];
        _footnoteCounter = 0;

        if (_messageBubbles.Length == 0)
        {
            return messages;
        }

        foreach (var container in _messageBubbles)
        {
            // Note: Relies on layout classes 'items-end' and 'items-start' which might change.
            var isUserMessage = container.ClassList.Contains("items-end");
            var isGrokMessage = container.ClassList.Contains("items-start");
            if (!isUserMessage && !isGrokMessage)
            {
                // Skip elements that aren't clearly user or Grok messages
                continue;
            }

            var messageBubble = container.QuerySelector(".message-bubble");
            if (messageBubble == null)
            {
                // Skip if the core message bubble isn't found
                continue;
            }

            var content = string.Empty;
            var role = string.Empty;
            var author = string.Empty;
            if (isUserMessage)
            {
                // Assume user message bubble's textContent is the desired content.
                content = messageBubble.TextContent ?? string.Empty;
                role = "user";
                author = "You";
            }
            else
            {
                role = "assistant";
                author = "Grok";

                // Clone the bubble to modify it without affecting the original page
                var clonedBubble = (IElement)messageBubble.Clone(true);

                // Remove known non-content elements like the DeepSearch artifact
                clonedBubble
                    .QuerySelector(".relative.border.border-border-l1.bg-surface-base")
                    ?.Remove();
                content = clonedBubble.InnerHtml;

                // Process footnotes/links in the cleaned content
                content = ProcessFootnotes(content);
            }

            if (content.TrimJs().Length > 0)
            {
                messages.Add(
                    new ConversationMessage
                    {
                        Author = author,
                        Content = content.TrimJs(),
                        Metadata = new Dictionary<string, string> { ["role"] = role },
                    }
                );
            }
        }

        return messages;
    }

    protected override IReadOnlyList<ConversationFootnote> GetFootnotes() => _footnotes;

    protected override ConversationMetadata GetMetadata()
    {
        var title = GetTitle();
        var messageCount = _messageBubbles.Length;
        return new ConversationMetadata
        {
            Title = title,
            Site = "Grok",
            Url = Url,
            MessageCount = messageCount,
            Description = $"Grok conversation with {messageCount} messages",
        };
    }

    private string GetTitle()
    {
        // Try to get the page title first (more reliable)
        var pageTitle = Document.Title?.TrimJs();
        if (
            !string.IsNullOrEmpty(pageTitle)
            && pageTitle != "Grok"
            && !pageTitle!.StartsWith("Grok by ", StringComparison.Ordinal)
        )
        {
            // Remove ' - Grok' suffix if present
            return s_grokSuffix.Replace(pageTitle, string.Empty).TrimJs();
        }

        // Fallback: Find the first user message bubble and use its text content
        // Note: Still relies on 'items-end' class.
        var firstUserContainer = Document.QuerySelector($"{MessageContainerSelector}.items-end");
        var messageBubble = firstUserContainer?.QuerySelector(".message-bubble");
        if (messageBubble != null)
        {
            var text = messageBubble.TextContent?.TrimJs() ?? string.Empty;

            // Truncate to first 50 characters if longer
            return text.Length > 50 ? text.Substring(0, 50) + "..." : text;
        }

        return "Grok Conversation";
    }

    private string ProcessFootnotes(string content) => s_linkPattern.Replace(content, match =>
        {
            var url = match.Groups[1].Value;
            var linkText = match.Groups[2].Value;

            // Skip processing for internal anchor links, empty URLs, or non-http(s) protocols
            if (
                url.Length == 0
                || url.StartsWith("#", StringComparison.Ordinal)
                || !s_httpUrl.IsMatch(url)
            )
            {
                return match.Value;
            }

            // Check if this URL already exists in our footnotes
            var footnoteIndex = _footnotes.FindIndex(fn => fn.Url == url);
            if (footnoteIndex == -1)
            {
                // Create a new footnote if URL doesn't exist
                _footnoteCounter++;
                footnoteIndex = _footnoteCounter;
                // Keeps the full URL as the link text if it does not parse
                var shown = TryGetHostname(url, out var hostname)
                    ? s_www.Replace(hostname, string.Empty)
                    : url;
                _footnotes.Add(
                    new ConversationFootnote
                    {
                        Url = url,
                        Text =
                            $"<a href=\"{DefuddleDom.EscapeHtml(url)}\" target=\"_blank\" rel=\"noopener noreferrer\">{DefuddleDom.EscapeHtml(shown)}</a>",
                    }
                );
            }
            else
            {
                // The 1-based index of the existing footnote
                footnoteIndex += 1;
            }

            // Return the original link text wrapped with a footnote reference
            return $"{linkText}<sup id=\"fnref:{footnoteIndex}\" class=\"footnote-ref\"><a href=\"#fn:{footnoteIndex}\" class=\"footnote-link\">{footnoteIndex}</a></sup>";
        });
}
