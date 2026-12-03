// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

using System.Text.Json.Nodes;
using AngleSharp.Dom;
using AngleSharp.Html.Dom;

namespace Defuddle;

/// <summary>Extracts Gemini conversations. Maps to <c>GeminiExtractor</c> in <c>defuddle/src/extractors/gemini.ts</c>.</summary>
internal sealed class GeminiExtractor : ConversationExtractor
{
    private readonly IHtmlCollection<IElement> _conversationContainers;
    private readonly List<ConversationFootnote> _footnotes = [];
    private int? _messageCount;

    public GeminiExtractor(
        IDocument document,
        string url,
        IReadOnlyList<JsonNode?>? schemaOrgData,
        ExtractorOptions? options
    )
        : base(document, url, schemaOrgData, options)
    {
        _conversationContainers = document.QuerySelectorAll("div.conversation-container");
    }

    public override bool CanExtract() => _conversationContainers.Length > 0;

    protected override IReadOnlyList<ConversationMessage> ExtractMessages()
    {
        _messageCount = 0;
        var messages = new List<ConversationMessage>();

        ExtractSources();

        foreach (var container in _conversationContainers)
        {
            var userQuery = container.QuerySelector("user-query");
            var queryText = userQuery?.QuerySelector(".query-text");
            if (queryText != null)
            {
                messages.Add(
                    new ConversationMessage
                    {
                        Author = "You",
                        Content = queryText.InnerHtml.TrimJs(),
                        Metadata = new Dictionary<string, string> { ["role"] = "user" },
                    }
                );
            }

            var modelResponse = container.QuerySelector("model-response");
            if (modelResponse != null)
            {
                var regularContent = modelResponse.QuerySelector(".model-response-text .markdown");
                var extendedContent = modelResponse.QuerySelector(
                    "#extended-response-markdown-content"
                );
                var contentElement = extendedContent ?? regularContent;
                if (contentElement != null)
                {
                    var tempDiv = Document.CreateElement("div");
                    tempDiv.AppendChild(DefuddleDom.ParseHtml(Document, contentElement.InnerHtml));
                    foreach (var el in tempDiv.QuerySelectorAll(".table-content"))
                    {
                        // `table-content` is a PARTIAL selector in defuddle (table of contents, will be removed), but a real
                        // table in Gemini (should be kept).
                        el.ClassList.Remove("table-content");
                    }

                    messages.Add(
                        new ConversationMessage
                        {
                            Author = "Gemini",
                            Content = tempDiv.InnerHtml.TrimJs(),
                            Metadata = new Dictionary<string, string> { ["role"] = "assistant" },
                        }
                    );
                }
            }
        }

        _messageCount = messages.Count;
        return messages;
    }

    private void ExtractSources()
    {
        foreach (var item in Document.QuerySelectorAll("browse-item"))
        {
            if (item.QuerySelector("a") is IHtmlAnchorElement link)
            {
                var url = ResolvedHref(link);
                var domain = link.QuerySelector(".domain")?.TextContent?.TrimJs() ?? string.Empty;
                var title = link.QuerySelector(".title")?.TextContent?.TrimJs() ?? string.Empty;
                if (!string.IsNullOrEmpty(url) && (domain.Length > 0 || title.Length > 0))
                {
                    _footnotes.Add(
                        new ConversationFootnote
                        {
                            Url = url,
                            Text = DefuddleDom.EscapeHtml(
                                title.Length > 0 ? $"{domain}: {title}" : domain
                            ),
                        }
                    );
                }
            }
        }
    }

    // `link.href` gives the attribute as written when there is no base to resolve it against. AngleSharp resolves it against
    // about:blank instead.
    private static string ResolvedHref(IHtmlAnchorElement link)
    {
        var href = link.Href ?? string.Empty;
        var attribute = link.GetAttribute("href");
        return
            attribute != null
            && href.StartsWith("about:", StringComparison.Ordinal)
            && !attribute.TrimJs().StartsWith("about:", StringComparison.OrdinalIgnoreCase)
            ? attribute
            : href;
    }

    protected override IReadOnlyList<ConversationFootnote> GetFootnotes() => _footnotes;

    protected override ConversationMetadata GetMetadata()
    {
        var title = GetTitle();
        var messageCount = _messageCount ?? ExtractMessages().Count;
        return new ConversationMetadata
        {
            Title = title,
            Site = "Gemini",
            Url = Url,
            MessageCount = messageCount,
            Description = $"Gemini conversation with {messageCount} messages",
        };
    }

    private string GetTitle()
    {
        var pageTitle = Document.Title?.TrimJs();
        if (
            !string.IsNullOrEmpty(pageTitle)
            && pageTitle != "Gemini"
            && !pageTitle!.Contains("Gemini", StringComparison.Ordinal)
        )
        {
            return pageTitle;
        }

        var researchTitle = Document.QuerySelector(".title-text")?.TextContent?.TrimJs();
        if (!string.IsNullOrEmpty(researchTitle))
        {
            return researchTitle!;
        }

        var firstUserQuery =
            _conversationContainers.Length > 0
                ? _conversationContainers[0].QuerySelector(".query-text")
                : null;
        if (firstUserQuery != null)
        {
            var text = firstUserQuery.TextContent ?? string.Empty;
            return text.Length > 50 ? text.Substring(0, 50) + "..." : text;
        }

        return "Gemini Conversation";
    }
}
