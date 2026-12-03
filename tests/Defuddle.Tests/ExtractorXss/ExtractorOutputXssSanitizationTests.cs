// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

using System.Text.Json;

namespace Defuddle.Tests.ExtractorXss;

public sealed class ExtractorOutputXssSanitizationTests
{
    private const string XUrl = "https://x.com/testuser/article/123456789";

    // The header image lives in the read view but outside the article container, so the extractor builds it from a string.
    private static string XArticleHtml(string headerImageAttributes) =>
        "<html><head><title>Test Article</title></head><body><div data-testid=\"twitterArticleReadView\">"
        + "<div data-testid=\"tweetPhoto\"><img "
        + headerImageAttributes
        + "></div>"
        + "<div data-testid=\"twitterArticleRichTextView\"><h1 data-testid=\"twitter-article-title\">Test Article</h1>"
        + "<div class=\"public-DraftStyleDefault-block\">Body text</div></div></div></body></html>";

    internal static void AssertNoExecutableAttributes(string html)
    {
        var document = TestHelpers.ParseDocument("<body>" + html + "</body>");
        foreach (var element in document.QuerySelectorAll("*"))
        {
            foreach (var attribute in element.Attributes)
            {
                Assert.False(
                    attribute.Name.StartsWith("on", StringComparison.OrdinalIgnoreCase),
                    attribute.Name
                );
                if (attribute.Name is "src" or "href")
                {
                    Assert.DoesNotContain(
                        "javascript:",
                        string.Concat(
                            attribute.Value.ToLowerInvariant().Where(c => !char.IsWhiteSpace(c))
                        )
                    );
                }
            }
        }
    }

    [Fact]
    public async Task DoesNotEmitAnEventHandlerAttributeFromXHeaderImageAlt()
    {
        var html = XArticleHtml("src=\"https://example.com/img.jpg\" alt='x\" onerror=\"alert(1)'");

        var response = await TestHelpers.DefuddleAsync(html, XUrl);

        AssertNoExecutableAttributes(response.Content);
    }

    [Fact]
    public async Task StripsJavascriptUrlInjectedViaXHeaderImageSrc()
    {
        var response = await TestHelpers.DefuddleAsync(
            XArticleHtml("src=\"javascript:alert(1)\" alt=\"ok\""),
            XUrl
        );

        AssertNoExecutableAttributes(response.Content);
    }

    [Fact]
    public async Task StripsHandlersAndJavascriptUrlsFromSubstackPreloadsJsonBodyHtml()
    {
        var preload = JsonSerializer.Serialize(
            new
            {
                post = new
                {
                    title = "Poisoned",
                    body_html = "<p>Body text that is long enough to keep.</p><img src=\"https://example.com/a.jpg\" onerror=\"alert(1)\"><a href=\"javascript:alert(1)\">link</a>",
                },
            }
        );
        var html =
            "<html><body><script id=\"preloads-json\" type=\"application/json\">"
            + preload
            + "</script></body></html>";

        var response = await TestHelpers.DefuddleAsync(
            html,
            "https://example.substack.com/p/poisoned"
        );

        Assert.Equal("substack", response.ExtractorType);
        Assert.Contains("Body text", response.Content);
        AssertNoExecutableAttributes(response.Content);
    }
}
