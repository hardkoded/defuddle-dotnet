// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

namespace Defuddle.Tests.RedditAuthor;

// "Reddit author extraction".
public sealed class RedditAuthorExtractionTests
{
    private const string RedditUrl = "https://www.reddit.com/r/test/comments/abc123/test_post/";

    private const string NewRedditNoCommentsHtml = """
        <html>
        <head>
        <title>Test Post : test</title>
        </head>
        <body>
        <h1>Test Post Title</h1>
        <shreddit-post
          author="original_poster"
          subreddit-prefixed-name="r/test"
          post-title="Test Post Title"
          score="42"
          comment-count="5"
          created-timestamp="2025-01-15T10:00:00Z"
          permalink="/r/test/comments/abc123/test_post/">
          <div slot="text-body"><p>This is the post body content.</p></div>
        </shreddit-post>
        <!-- No shreddit-comment elements: they haven't loaded yet -->
        <span class="author">logged_in_user</span>
        <span class="author">some_commenter</span>
        </body>
        </html>
        """;

    private const string NewRedditWithCommentsHtml = """
        <html>
        <head>
        <title>Test Post : test</title>
        </head>
        <body>
        <h1>Test Post Title</h1>
        <shreddit-post
          author="original_poster"
          subreddit-prefixed-name="r/test"
          post-title="Test Post Title"
          score="42"
          comment-count="5"
          created-timestamp="2025-01-15T10:00:00Z"
          permalink="/r/test/comments/abc123/test_post/">
          <div slot="text-body"><p>This is the post body content.</p></div>
        </shreddit-post>
        <shreddit-comment author="commenter_one" depth="0" score="10"
          permalink="/r/test/comments/abc123/test_post/c1/"
          created="2025-01-15T11:00:00Z">
          <div slot="comment"><p>Nice post!</p></div>
        </shreddit-comment>
        <shreddit-comment author="commenter_two" depth="0" score="5"
          permalink="/r/test/comments/abc123/test_post/c2/"
          created="2025-01-15T12:00:00Z">
          <div slot="comment"><p>I agree.</p></div>
        </shreddit-comment>
        <span class="author">logged_in_user</span>
        </body>
        </html>
        """;

    private static DefuddleResponse Parse(string html) =>
        DefuddleParser.ParseHtml(html, new DefuddleOptions { Url = RedditUrl });

    [Fact]
    public void Comments_page_without_loaded_comments_returns_only_the_post_author_title_and_site()
    {
        var result = Parse(NewRedditNoCommentsHtml);

        Assert.Equal("original_poster", result.Author);
        Assert.Equal("r/test", result.Site);
        Assert.Equal("Test Post Title", result.Title);
    }

    [Fact]
    public void Comments_page_with_loaded_comments_returns_only_the_post_author()
    {
        var result = Parse(NewRedditWithCommentsHtml);

        Assert.Equal("original_poster", result.Author);
    }
}
