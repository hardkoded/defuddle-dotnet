// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

using Defuddle;
using Xunit;

namespace Defuddle.Tests;

/// <summary>
/// Tests of the ChatGPT, Claude, Grok and Gemini site extractors (<c>defuddle/src/extractors</c>). Defuddle's own tests are not
/// part of vercel/ai, so these have no upstream <c>it</c> to port.
/// </summary>
public sealed class ConversationExtractorTests
{
    private static string Convert(string html, string url, out string? title)
    {
        (title, var content) = DefuddlePipeline.ToMarkdown(html, url, null);
        return content;
    }

    [Fact]
    public void ChatGptExtractsTurnsAndCitationFootnotes()
    {
        const string html = """
            <html><head><title>Trip plan</title></head><body>
            <article data-testid="conversation-turn-1"><h5 class="sr-only">You said:</h5>
              <div data-message-author-role="user"><div class="whitespace-pre-wrap">Where to go?</div></div></article>
            <article data-testid="conversation-turn-2"><h6 class="sr-only">ChatGPT said:</h6>
              <div data-message-author-role="assistant"><div class="markdown"><p>Try Lisbon<span><span><a href="https://www.example.com/lisbon#:~:text=sunny%20days,mild" target="_blank" rel="noopener">source</a></span></span>.</p></div></div></article>
            </body></html>
            """;

        var markdown = Convert(html, "https://chatgpt.com/c/abc", out var title);

        Assert.Equal("Trip plan", title);
        Assert.Contains("**You said**", markdown);
        Assert.Contains("Where to go?", markdown);
        Assert.Contains("**ChatGPT said**", markdown);
        Assert.Contains("Try Lisbon", markdown);
        Assert.Contains(
            "[example.com](https://www.example.com/lisbon#:~:text=sunny%20days,mild)",
            markdown
        );
        Assert.Contains("sunny days...", markdown);
    }

    [Fact]
    public void ClaudeExtractsUserAndAssistantMessages()
    {
        const string html = """
            <html><head><title>Haiku - Claude</title></head><body>
            <div data-testid="user-message"><p>Write a haiku</p></div>
            <div class="font-claude-response"><div class="standard-markdown"><p>Old pond, a frog leaps</p></div></div>
            </body></html>
            """;

        var markdown = Convert(html, "https://claude.ai/chat/1", out var title);

        Assert.Equal("Haiku", title);
        Assert.Contains("**You**", markdown);
        Assert.Contains("Write a haiku", markdown);
        Assert.Contains("**Claude**", markdown);
        Assert.Contains("Old pond, a frog leaps", markdown);
    }

    [Fact]
    public void GrokExtractsMessagesAndLinkFootnotes()
    {
        const string html = """
            <html><head><title>Grok by xAI</title></head><body>
            <div class="relative group flex flex-col justify-center w-full items-end"><div class="message-bubble">What is .NET?</div></div>
            <div class="relative group flex flex-col justify-center w-full items-start"><div class="message-bubble"><p>A platform, see <a href="https://www.microsoft.com/net">docs</a>.</p></div></div>
            </body></html>
            """;

        var markdown = Convert(html, "https://grok.com/chat/1", out var title);

        Assert.Equal("What is .NET?", title);
        Assert.Contains("**Grok**", markdown);
        Assert.Contains("A platform, see", markdown);
        Assert.Contains("[microsoft.com](https://www.microsoft.com/net)", markdown);
    }

    [Fact]
    public void GeminiExtractsQueriesResponsesAndSources()
    {
        const string html = """
            <html><head><title>Gemini</title></head><body>
            <browse-item><a href="https://example.org/a"><span class="domain">example.org</span><span class="title">Page A</span></a></browse-item>
            <div class="conversation-container">
              <user-query><div class="query-text">Hello there</div></user-query>
              <model-response><div class="model-response-text"><div class="markdown"><p>General Kenobi</p></div></div></model-response>
            </div></body></html>
            """;

        var markdown = Convert(html, "https://gemini.google.com/app/1", out var title);

        Assert.Equal("Hello there", title);
        Assert.Contains("**Gemini**", markdown);
        Assert.Contains("General Kenobi", markdown);
        Assert.Contains("example.org: Page A", markdown);
    }

    [Fact]
    public void ExtractorsOnlyMatchTheirUrls()
    {
        const string html =
            "<html><body><div data-testid=\"user-message\"><p>hi</p></div><p>generic page text here</p></body></html>";

        var markdown = Convert(html, "https://example.com/chat/1", out _);

        Assert.DoesNotContain("**You**", markdown);
    }
}
