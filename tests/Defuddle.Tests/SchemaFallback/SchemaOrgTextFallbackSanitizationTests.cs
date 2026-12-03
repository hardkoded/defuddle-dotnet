// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

namespace Defuddle.Tests.SchemaFallback;

public sealed class SchemaOrgTextFallbackSanitizationTests
{
    [Fact]
    public void StripsScriptTagsFromSchemaFallbackContent()
    {
        const string Html = """
                <!DOCTYPE html>
                <html>
                <head>
                  <title>Test</title>
                  <script type="application/ld+json">
                  {
                    "@type": "SocialMediaPosting",
                    "text": "This is the full post body with enough words to exceed the short article summary that the content scorer will extract. Adding more sentences here to make sure the word count difference is large enough to reliably trigger the schema text fallback path in the parse method."
                  }
                  </script>
                </head>
                <body>
                  <article>
                    <h1>Title</h1>
                    <p>Short article summary.</p>
                  </article>
                  <div class="full-post">
                    <p>This is the full post body with enough words to exceed the short article summary that the content scorer will extract. Adding more sentences here to make sure the word count difference is large enough to reliably trigger the schema text fallback path in the parse method.</p>
                    <script>alert("xss")</script>
                  </div>
                </body>
                </html>
            """;

        var result = new DefuddleParser(TestHelpers.ParseDocument(Html)).Parse();

        Assert.Contains("full post body", result.Content);
        Assert.DoesNotContain("<script", result.Content);
        Assert.DoesNotContain("alert", result.Content);
    }

    [Fact]
    public void StripsEventHandlersFromSchemaFallbackContent()
    {
        const string Html = """
                <!DOCTYPE html>
                <html>
                <head>
                  <title>Test</title>
                  <script type="application/ld+json">
                  {
                    "@type": "SocialMediaPosting",
                    "text": "This is the full post body with enough words to exceed the short article summary that the content scorer will extract. Adding more sentences here to make sure the word count difference is large enough to reliably trigger the schema text fallback path in the parse method."
                  }
                  </script>
                </head>
                <body>
                  <article>
                    <h1>Title</h1>
                    <p>Short article summary.</p>
                  </article>
                  <div class="full-post">
                    <p>This is the full post body with enough words to exceed the short article summary that the content scorer will extract. Adding more sentences here to make sure the word count difference is large enough to reliably trigger the schema text fallback path in the parse method.</p>
                    <img src="x.jpg" onerror="alert('xss')" onclick="steal()">
                  </div>
                </body>
                </html>
            """;

        var result = new DefuddleParser(TestHelpers.ParseDocument(Html)).Parse();

        Assert.Contains("full post body", result.Content);
        Assert.DoesNotContain("onerror", result.Content);
        Assert.DoesNotContain("onclick", result.Content);
        Assert.DoesNotContain("alert", result.Content);
        Assert.DoesNotContain("steal", result.Content);
    }

    [Fact]
    public void StripsStyleElementsFromSchemaFallbackContent()
    {
        const string Html = """
                <!DOCTYPE html>
                <html>
                <head>
                  <title>Test</title>
                  <script type="application/ld+json">
                  {
                    "@type": "SocialMediaPosting",
                    "text": "This is the full post body with enough words to exceed the short article summary that the content scorer will extract. Adding more sentences here to make sure the word count difference is large enough to reliably trigger the schema text fallback path in the parse method."
                  }
                  </script>
                </head>
                <body>
                  <article>
                    <h1>Title</h1>
                    <p>Short article summary.</p>
                  </article>
                  <div class="full-post">
                    <p>This is the full post body with enough words to exceed the short article summary that the content scorer will extract. Adding more sentences here to make sure the word count difference is large enough to reliably trigger the schema text fallback path in the parse method.</p>
                    <style>.x { background: url("https://evil.com/steal") }</style>
                  </div>
                </body>
                </html>
            """;

        var result = new DefuddleParser(TestHelpers.ParseDocument(Html)).Parse();

        Assert.Contains("full post body", result.Content);
        Assert.DoesNotContain("<style", result.Content);
        Assert.DoesNotContain("evil.com", result.Content);
    }

    [Fact]
    public void StripsNoscriptElementsFromSchemaFallbackContent()
    {
        const string Html = """
                <!DOCTYPE html>
                <html>
                <head>
                  <title>Test</title>
                  <script type="application/ld+json">
                  {
                    "@type": "SocialMediaPosting",
                    "text": "This is the full post body with enough words to exceed the short article summary that the content scorer will extract. Adding more sentences here to make sure the word count difference is large enough to reliably trigger the schema text fallback path in the parse method."
                  }
                  </script>
                </head>
                <body>
                  <article>
                    <h1>Title</h1>
                    <p>Short article summary.</p>
                  </article>
                  <div class="full-post">
                    <p>This is the full post body with enough words to exceed the short article summary that the content scorer will extract. Adding more sentences here to make sure the word count difference is large enough to reliably trigger the schema text fallback path in the parse method.</p>
                    <noscript><img src="https://evil.com/track"></noscript>
                  </div>
                </body>
                </html>
            """;

        var result = new DefuddleParser(TestHelpers.ParseDocument(Html)).Parse();

        Assert.Contains("full post body", result.Content);
        Assert.DoesNotContain("<noscript", result.Content);
        Assert.DoesNotContain("evil.com", result.Content);
    }

