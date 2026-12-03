// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using AngleSharp.Html.Parser;
using Xunit;

namespace Defuddle.Tests.ExtractorXss;

/// <summary>Maps to <c>describe('ConversationExtractor markup escaping')</c> in <c>tests/extractor-xss.test.ts</c>.</summary>
public sealed class ConversationExtractorMarkupEscapingTests
{
    [Fact]
    public void An_author_name_cannot_close_the_class_attribute()
    {
        var html = Build(Message("You\" onclick=\"alert(1)"));
        AssertNoExecutableAttributes(html);
        Assert.DoesNotContain("onclick=\"alert(1)\"", html);
    }

    [Fact]
    public void A_metadata_value_cannot_close_its_data_attribute()
    {
        var html = Build(Message(role: "user\" onmouseover=\"alert(1)"));
        AssertNoExecutableAttributes(html);
        Assert.DoesNotContain("onmouseover=\"alert(1)\"", html);
    }

    [Fact]
    public void A_timestamp_cannot_inject_markup()
    {
        var html = Build(Message(timestamp: "<img src=x onerror=alert(1)>"));
        AssertNoExecutableAttributes(html);
    }

    [Fact]
    public void A_footnote_url_cannot_close_the_href_attribute()
    {
        var html = Build(
            Message(),
            new ConversationFootnote
            {
                Url = "https://example.com/\" onmouseenter=\"alert(1)",
                Text = "example.com",
            }
        );
        AssertNoExecutableAttributes(html);
    }

    [Fact]
    public void Message_content_is_still_passed_through_as_HTML()
    {
        var html = Build(Message(content: "<p>Real <strong>markup</strong> survives.</p>"));
        Assert.Contains("<p>Real <strong>markup</strong> survives.</p>", html);
    }

    private static ConversationMessage Message(
        string author = "You",
        string content = "<p>hi</p>",
        string? timestamp = null,
        string role = "user"
    ) =>
        new()
        {
            Author = author,
            Content = content,
            Timestamp = timestamp,
            Metadata = new Dictionary<string, string> { ["role"] = role },
        };

    private static string Build(
        ConversationMessage message,
        params ConversationFootnote[] footnotes
    ) => TestConversationExtractor.Build([message], footnotes);

    private static void AssertNoExecutableAttributes(string html)
    {
        var document = new HtmlParser().ParseDocument($"<body>{html}</body>");
        foreach (var element in document.QuerySelectorAll("*"))
        {
            foreach (var attribute in element.Attributes)
            {
                var name = attribute.Name.ToLowerInvariant();
                Assert.False(name.StartsWith("on", StringComparison.Ordinal));
                if (name is "src" or "href")
                {
                    Assert.DoesNotContain(
                        "javascript:",
                        Regex.Replace(attribute.Value.ToLowerInvariant(), @"\s+", string.Empty)
                    );
                }
            }
        }
    }

    // CreateContentHtml is protected and takes its inputs directly.
    private sealed class TestConversationExtractor(
        AngleSharp.Dom.IDocument document,
        IReadOnlyList<JsonNode?>? schemaOrgData
    ) : ConversationExtractor(document, "about:blank", schemaOrgData, null)
    {
        public static string Build(
            IReadOnlyList<ConversationMessage> messages,
            IReadOnlyList<ConversationFootnote> footnotes
        ) => CreateContentHtml(messages, footnotes);

        public override bool CanExtract() => false;

        protected override IReadOnlyList<ConversationMessage> ExtractMessages() => [];

        protected override ConversationMetadata GetMetadata() =>
            new()
            {
                Title = "T",
                Site = "S",
                Url = "about:blank",
            };
    }
}
