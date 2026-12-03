// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

using System.Text;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using AngleSharp.Dom;
using AngleSharp.Html.Parser;

namespace Defuddle;

/// <summary>A message of a conversation. Maps to <c>ConversationMessage</c> in <c>defuddle/src/types/extractors.ts</c>.</summary>
internal sealed class ConversationMessage
{
    public string Author { get; init; } = string.Empty;

    /// <summary>Raw HTML: the one value the extractors build from page nodes they already serialized.</summary>
    public string Content { get; init; } = string.Empty;

    public string? Timestamp { get; init; }

    public Dictionary<string, string>? Metadata { get; init; }
}

/// <summary>A footnote of a conversation. Maps to <c>Footnote</c> in <c>defuddle/src/types/extractors.ts</c>.</summary>
internal sealed class ConversationFootnote
{
    public string Url { get; init; } = string.Empty;

    /// <summary>Raw HTML: the extractors escape it where they build it.</summary>
    public string Text { get; init; } = string.Empty;
}

/// <summary>The metadata of a conversation. Maps to <c>ConversationMetadata</c> in <c>defuddle/src/types/extractors.ts</c>.</summary>
internal sealed class ConversationMetadata
{
    public string Title { get; init; } = string.Empty;

    public string Site { get; init; } = string.Empty;

    public string Url { get; init; } = string.Empty;

    public int MessageCount { get; init; }

    public string? Description { get; init; }
}