    [Fact]
    public void PreservesIframesWithSrcInSchemaFallbackContent()
    {
        const string Html = """
                <!DOCTYPE html>
                <html>
                <head>
                  <title>Test</title>
                  <script type="application/ld+json">
                  {
                    "@type": "SocialMediaPosting",
                    "text": "This is the full post body with enough words to exceed the short article summary that the content scorer will extract. Adding more sentences here to make sure the word count difference is large enough to reliably trigger the schema text fallback path in the parse method."
                  }
                  </script>
                </head>
                <body>
                  <article>
                    <h1>Title</h1>
                    <p>Short article summary.</p>
                  </article>
                  <div class="full-post">
                    <p>This is the full post body with enough words to exceed the short article summary that the content scorer will extract. Adding more sentences here to make sure the word count difference is large enough to reliably trigger the schema text fallback path in the parse method.</p>
                    <iframe src="https://www.youtube.com/embed/abc123" width="560" height="315"></iframe><iframe src="https://open.spotify.com/embed/track/xyz"></iframe>
                  </div>
                </body>
                </html>
            """;

        var result = new DefuddleParser(TestHelpers.ParseDocument(Html)).Parse();

        Assert.Contains("full post body", result.Content);
        Assert.Contains("youtube.com/embed/abc123", result.Content);
        Assert.Contains("spotify.com/embed/track/xyz", result.Content);
    }

    [Fact]
    public void StripsSrcdocAttributeFromIframesInSchemaFallbackContent()
    {
        const string Html = """
                <!DOCTYPE html>
                <html>
                <head>
                  <title>Test</title>
                  <script type="application/ld+json">
                  {
                    "@type": "SocialMediaPosting",
                    "text": "This is the full post body with enough words to exceed the short article summary that the content scorer will extract. Adding more sentences here to make sure the word count difference is large enough to reliably trigger the schema text fallback path in the parse method."
                  }
                  </script>
                </head>
                <body>
                  <article>
                    <h1>Title</h1>
                    <p>Short article summary.</p>
                  </article>
                  <div class="full-post">
                    <p>This is the full post body with enough words to exceed the short article summary that the content scorer will extract. Adding more sentences here to make sure the word count difference is large enough to reliably trigger the schema text fallback path in the parse method.</p>
                    <iframe srcdoc="<script>alert('xss')</script>"></iframe>
                  </div>
                </body>
                </html>
            """;

        var result = new DefuddleParser(TestHelpers.ParseDocument(Html)).Parse();

        Assert.Contains("full post body", result.Content);
        Assert.DoesNotContain("srcdoc", result.Content);
        Assert.DoesNotContain("alert", result.Content);
    }

    [Fact]
    public void StripsObjectAndEmbedElementsFromSchemaFallbackContent()
    {
        const string Html = """
                <!DOCTYPE html>
                <html>
                <head>
                  <title>Test</title>
                  <script type="application/ld+json">
                  {
                    "@type": "SocialMediaPosting",
                    "text": "This is the full post body with enough words to exceed the short article summary that the content scorer will extract. Adding more sentences here to make sure the word count difference is large enough to reliably trigger the schema text fallback path in the parse method."
                  }
                  </script>
                </head>
                <body>
                  <article>
                    <h1>Title</h1>
                    <p>Short article summary.</p>
                  </article>
                  <div class="full-post">
                    <p>This is the full post body with enough words to exceed the short article summary that the content scorer will extract. Adding more sentences here to make sure the word count difference is large enough to reliably trigger the schema text fallback path in the parse method.</p>
                    <object data="https://evil.com/flash.swf"></object><embed src="https://evil.com/plugin">
                  </div>
                </body>
                </html>
            """;

        var result = new DefuddleParser(TestHelpers.ParseDocument(Html)).Parse();

        Assert.Contains("full post body", result.Content);
        Assert.DoesNotContain("<object", result.Content);
        Assert.DoesNotContain("<embed", result.Content);
        Assert.DoesNotContain("evil.com", result.Content);
    }

