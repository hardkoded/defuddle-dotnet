// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

using AngleSharp.Dom;

namespace Defuddle.Tests.NoMutateLiveDoc;

public sealed class ParseDoesNotMutateTheLiveDocumentTests
{
    private const string PageWithStyle = """
            <!DOCTYPE html>
            <html>
            <head><title>Live Page</title></head>
            <body>
              <style id="page-style">.headline { color: red }</style>
              <article>
                <h1 class="headline">Real article headline</h1>
                <p>This is a normal article with enough words for the content scorer to
                extract it as the main content without falling back to anything. It keeps
                going with several sentences so the word count is comfortably high.</p>
                <p>A second paragraph adds more text so extraction succeeds on the first try.</p>
                <script>console.log('inline script')</script>
              </article>
            </body>
            </html>
        """;

    private const string SchemaPage = """
            <!DOCTYPE html>
            <html>
            <head>
              <title>Feed</title>
              <script type="application/ld+json">
              { "@type": "SocialMediaPosting", "text": "This is the full post body with far more words than the short article summary the scorer extracts. Adding several more sentences here so the schema text word count reliably exceeds the extracted content and triggers the fallback path that re-extracts from the matched element." }
              </script>
            </head>
            <body>
              <style id="page-style">.x { color: blue }</style>
              <article><h1>Title</h1><p>Short summary.</p></article>
              <div class="full-post"><p>This is the full post body with far more words than the short article summary the scorer extracts. Adding several more sentences here so the schema text word count reliably exceeds the extracted content and triggers the fallback path that re-extracts from the matched element.</p></div>
            </body>
            </html>
        """;

    private const string PhotoPost = """
        <html><head><title>Photo post</title></head><body><article>
              <h1>Photo post</h1>
              <p>This article has enough words for the content scorer to extract it as the main content.
              It keeps going with several sentences so the word count is comfortably high.</p>
              <img src="https://example.com/photo.jpg" alt="Photo">
              <p>A second paragraph adds more text so extraction succeeds on the first try.</p>
            </article></body></html>
        """;

    private const string NoscriptPage = """
        <html><head><title>Harbor</title></head><body><article>
              <h1>Harbor at dawn</h1><p>The harbor wakes before the town does, and the fishing boats leave in a slow line past the breakwater. Gulls follow them out and drift back an hour later when the nets come up.</p>
              <figure><img alt="Harbor" src="data:image/gif;base64,R0lGODlhAQABAAAAACw="><noscript><img alt="Harbor" src="https://example.com/harbor.jpg"></noscript></figure>
              <p>The harbor wakes before the town does, and the fishing boats leave in a slow line past the breakwater. Gulls follow them out and drift back an hour later when the nets come up.</p>
              <figure><noscript><img alt="Pier" src="https://example.com/pier.jpg"></noscript></figure>
              <p>The harbor wakes before the town does, and the fishing boats leave in a slow line past the breakwater. Gulls follow them out and drift back an hour later when the nets come up.</p>
            </article></body></html>
        """;

    private const string SrcSetPage = """
        <html><head><title>Harbor</title></head><body><article>
              <h1>Harbor at dawn</h1><p>The harbor wakes before the town does, and the fishing boats leave in a slow line past the breakwater. Gulls follow them out and drift back an hour later when the nets come up.</p>
              <img srcSet="https://example.com/harbor-2x.jpg 2x" src="https://example.com/harbor.jpg" alt="Harbor" width="800" height="600">
              <p>The harbor wakes before the town does, and the fishing boats leave in a slow line past the breakwater. Gulls follow them out and drift back an hour later when the nets come up.</p>
            </article></body></html>
        """;

