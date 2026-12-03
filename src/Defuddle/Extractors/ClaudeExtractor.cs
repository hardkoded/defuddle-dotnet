// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using AngleSharp.Dom;

namespace Defuddle;

/// <summary>Extracts Claude conversations. Maps to <c>ClaudeExtractor</c> in <c>defuddle/src/extractors/claude.ts</c>.</summary>
internal sealed class ClaudeExtractor : ConversationExtractor
{
    private static readonly TimeSpan s_regexTimeout = TimeSpan.FromSeconds(2);

    private static readonly Regex s_emptyParagraph = new(
        @"<p[^>]*>\s*</p>",
        RegexOptions.CultureInvariant,
        s_regexTimeout
    );

    private static readonly Regex s_claudeSuffix = new(
        " - Claude\\z",
        RegexOptions.CultureInvariant,
        s_regexTimeout
    );

    private readonly IHtmlCollection<IElement> _articles;

    public ClaudeExtractor(
        IDocument document,
        string url,
        IReadOnlyList<JsonNode?>? schemaOrgData,
        ExtractorOptions? options
    )
        : base(document, url, schemaOrgData, options)
    {
        // Find all message blocks - both user and assistant messages
        _articles = document.QuerySelectorAll(
            "div[data-testid=\"user-message\"], div[data-testid=\"assistant-message\"], div.font-claude-response"
        );
    }

    public override bool CanExtract() => _articles.Length > 0;

    protected override IReadOnlyList<ConversationMessage> ExtractMessages()
    {
        var messages = new List<ConversationMessage>();

        foreach (var article in _articles)
        {
            string role;
            string content;
            if (article.HasAttribute("data-testid"))
            {
                // Handle user messages
                if (article.GetAttribute("data-testid") == "user-message")
                {
                    role = "you";
                    content = article.InnerHtml;
                }
                else
                {
                    // Skip non-message elements
                    continue;
                }
            }
            else if (article.ClassList.Contains("font-claude-response"))
            {
                // Handle Claude messages
                role = "assistant";
                var assistantBody = article.QuerySelector(".standard-markdown") ?? article;
                content = assistantBody.InnerHtml;
            }
            else
            {
                // Skip unknown elements
                continue;
            }

            if (content.Length > 0)
            {
                // Normalize content similar to ChatGPT extractor
                content = s_emptyParagraph.Replace(
                    content.Replace("\u200B", string.Empty),
                    string.Empty
                );
                messages.Add(
                    new ConversationMessage
                    {
                        Author = role == "you" ? "You" : "Claude",
                        Content = content.TrimJs(),
                        Metadata = new Dictionary<string, string> { ["role"] = role },
                    }
                );
            }
        }

        return messages;
    }

    protected override ConversationMetadata GetMetadata()
    {
        var title = GetTitle();
        var messages = ExtractMessages();
        return new ConversationMetadata
        {
            Title = title,
            Site = "Claude",
            Url = Url,
            MessageCount = messages.Count,
            Description = $"Claude conversation with {messages.Count} messages",
        };
    }

    private string GetTitle()
    {
        // Try to get the page title first
        var pageTitle = Document.Title?.TrimJs();
        if (!string.IsNullOrEmpty(pageTitle) && pageTitle != "Claude")
        {
            // Remove ' - Claude' suffix if present
            return s_claudeSuffix.Replace(pageTitle!, string.Empty);
        }

        // Try to get title from header
        var headerTitle = Document.QuerySelector("header .font-tiempos")?.TextContent?.TrimJs();
        if (!string.IsNullOrEmpty(headerTitle))
        {
            return headerTitle!;
        }

        // Fall back to first user message
        var firstUserMessage =
            _articles.Length > 0
                ? _articles[0].QuerySelector("[data-testid=\"user-message\"]")
                : null;
        if (firstUserMessage != null)
        {
            var text = firstUserMessage.TextContent ?? string.Empty;

            // Truncate to first 50 characters if longer
            return text.Length > 50 ? text.Substring(0, 50) + "..." : text;
        }

        return "Claude Conversation";
    }
}
