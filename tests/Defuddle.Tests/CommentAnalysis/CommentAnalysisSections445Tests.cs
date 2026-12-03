// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

namespace Defuddle.Tests.CommentAnalysis;

/// <summary>Maps to <c>describe('Comment analysis sections (#445)')</c> in <c>tests/comment-analysis.test.ts</c>.</summary>
public sealed class CommentAnalysisSections445Tests
{
    private const string Url = "https://example.com/case-note";
    private const string Analysis = "The court appeared to have little difficulty";
    private const string Conclusion = "There are benefits to this approach";

    private static string Fixture => TestHelpers.ReadFixture("issues--445-comment-analysis");

    private static Task<DefuddleResponse> ExtractAsync(string html) =>
        TestHelpers.DefuddleAsync(html, Url);

    [Theory]
    [InlineData("Comment")]
    [InlineData("comment")]
    [InlineData("COMMENT")]
    public async Task PreservesTheLabelAndFollowingProse(string label)
    {
        var html = Fixture.Replace("<strong>Comment</strong>", $"<strong>{label}</strong>");

        var result = await ExtractAsync(html);

        Assert.Contains($"<strong>{label}</strong>", result.Content);
        Assert.Contains(Analysis, result.Content);
        Assert.Contains(Conclusion, result.Content);
    }

    [Fact]
    public async Task StillRemovesAnExplicitlyMarkedCommentsSection()
    {
        var html = Fixture.Replace(
            "</article>",
            """
            	<div id="comments">
            		<p>Comments</p>
            		<p>A reader response that should not be included.</p>
            	</div>
            </article>
            """
        );

        var result = await ExtractAsync(html);

        Assert.Contains(Analysis, result.Content);
        Assert.Contains(Conclusion, result.Content);
        Assert.DoesNotContain("Comments", result.Content);
        Assert.DoesNotContain("A reader response", result.Content);
    }

    [Theory]
    [InlineData("Leave a comment")]
    [InlineData("Leave a reply")]
    public async Task StillRemovesTheTrailingPrompt(string prompt)
    {
        var html = Fixture.Replace(
            "</article>",
            $"""
            	<p>{prompt}</p>
            	<p>Sign in to join the discussion.</p>
            </article>
            """
        );

        var result = await ExtractAsync(html);

        Assert.Contains(Analysis, result.Content);
        Assert.Contains(Conclusion, result.Content);
        Assert.DoesNotContain(prompt, result.Content);
        Assert.DoesNotContain("Sign in", result.Content);
    }
}