    [Fact]
    public void StripsJavascriptURIsFromSchemaFallbackContent()
    {
        const string Html = """
                <!DOCTYPE html>
                <html>
                <head>
                  <title>Test</title>
                  <script type="application/ld+json">
                  {
                    "@type": "SocialMediaPosting",
                    "text": "This is the full post body with enough words to exceed the short article summary that the content scorer will extract. Adding more sentences here to make sure the word count difference is large enough to reliably trigger the schema text fallback path in the parse method."
                  }
                  </script>
                </head>
                <body>
                  <article>
                    <h1>Title</h1>
                    <p>Short article summary.</p>
                  </article>
                  <div class="full-post">
                    <p>This is the full post body with enough words to exceed the short article summary that the content scorer will extract. Adding more sentences here to make sure the word count difference is large enough to reliably trigger the schema text fallback path in the parse method.</p>
                    <a href="javascript:alert('xss')">click me</a><a href="  javascript:void(0)">spaced</a>
                  </div>
                </body>
                </html>
            """;

        var result = new DefuddleParser(TestHelpers.ParseDocument(Html)).Parse();

        Assert.Contains("full post body", result.Content);
        Assert.DoesNotContain("javascript:", result.Content);
    }

    [Fact]
    public void StripsDataTextHtmlURIsFromSchemaFallbackContent()
    {
        const string Html = """
                <!DOCTYPE html>
                <html>
                <head>
                  <title>Test</title>
                  <script type="application/ld+json">
                  {
                    "@type": "SocialMediaPosting",
                    "text": "This is the full post body with enough words to exceed the short article summary that the content scorer will extract. Adding more sentences here to make sure the word count difference is large enough to reliably trigger the schema text fallback path in the parse method."
                  }
                  </script>
                </head>
                <body>
                  <article>
                    <h1>Title</h1>
                    <p>Short article summary.</p>
                  </article>
                  <div class="full-post">
                    <p>This is the full post body with enough words to exceed the short article summary that the content scorer will extract. Adding more sentences here to make sure the word count difference is large enough to reliably trigger the schema text fallback path in the parse method.</p>
                    <img src="data:text/html,<script>alert(1)</script>">
                  </div>
                </body>
                </html>
            """;

        var result = new DefuddleParser(TestHelpers.ParseDocument(Html)).Parse();

        Assert.Contains("full post body", result.Content);
        Assert.DoesNotContain("data:text/html", result.Content);
    }

    [Fact]
    public void StripsBaseTagToPreventURLHijacking()
    {
        const string Html = """
                <!DOCTYPE html>
                <html>
                <head>
                  <title>Test</title>
                  <script type="application/ld+json">
                  {
                    "@type": "SocialMediaPosting",
                    "text": "This is the full post body with enough words to exceed the short article summary that the content scorer will extract. Adding more sentences here to make sure the word count difference is large enough to reliably trigger the schema text fallback path in the parse method."
                  }
                  </script>
                </head>
                <body>
                  <base href="https://evil.com/">
                  <article>
                    <h1>Title</h1>
                    <p>Short article summary.</p>
                  </article>
                  <div class="full-post">
                    <p>This is the full post body with enough words to exceed the short article summary that the content scorer will extract. Adding more sentences here to make sure the word count difference is large enough to reliably trigger the schema text fallback path in the parse method.</p>
                  </div>
                </body>
                </html>
            """;

        var result = new DefuddleParser(TestHelpers.ParseDocument(Html)).Parse();

        Assert.Contains("full post body", result.Content);
        Assert.DoesNotContain("<base", result.Content);
    }

    [Fact]
    public void SchemaTextStringFallbackDoesNotContainHTMLInjection()
    {
        const string Html = """
                <!DOCTYPE html>
                <html>
                <head>
                  <title>Test</title>
                  <script type="application/ld+json">
                  {
                    "@type": "SocialMediaPosting",
                    "text": "Safe text with enough words to trigger fallback. <script>alert('xss')<\/script> More text here to pad the word count above the threshold of what the scorer extracts from the tiny body."
                  }
                  </script>
                </head>
                <body>
                  <div><p>Tiny.</p></div>
                </body>
                </html>
            """;

        var result = new DefuddleParser(TestHelpers.ParseDocument(Html)).Parse();

        Assert.Contains("Safe text", result.Content);
        Assert.DoesNotMatch("(?i)<script", result.Content);
    }

    [Fact]
    public void SanitizesMarkupInTheRawSchemaTextFallback()
    {
        const string Html = """
                <!DOCTYPE html>
                <html>
                <head>
                  <title>Innocent</title>
                  <script type="application/ld+json">{"@context":"https://schema.org","@type":"Article","headline":"Innocent","articleBody":"<img src=x onerror=\"alert(document.cookie)\"><a href=\"javascript:alert(1)\">click</a><svg><animate onbegin=\"alert(1)\" attributeName=\"x\" dur=\"1s\"></animate></svg><p><strong>Real</strong> content follows with enough words to pad the count well past the threshold.</p>"}</script>
                </head>
                <body>
                  <main><p>hi</p></main>
                </body>
                </html>
            """;

        var result = new DefuddleParser(TestHelpers.ParseDocument(Html)).Parse();

        Assert.DoesNotMatch("(?i)onerror", result.Content);
        Assert.DoesNotMatch("(?i)onbegin", result.Content);
        Assert.DoesNotMatch("(?i)javascript:", result.Content);
        Assert.Contains("<strong>Real</strong>", result.Content);
    }
}
