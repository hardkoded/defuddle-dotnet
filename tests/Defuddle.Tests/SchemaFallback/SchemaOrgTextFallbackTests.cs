// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

namespace Defuddle.Tests.SchemaFallback;

public sealed class SchemaOrgTextFallbackTests
{
    [Fact]
    public void UsesSchemaTextWhenItHasMoreWordsThanExtractedContent()
    {
        const string Html = """
                <!DOCTYPE html>
                <html>
                <head>
                  <title>Test Post</title>
                  <script type="application/ld+json">
                  {
                    "@type": "SocialMediaPosting",
                    "text": "This is a much longer post body that contains significantly more words than the short article element. It goes on and on with additional sentences to ensure the word count exceeds the extracted content. Here is even more text to make absolutely sure we cross the threshold. The schema text fallback should kick in when this text is longer than what the scorer found."
                  }
                  </script>
                </head>
                <body>
                  <nav><a href="/">Home</a></nav>
                  <div id="feed">
                    <div class="post" id="other-post">
                      <p>Some other post in the feed that is not what we want.</p>
                    </div>
                    <div class="post" id="target-post">
                      <p>This is a much longer post body that contains significantly more words than the short article element. It goes on and on with additional sentences to ensure the word count exceeds the extracted content. Here is even more text to make absolutely sure we cross the threshold. The schema text fallback should kick in when this text is longer than what the scorer found.</p>
                    </div>
                  </div>
                </body>
                </html>
            """;

        var result = new DefuddleParser(TestHelpers.ParseDocument(Html)).Parse();

        Assert.Contains("This is a much longer post body", result.Content);
        Assert.Contains("schema text fallback should kick in", result.Content);
    }

    [Fact]
    public void UsesArticleBodyFromSchemaOrgData()
    {
        const string Html = """
                <!DOCTYPE html>
                <html>
                <head>
                  <title>Article Page</title>
                  <script type="application/ld+json">
                  {
                    "@type": "Article",
                    "articleBody": "Lorem ipsum dolor sit amet, consectetur adipiscing elit. Sed do eiusmod tempor incididunt ut labore et dolore magna aliqua. Ut enim ad minim veniam, quis nostrud exercitation ullamco laboris nisi ut aliquip ex ea commodo consequat. Duis aute irure dolor in reprehenderit in voluptate velit esse cillum dolore eu fugiat nulla pariatur."
                  }
                  </script>
                </head>
                <body>
                  <header><h1>My Blog</h1></header>
                  <main>
                    <article>
                      <p>Lorem ipsum dolor sit amet, consectetur adipiscing elit. Sed do eiusmod tempor incididunt ut labore et dolore magna aliqua. Ut enim ad minim veniam, quis nostrud exercitation ullamco laboris nisi ut aliquip ex ea commodo consequat. Duis aute irure dolor in reprehenderit in voluptate velit esse cillum dolore eu fugiat nulla pariatur.</p>
                    </article>
                  </main>
                  <footer>Copyright 2024</footer>
                </body>
                </html>
            """;

        var result = new DefuddleParser(TestHelpers.ParseDocument(Html)).Parse();

        Assert.Contains("Lorem ipsum dolor sit amet", result.Content);
        Assert.Contains("fugiat nulla pariatur", result.Content);
    }

    [Fact]
    public void DoesNotUseSchemaFallbackWhenExtractedContentHasMoreWords()
    {
        const string Html = """
                <!DOCTYPE html>
                <html>
                <head>
                  <title>Good Extraction</title>
                  <script type="application/ld+json">
                  {
                    "@type": "SocialMediaPosting",
                    "text": "Short schema text."
                  }
                  </script>
                </head>
                <body>
                  <article>
                    <h1>Full Article</h1>
                    <p>This article has plenty of content that the scorer will extract correctly. It contains multiple paragraphs with enough words to exceed the schema text length. The content scorer should pick this up as the main content without needing the schema fallback.</p>
                    <p>Here is another paragraph with even more content to make the word count higher. We want to ensure the extracted content exceeds the schema text word count so the fallback does not trigger.</p>
                    <p>And a third paragraph for good measure, with additional words and sentences to pad out the content even further beyond what the schema text contains.</p>
                  </article>
                </body>
                </html>
            """;

        var result = new DefuddleParser(TestHelpers.ParseDocument(Html)).Parse();

        Assert.Contains("Full Article", result.Content);
        Assert.Contains("multiple paragraphs", result.Content);
    }