    private const string MediumPage = """
        <html><head><title>Harbor at dawn</title><meta property="og:site_name" content="Medium"></head><body>
              <article class="meteredContent">
                <h1 data-testid="storyTitle">Harbor at dawn</h1>
                <div><span>Member-only story</span></div>
                <a data-testid="authorName" href="/@sam">Sam Rivera</a>
                <span data-testid="storyReadTime">4 min read</span>
                <div><button data-testid="headerClapButton">Clap</button></div>
                <div><p>Listen</p></div>
                <p>The harbor wakes before the town does, and the fishing boats leave in a slow line past the breakwater. Gulls follow them out and drift back an hour later when the nets come up.</p>
                <figure><div role="button"><img src="https://miro.medium.com/harbor.jpg" alt="Harbor" width="800" height="600"></div></figure>
                <p>The harbor wakes before the town does, and the fishing boats leave in a slow line past the breakwater. Gulls follow them out and drift back an hour later when the nets come up.</p>
                <div data-testid="post-preview"><a href="/@sam/another-post">Another post</a></div>
              </article>
            </body></html>
        """;

    private const string NytPage = """
        <html><head><title>Harbor at dawn</title></head><body>
              <div id="app">Loading</div>
              <script>window.__preloadedData = {"initialData":{"data":{"article":{"headline":{"default":"Harbor at dawn"},"sprinkledBody":{"content":[{"__typename":"ParagraphBlock","content":[{"__typename":"TextInline","text":"The fishing boats leave in a slow line past the breakwater before the town wakes up."}]}]}}}}};</script>
            </body></html>
        """;

    private const string SubstackPage = """
        <html><head><title>Harbor at dawn</title></head><body>
              <script id="preloads-json" type="application/json">{"post":{"title":"Harbor at dawn","body_html":"<p>The fishing boats leave in a slow line past the breakwater.</p>"}}</script>
            </body></html>
        """;

    private const string ShadowPage = """
        <html><head><title>Harbor</title></head><body><article>
              <h1>Harbor at dawn</h1><p>The harbor wakes before the town does, and the fishing boats leave in a slow line past the breakwater. Gulls follow them out and drift back an hour later when the nets come up.</p><div id="tide-table"></div><p>The harbor wakes before the town does, and the fishing boats leave in a slow line past the breakwater. Gulls follow them out and drift back an hour later when the nets come up.</p>
            </article></body></html>
        """;

    private static DefuddleResponse Parse(
        IDocument document,
        string? url = null,
        bool removeImages = false
    ) =>
        new DefuddleParser(
            document,
            new DefuddleOptions { Url = url, RemoveImages = removeImages }
        ).Parse();

    [Fact]
    public void KeepsStyleElementsInTheLiveDocumentAfterParse()
    {
        var document = TestHelpers.ParseDocument(PageWithStyle);
        Assert.Single(document.QuerySelectorAll("style"));

        var result = Parse(document);

        Assert.Contains("second paragraph", result.Content);
        Assert.Single(document.QuerySelectorAll("style"));
        Assert.NotNull(document.GetElementById("page-style"));
        Assert.Single(document.QuerySelectorAll("script"));
    }

    [Fact]
    public void KeepsTheLiveDocumentIntactWhenTheSchemaOrgFallbackTriggers()
    {
        var document = TestHelpers.ParseDocument(SchemaPage);

        var result = Parse(document);

        Assert.Contains("full post body", result.Content);
        Assert.Single(document.QuerySelectorAll("style"));
        Assert.NotNull(document.GetElementById("page-style"));
    }

    [Fact]
    public void KeepsImagesInTheLiveDocumentWithRemoveImages()
    {
        var document = TestHelpers.ParseDocument(PhotoPost);

        var result = Parse(document, "https://example.com/post", removeImages: true);

        Assert.Contains("second paragraph", result.Content);
        Assert.DoesNotContain("<img", result.Content);
        Assert.Single(document.QuerySelectorAll("img"));
    }

