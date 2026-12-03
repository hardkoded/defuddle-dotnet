// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

namespace Defuddle.Tests.ExtractorOptionsTests;

public sealed class IncludeRepliesTests
{
    private const string Url = "https://www.reddit.com/r/PKMS/comments/1uqti0c/x/";

    // Old Reddit DOM shape, so that no request is made.
    private const string OldRedditHtml = """
        <!doctype html><html><body>
        <div class="thing link" data-author="alice" data-subreddit="PKMS">
          <a class="title" href="/x">A post title</a>
          <div class="usertext-body"><div class="md"><p>The original post body.</p></div></div>
        </div>
        <div class="commentarea"><div class="sitetable">
          <div class="thing comment"><div class="entry">
            <div class="tagline"><span class="score unvoted">412 points</span><time datetime="2026-07-18T10:00:00Z">1d</time></div>
            <div class="usertext-body"><div class="md"><p>MARKER_COMMENT_TEXT</p></div></div>
          </div></div>
        </div></div>
        </body></html>
        """;

    [Fact]
    public async Task CommentsAreIncludedByDefault()
    {
        var result = await TestHelpers.DefuddleAsync(OldRedditHtml, Url);

        Assert.Equal("reddit", result.ExtractorType);
        Assert.Contains("MARKER_COMMENT_TEXT", result.Content);
    }

    [Fact]
    public async Task IncludeRepliesFalseDropsComments()
    {
        var result = await TestHelpers.DefuddleAsync(
            OldRedditHtml,
            Url,
            new DefuddleOptions { IncludeReplies = IncludeReplies.None }
        );

        Assert.Equal("reddit", result.ExtractorType);
        Assert.DoesNotContain("MARKER_COMMENT_TEXT", result.Content);
    }
}
