// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

using System.Reflection;

namespace Defuddle.Tests.ExtractorXss;

public sealed class ConversationExtractorMarkupEscapingTests
{
    private static string Build(
        ConversationMessage message,
        params ConversationFootnote[] footnotes
    ) =>
        (string)
            typeof(ConversationExtractor)
                .GetMethod(
                    "CreateContentHtml",
                    BindingFlags.Static | BindingFlags.Instance | BindingFlags.NonPublic
                )!
                .Invoke(null, [new List<ConversationMessage> { message }, footnotes.ToList()])!;

    private static void AssertSafe(string html) =>
        ExtractorOutputXssSanitizationTests.AssertNoExecutableAttributes(html);

    [Fact]
    public void AnAuthorNameCannotCloseTheClassAttribute()
    {
        var html = Build(
            new ConversationMessage
            {
                Author = "You\" onclick=\"alert(1)",
                Content = "<p>hi</p>",
                Metadata = new() { ["role"] = "user" },
            }
        );

        AssertSafe(html);
        Assert.DoesNotContain("onclick=\"alert(1)\"", html);
    }

    [Fact]
    public void AMetadataValueCannotCloseItsDataAttribute()
    {
        var html = Build(
            new ConversationMessage
            {
                Author = "You",
                Content = "<p>hi</p>",
                Metadata = new() { ["role"] = "user\" onmouseover=\"alert(1)" },
            }
        );

        AssertSafe(html);
        Assert.DoesNotContain("onmouseover=\"alert(1)\"", html);
    }

    [Fact]
    public void ATimestampCannotInjectMarkup() =>
        AssertSafe(
            Build(
                new ConversationMessage
                {
                    Author = "You",
                    Content = "<p>hi</p>",
                    Timestamp = "<img src=x onerror=alert(1)>",
                    Metadata = new() { ["role"] = "user" },
                }
            )
        );

    [Fact]
    public void AFootnoteUrlCannotCloseTheHrefAttribute() =>
        AssertSafe(
            Build(
                new ConversationMessage
                {
                    Author = "You",
                    Content = "<p>hi</p>",
                    Metadata = new() { ["role"] = "user" },
                },
                new ConversationFootnote
                {
                    Url = "https://example.com/\" onmouseenter=\"alert(1)",
                    Text = "example.com",
                }
            )
        );

    [Fact]
    public void MessageContentIsStillPassedThroughAsHtml()
    {
        var html = Build(
            new ConversationMessage
            {
                Author = "You",
                Content = "<p>Real <strong>markup</strong> survives.</p>",
                Metadata = new() { ["role"] = "user" },
            }
        );

        Assert.Contains("<p>Real <strong>markup</strong> survives.</p>", html);
    }
}