    [Fact]
    public void RemovesImagesFromSiteExtractorOutputWithoutTouchingTheLiveDocument()
    {
        const string Url = "https://mastodon.social/@user/12345678";
        var html = TestHelpers.ReadFixture("comments--mastodon.social-@user-12345678");
        var document = TestHelpers.ParseDocument(html);
        var liveImages = document.QuerySelectorAll("img").Length;

        var withImages = Parse(TestHelpers.ParseDocument(html), Url);
        var result = Parse(document, Url, removeImages: true);

        Assert.Contains("<img", withImages.Content);
        Assert.Equal("mastodon", result.ExtractorType);
        Assert.DoesNotContain("<img", result.Content);
        Assert.Equal(liveImages, document.QuerySelectorAll("img").Length);
    }

    [Fact]
    public void PromotesNoscriptImagesWithoutTouchingTheLiveDocument()
    {
        var document = TestHelpers.ParseDocument(NoscriptPage);
        var before = document.DocumentElement.OuterHtml;

        var result = Parse(document, "https://example.com/harbor");

        Assert.Contains("https://example.com/harbor.jpg", result.Content);
        Assert.Contains("https://example.com/pier.jpg", result.Content);
        Assert.Equal(before, document.DocumentElement.OuterHtml);
    }

    [Fact]
    public void NormalizesSrcSetWithoutTouchingTheLiveDocument()
    {
        var document = TestHelpers.ParseDocument(SrcSetPage);
        var before = document.DocumentElement.OuterHtml;

        var result = Parse(document, "https://example.com/harbor");

        Assert.Contains("srcset=\"https://example.com/harbor-2x.jpg 2x\"", result.Content);
        Assert.Equal(before, document.DocumentElement.OuterHtml);
    }

    [Fact]
    public void CleansAMediumArticleWithoutTouchingTheLiveDocument()
    {
        var document = TestHelpers.ParseDocument(MediumPage);
        var before = document.DocumentElement.OuterHtml;

        var result = Parse(document, "https://medium.com/@sam/harbor-at-dawn-123");

        Assert.Equal("medium", result.ExtractorType);
        Assert.Equal("Sam Rivera", result.Author);
        Assert.Contains("https://miro.medium.com/harbor.jpg", result.Content);
        Assert.DoesNotContain("Member-only story", result.Content);
        Assert.DoesNotContain("Listen", result.Content);
        Assert.Equal(before, document.DocumentElement.OuterHtml);
    }

    [Fact]
    public void RendersNytPreloadedDataWithoutTouchingTheLiveDocument()
    {
        var document = TestHelpers.ParseDocument(NytPage);
        var before = document.DocumentElement.OuterHtml;

        var result = Parse(document, "https://www.nytimes.com/2026/11/19/travel/harbor.html");

        Assert.Equal("nytimes", result.ExtractorType);
        Assert.Contains("slow line past the breakwater", result.Content);
        Assert.Equal(before, document.DocumentElement.OuterHtml);
    }

    [Fact]
    public void RendersSubstackPreloadsWithoutTouchingTheLiveDocument()
    {
        var document = TestHelpers.ParseDocument(SubstackPage);
        var before = document.DocumentElement.OuterHtml;

        var result = Parse(document, "https://example.substack.com/p/harbor");

        Assert.Equal("substack", result.ExtractorType);
        Assert.Contains("slow line past the breakwater", result.Content);
        Assert.Equal(before, document.DocumentElement.OuterHtml);
    }

    [Fact]
    public void ReadsStampedShadowContentWithoutRemovingItFromTheLiveDocument()
    {
        var document = TestHelpers.ParseDocument(ShadowPage);
        // A content script sees an empty shadow root; a main-world script stamps its HTML.
        var host = document.GetElementById("tide-table")!;
        host.AttachShadow(ShadowRootMode.Open);
        host.SetAttribute("data-defuddle-shadow", "<p>High tide at 6:42 in the morning.</p>");
        var before = document.DocumentElement.OuterHtml;

        var first = Parse(document, "https://example.com/harbor");
        var second = Parse(document, "https://example.com/harbor");

        Assert.Contains("High tide at 6:42", first.Content);
        Assert.Contains("High tide at 6:42", second.Content);
        Assert.Equal(before, document.DocumentElement.OuterHtml);
    }
}