/// <summary>Base class of the chat conversation extractors. Maps to <c>ConversationExtractor</c> in <c>defuddle/src/extractors/_conversation.ts</c>.</summary>
internal abstract class ConversationExtractor(
    IDocument document,
    string url,
    IReadOnlyList<JsonNode?>? schemaOrgData,
    ExtractorOptions? options
) : BaseExtractor(document, url, schemaOrgData, options)
{
    private static readonly TimeSpan s_regexTimeout = TimeSpan.FromSeconds(2);

    private static readonly Regex s_paragraph = new(
        @"<p[^>]*>[\s\S]*?</p>",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant,
        s_regexTimeout
    );

    private static readonly Regex s_dataAttributeKey = new(
        @"^[a-zA-Z][a-zA-Z0-9-]*\z",
        RegexOptions.CultureInvariant,
        s_regexTimeout
    );

    private static readonly Regex s_scheme = new(
        @"^[a-zA-Z][a-zA-Z0-9+.-]*:",
        RegexOptions.CultureInvariant,
        s_regexTimeout
    );

    private static readonly Regex s_specialScheme = new(
        @"^(?:https?|wss?|ftp|file):",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant,
        s_regexTimeout
    );

    protected abstract IReadOnlyList<ConversationMessage> ExtractMessages();

    protected abstract ConversationMetadata GetMetadata();

    protected virtual IReadOnlyList<ConversationFootnote> GetFootnotes() => [];

    public override ExtractorResult Extract()
    {
        var messages = ExtractMessages();
        var metadata = GetMetadata();
        var footnotes = GetFootnotes();
        var rawContentHtml = CreateContentHtml(messages, footnotes);

        // Create a temporary document to run Defuddle on our content
        var tempDoc = CreateTemporaryDocument();
        var container = tempDoc.CreateElement("article");
        container.AppendChild(DefuddleDom.ParseHtml(tempDoc, rawContentHtml));
        tempDoc.Body!.AppendChild(container);

        // Run Defuddle on our formatted content
        var defuddled = new DefuddleParser(
            tempDoc,
            new DefuddleOptions { Url = "about:blank" }
        ).Parse();
        var contentHtml = defuddled.Content;

        return new ExtractorResult
        {
            Content = contentHtml,
            ContentHtml = contentHtml,
            ExtractedContent = new Dictionary<string, string>
            {
                ["messageCount"] = messages.Count.ToString(
                    System.Globalization.CultureInfo.InvariantCulture
                ),
            },
            Variables = new Dictionary<string, string>
            {
                ["title"] = string.IsNullOrEmpty(metadata.Title) ? "Conversation" : metadata.Title,
                ["site"] = metadata.Site,
                ["description"] = string.IsNullOrEmpty(metadata.Description)
                    ? $"{metadata.Site} conversation with {messages.Count} messages"
                    : metadata.Description!,
                ["wordCount"] = defuddled.WordCount.ToString(
                    System.Globalization.CultureInfo.InvariantCulture
                ),
            },
        };
    }

    private static IDocument CreateTemporaryDocument() =>
        new HtmlParser().ParseDocument("<!doctype html><html><body></body></html>");

    /// <summary>
    /// The hostname of a URL as <c>new URL(url).hostname</c> gives it. <c>false</c> where the constructor throws: without a scheme
    /// <see cref="Uri"/> would still read a rooted path as a file URL on Unix.
    /// </summary>
    protected static bool TryGetHostname(string url, out string hostname)
    {
        hostname = string.Empty;
        var trimmed = url.Trim();
        if (!s_scheme.IsMatch(trimmed) || !Uri.TryCreate(trimmed, UriKind.Absolute, out var parsed))
        {
            return false;
        }

        // An opaque URL such as mailto: has no hostname, although Uri reads one from the address.
        if (
            !s_specialScheme.IsMatch(trimmed)
            && !trimmed
                .Substring(parsed.Scheme.Length + 1)
                .StartsWith("//", StringComparison.Ordinal)
        )
        {
            return true;
        }

        // The URL standard keeps the brackets of an IPv6 address.
        hostname = parsed.HostNameType == UriHostNameType.IPv6 ? parsed.Host : parsed.IdnHost;
        return true;
    }

    protected static string CreateContentHtml(
        IReadOnlyList<ConversationMessage> messages,
        IReadOnlyList<ConversationFootnote> footnotes
    )
    {
        var messagesHtml = new StringBuilder();
        for (var index = 0; index < messages.Count; index++)
        {
            var message = messages[index];
            var timestampHtml = !string.IsNullOrEmpty(message.Timestamp)
                ? $"<div class=\"message-timestamp\">{DefuddleDom.EscapeHtml(message.Timestamp!)}</div>"
                : string.Empty;

            // Check if content already has paragraph tags
            var hasParagraphs = s_paragraph.IsMatch(message.Content);

            // The one value that is deliberately raw: subclasses build it from page nodes they have already serialized.
            // Everything else here is escaped.
            var contentHtml = hasParagraphs ? message.Content : $"<p>{message.Content}</p>";

            // Add metadata to data attributes. The key becomes part of an attribute name, where escaping does not apply. A key
            // holding a space or a quote would start a new attribute, so restrict it to the characters a name can hold and drop
            // anything else.
            var dataAttributes =
                message.Metadata == null
                    ? string.Empty
                    : string.Join(
                        " ",
                        message
                            .Metadata.Where(pair => s_dataAttributeKey.IsMatch(pair.Key))
                            .Select(pair =>
                                $"data-{pair.Key}=\"{DefuddleDom.EscapeHtml(pair.Value)}\""
                            )
                    );

            if (index > 0)
            {
                messagesHtml.Append('\n');
            }

            messagesHtml
                .Append("\n\t\t\t<div class=\"message message-")
                .Append(DefuddleDom.EscapeHtml(message.Author.ToLowerInvariant()))
                .Append("\" ")
                .Append(dataAttributes)
                .Append(
                    ">\n\t\t\t\t<div class=\"message-header\">\n\t\t\t\t\t<p class=\"message-author\"><strong>"
                )
                .Append(DefuddleDom.EscapeHtml(message.Author))
                .Append("</strong></p>\n\t\t\t\t\t")
                .Append(timestampHtml)
                .Append("\n\t\t\t\t</div>\n\t\t\t\t<div class=\"message-content\">\n\t\t\t\t\t")
                .Append(contentHtml)
                .Append("\n\t\t\t\t</div>\n\t\t\t</div>")
                .Append(index < messages.Count - 1 ? "\n<hr>" : string.Empty);
        }

        // Add footnotes section if we have any. `footnote.Text` is raw HTML by contract (subclasses build a full <a> into it),
        // so it is escaped at each construction site instead of here.
        var footnotesHtml = string.Empty;
        if (footnotes.Count > 0)
        {
            var items = new StringBuilder();
            for (var index = 0; index < footnotes.Count; index++)
            {
                var number = (index + 1).ToString(
                    System.Globalization.CultureInfo.InvariantCulture
                );
                items
                    .Append("\n\t\t\t\t\t\t<li class=\"footnote\" id=\"fn:")
                    .Append(number)
                    .Append("\">\n\t\t\t\t\t\t\t<p>\n\t\t\t\t\t\t\t\t<a href=\"")
                    .Append(DefuddleDom.EscapeHtml(footnotes[index].Url))
                    .Append("\" target=\"_blank\">")
                    .Append(footnotes[index].Text)
                    .Append("</a>&nbsp;<a href=\"#fnref:")
                    .Append(number)
                    .Append(
                        "\" class=\"footnote-backref\">↩</a>\n\t\t\t\t\t\t\t</p>\n\t\t\t\t\t\t</li>\n\t\t\t\t\t"
                    );
            }

            footnotesHtml =
                $"\n\t\t\t<div id=\"footnotes\">\n\t\t\t\t<ol>\n\t\t\t\t\t{items}\n\t\t\t\t</ol>\n\t\t\t</div>";
        }

        return $"{messagesHtml.ToString().Trim()}\n{footnotesHtml}".Trim();
    }
}
