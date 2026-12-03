// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

namespace Defuddle.Tests.UrlSchemeSanitization;

public sealed class GenericExtractionPathSanitizationTests
{
    private const string Para =
        "<p>Lorem ipsum dolor sit amet consectetur adipiscing elit sed do eiusmod tempor incididunt ut labore et dolore magna aliqua ut enim ad minim veniam quis nostrud exercitation ullamco laboris.</p>";

    private static async Task<string> ParseAsync(string body, bool standardize = true)
    {
        var html =
            "<html><head><title>Test</title></head><body><article>"
            + Para
            + body
            + Para
            + "</article></body></html>";
        var result = await TestHelpers.DefuddleAsync(
            html,
            "https://example.com/page",
            new DefuddleOptions { Standardize = standardize }
        );
        return result.Content;
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task StripsDataIframeSrc(bool standardize)
    {
        var content = await ParseAsync(
            "<iframe src=\"data:text/html,<script>alert(1)</script>\"></iframe>",
            standardize
        );

        Assert.DoesNotContain("data:text/html", content);
        Assert.DoesNotContain("alert(1)", content);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task StripsDataImageSvgXmlIframeSrc(bool standardize)
    {
        var content = await ParseAsync(
            "<iframe src=\"data:image/svg+xml,<svg xmlns='http://www.w3.org/2000/svg'><script>alert(2)</script></svg>\"></iframe>",
            standardize
        );

        Assert.DoesNotContain("data:image/svg+xml", content);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task StripsBlobIframeSrc(bool standardize)
    {
        var content = await ParseAsync(
            "<iframe src=\"blob:https://evil.example/uuid\"></iframe>",
            standardize
        );

        Assert.DoesNotContain("blob:", content);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task StripsJavascriptHref(bool standardize)
    {
        var content = await ParseAsync("<a href=\"javascript:alert(3)\">click</a>", standardize);

        Assert.DoesNotContain("javascript:", content);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task StripsEventHandlerAttributes(bool standardize)
    {
        var content = await ParseAsync("<p onclick=\"alert(4)\">text</p>", standardize);

        Assert.DoesNotContain("onclick", content);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task StripsSrcdoc(bool standardize)
    {
        var content = await ParseAsync(
            "<iframe srcdoc=\"<script>alert(5)</script>\"></iframe>",
            standardize
        );

        Assert.DoesNotContain("srcdoc", content);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task PreservesExternalIframeEmbeds(bool standardize)
    {
        var content = await ParseAsync(
            "<iframe src=\"https://www.youtube.com/embed/abc\"></iframe>",
            standardize
        );

        Assert.Contains("https://www.youtube.com/embed/abc", content);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task PreservesRelativeLinks(bool standardize)
    {
        var content = await ParseAsync("<a href=\"/relative/ok\">link</a>", standardize);

        Assert.Contains("/relative/ok", content);
    }

    [Fact]
    public async Task PreservesAnIframeSandboxAttributeSetByThePage()
    {
        // sandbox only ever restricts a frame, so keeping it cannot make an embed more permissive than the page intended.
        var content = await ParseAsync(
            "<iframe src=\"https://example.com/embed\" sandbox=\"allow-scripts\"></iframe>"
        );

        Assert.Contains("sandbox=\"allow-scripts\"", content);
    }

    [Fact]
    public async Task StripsEventHandlersOnTheContentRootElementItself()
    {
        // The root is serialized with its tag. Standardize is off because the attribute allowlist would mask this.
        var html =
            "<html><head><title>Test</title></head><body><article onclick=\"alert('root')\">"
            + Para
            + Para
            + "</article></body></html>";

        var result = await TestHelpers.DefuddleAsync(
            html,
            "https://example.com/page",
            new DefuddleOptions { Standardize = false }
        );

        Assert.DoesNotContain("onclick", result.Content);
    }
}