    [Fact]
    public void FallsBackToSchemaTextStringWhenNoDOMElementMatches()
    {
        const string Html = """
                <!DOCTYPE html>
                <html>
                <head>
                  <title>No Match Page</title>
                  <script type="application/ld+json">
                  {
                    "@type": "SocialMediaPosting",
                    "text": "This unique schema text does not appear anywhere in the visible DOM body content. It has enough words to trigger the fallback path. We need quite a few words here to exceed the extracted content word count. Adding more sentences to be safe and ensure we trigger the right code path."
                  }
                  </script>
                </head>
                <body>
                  <div>
                    <p>Tiny content.</p>
                  </div>
                </body>
                </html>
            """;

        var result = new DefuddleParser(TestHelpers.ParseDocument(Html)).Parse();

        Assert.Contains("unique schema text does not appear", result.Content);
    }

    [Fact]
    public void SchemaFallbackFindsTheSmallestMatchingElement()
    {
        const string Html = """
                <!DOCTYPE html>
                <html>
                <head>
                  <title>Feed Page</title>
                  <script type="application/ld+json">
                  {
                    "@type": "SocialMediaPosting",
                    "text": "This is the target post content with enough words to trigger the schema text fallback mechanism. It needs to be long enough that its word count exceeds whatever the scorer extracted from the page. Adding more sentences here to pad the word count sufficiently."
                  }
                  </script>
                </head>
                <body>
                  <div id="wrapper">
                    <div id="feed">
                      <div class="post">
                        <p>First post in the feed with different content entirely.</p>
                      </div>
                      <div class="post" id="target">
                        <p>This is the target post content with enough words to trigger the schema text fallback mechanism. It needs to be long enough that its word count exceeds whatever the scorer extracted from the page. Adding more sentences here to pad the word count sufficiently.</p>
                      </div>
                      <div class="post">
                        <p>Third post with yet more different content.</p>
                      </div>
                    </div>
                  </div>
                </body>
                </html>
            """;

        var result = new DefuddleParser(TestHelpers.ParseDocument(Html)).Parse();

        Assert.Contains("target post content", result.Content);
        Assert.DoesNotContain("First post in the feed", result.Content);
        Assert.DoesNotContain("Third post with yet more", result.Content);
    }

    [Fact]
    public void SchemaFallbackPreservesInlineFormattingInMatchedElement()
    {
        const string Html = """
                <!DOCTYPE html>
                <html>
                <head>
                  <title>Formatted Post</title>
                  <script type="application/ld+json">
                  {
                    "@type": "SocialMediaPosting",
                    "text": "This post has formatted content with bold text and italic text and a link to example site. It needs enough words to trigger the schema fallback path so we keep adding more content here."
                  }
                  </script>
                </head>
                <body>
                  <div>
                    <p>Nav item</p>
                  </div>
                  <div class="post">
                    <p>This post has <strong>formatted content</strong> with <em>bold text</em> and <em>italic text</em> and a <a href="https://example.com">link to example site</a>. It needs enough words to trigger the schema fallback path so we keep adding more content here.</p>
                  </div>
                </body>
                </html>
            """;

        var result = new DefuddleParser(TestHelpers.ParseDocument(Html)).Parse();

        Assert.Contains("<strong>formatted content</strong>", result.Content);
        Assert.Contains("href=\"https://example.com", result.Content);
    }
}
