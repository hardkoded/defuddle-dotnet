// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

namespace Defuddle.Tests.ExtractorAttributes;

/// <summary>Maps to <c>describe('site wrapper classes')</c> in <c>tests/extractor-attributes.test.ts</c>.</summary>
public sealed class SiteWrapperClassesTests
{
    private const string RedditUrl = "https://www.reddit.com/r/test/comments/abc123/test_post/";

    // BuildContentHtml wraps the post in "<site> post" and the thread in "<site> comments", so the site identifier has to
    // survive alongside the marker.
    private const string RedditHtml = """
        <html>
        <head><title>Test Post : test</title></head>
        <body>
        <h1>Test Post Title</h1>
        <shreddit-post
          author="original_poster"
          subreddit-prefixed-name="r/test"
          post-title="Test Post Title"
          score="42"
          created-timestamp="2025-01-15T10:00:00Z"
          permalink="/r/test/comments/abc123/test_post/">
          <div slot="text-body"><p style="color:#111" class="md">The post body.</p>
          <div class="post entry sponsored">Page markup using the marker word.</div></div>
        </shreddit-post>
        <shreddit-comment author="commenter" score="7" depth="0" permalink="/r/test/comments/abc123/c1/">
          <div slot="comment"><p class="richtext" style="font-size:14px">A reply.</p></div>
        </shreddit-comment>
        </body>
        </html>
        """;

    private static readonly string s_content = new DefuddleParser(
        TestHelpers.ParseDocument(RedditHtml),
        new DefuddleOptions { Url = RedditUrl }
    )
        .Parse()
        .Content;

    [Fact]
    public void KeepsTheSiteIdentifierPairedWithPostAndCommentsMarkers()
    {
        Assert.Contains("class=\"reddit post\"", s_content);
        Assert.Contains("class=\"reddit comments\"", s_content);
        Assert.Contains("class=\"post-content\"", s_content);
    }

    [Fact]
    public void StillStripsPageStylingInsideTheWrappers()
    {
        Assert.DoesNotContain("style=", s_content);
        Assert.DoesNotContain("richtext", s_content);
    }

    // "post" and "comments" are ordinary CMS class names, and extractor bodies are lifted verbatim from the page, so
    // matching on the marker word alone would let a page div keep all of its classes.
    [Fact]
    public void DoesNotLetPageMarkupBorrowTheWrapperMarkers()
    {
        Assert.Contains("Page markup using the marker word.", s_content);
        Assert.DoesNotContain("sponsored", s_content);
        Assert.DoesNotContain("entry", s_content);
    }
}
