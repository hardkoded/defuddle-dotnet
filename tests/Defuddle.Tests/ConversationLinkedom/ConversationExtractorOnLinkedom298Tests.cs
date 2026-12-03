// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

namespace Defuddle.Tests.ConversationLinkedom;

/// <summary>
/// Maps to <c>describe('ConversationExtractor on linkedom (#298)')</c> in <c>tests/conversation-linkedom.test.ts</c>.
/// </summary>
public sealed class ConversationExtractorOnLinkedom298Tests
{
    [Fact]
    public async Task ClaudeSharePageExtractsWithoutCrashingAndUsesTheConversationExtractor()
    {
        var prose = string.Concat(
            Enumerable.Repeat("Retrieval augmented generation grounds the model. ", 20)
        );
        var html = $"""
            <!doctype html><html><body>
            	<div data-testid="user-message"><p>What is RAG?</p></div>
            	<div class="font-claude-response"><div class="standard-markdown">
            		<p>{prose}</p>
            	</div></div>
            </body></html>
            """;

        var result = await TestHelpers.DefuddleAsync(
            html,
            "https://claude.ai/share/abc",
            new DefuddleOptions { Markdown = false, Debug = true }
        );

        // A crash of the conversation extractor is reported as a parse error.
        Assert.Null(result.Debug?.Errors);
        Assert.Equal("claude", result.ExtractorType);
        // Conversation extractor output: both turns present, in order.
        Assert.Contains("You", result.Content);
        Assert.Contains("Claude", result.Content);
        Assert.Contains("What is RAG?", result.Content);
        Assert.Contains("Retrieval augmented generation", result.Content);
    }
}
