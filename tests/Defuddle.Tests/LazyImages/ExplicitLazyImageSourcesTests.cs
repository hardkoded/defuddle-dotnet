// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

using System.Net;
using AngleSharp.Dom;

namespace Defuddle.Tests.LazyImages;

public sealed class ExplicitLazyImageSourcesTests
{
    private const string Url = "https://example.com/article";
    private const string Text =
        "<p>This article describes the photograph and provides enough surrounding text to retain the image during extraction.</p>";

    private static async Task<IElement> ExtractImageAsync(string attributes)
    {
        var html =
            $"<html><head><title>Images</title></head><body><article>{Text}<p><img {attributes} alt=\"Photo\"></p>{Text}</article></body></html>";
        using var client = TestHelpers.OfflineClient();
        var response = await new DefuddleParser(
            TestHelpers.ParseDocument(html),
            new DefuddleOptions
            {
                Url = Url,
                ContentSelector = "article",
                HttpClient = client,
            }
        ).ParseAsync();
        return TestHelpers
            .ParseDocument($"<html><body>{response.Content}</body></html>")
            .QuerySelector("img")!;
    }

    [Theory]
    [InlineData("data-src")]
    [InlineData("data-original")]
    [InlineData("data-lazy-src")]
    public async Task ReplacesAnExternalPreviewWithoutInspectingItsFilename(string attr)
    {
        var img = await ExtractImageAsync(
            $"src=\"/opaque-preview\" {attr}=\"photo\" resource=\"/wiki/File:wrong.jpg\""
        );

        Assert.Equal("https://example.com/photo", img.GetAttribute("src"));
    }

    [Theory]
    [InlineData("data-srcset")]
    [InlineData("data-lazy-srcset")]
    public async Task ReplacesAPreviewSrcset(string attr)
    {
        var img = await ExtractImageAsync(
            $"src=\"/preview\" srcset=\"/preview 1x\" {attr}=\"/photo 1x, /large 2x\""
        );

        Assert.Equal(
            "https://example.com/photo 1x, https://example.com/large 2x",
            img.GetAttribute("srcset")
        );
    }

    [Theory]
    [InlineData("data-original=\"/second\" data-src=\"/first\" data-lazy-src=\"/third\"")]
    [InlineData("data-lazy-src=\"/third\" data-src=\"/first\" data-original=\"/second\"")]
    public async Task SourcePrecedenceIsIndependentOfAttributeOrder(string attrs)
    {
        var img = await ExtractImageAsync(attrs);

        Assert.Equal("https://example.com/first", img.GetAttribute("src"));
    }

    [Fact]
    public async Task UsesDataImageLoaderForInlinePreviewsWithoutRequiringAnExtension()
    {
        var img = await ExtractImageAsync(
            "src=\"data:image/svg+xml,%3Csvg/%3E\" data-image-loader=\"/photo\" data-image-path=\"/wrong.jpg\""
        );

        Assert.Equal("https://example.com/photo", img.GetAttribute("src"));
    }

    [Fact]
    public async Task PreservesBothWikipediaStyleSrcAndSrcsetInHtml()
    {
        var img = await ExtractImageAsync(
            "resource=\"https://example.com/wiki/File:photo.jpg\" src=\"//images.example.com/photo.jpg\" srcset=\"//images.example.com/large.jpg 2x\" loading=\"lazy\""
        );

        Assert.Equal("https://images.example.com/photo.jpg", img.GetAttribute("src"));
        Assert.Equal("https://images.example.com/large.jpg 2x", img.GetAttribute("srcset"));
    }

    [Fact]
    public async Task DoesNotPromoteMetadataWhenSrcIsMissing()
    {
        var img = await ExtractImageAsync(
            "resource=\"/wiki/File:photo.jpg\" data-backup=\"/wrong.jpg\" loading=\"lazy\""
        );

        Assert.True(string.IsNullOrEmpty(img?.GetAttribute("src")));
    }

    [Fact]
    public async Task DoesNotPromoteMetadataToSrcsetWhenOnlySrcExists()
    {
        var img = await ExtractImageAsync(
            "src=\"/photo.jpg\" data-metadata=\"/wrong.jpg 2x\" loading=\"lazy\""
        );

        Assert.Equal("https://example.com/photo.jpg", img.GetAttribute("src"));
        Assert.False(img.HasAttribute("srcset"));
    }

    public static TheoryData<string, string> UnsafeSources()
    {
        var data = new TheoryData<string, string>();
        foreach (
            var attr in new[]
            {
                "data-src",
                "data-original",
                "data-lazy-src",
                "data-srcset",
                "data-lazy-srcset",
                "data-image-loader",
            }
        )
        {
            foreach (
                var value in new[]
                {
                    "javascript:alert(1)",
                    "blob:https://example.com/id",
                    "data:text/html,<script>alert(1)</script>",
                }
            )
            {
                data.Add(attr, value);
            }
        }

        return data;
    }

    [Theory]
    [MemberData(nameof(UnsafeSources))]
    public async Task IgnoresUnsafeSource(string attr, string value)
    {
        var img = await ExtractImageAsync(
            $"src=\"/safe.jpg\" srcset=\"/safe.jpg 2x\" {attr}=\"{WebUtility.HtmlEncode(value)}\" onerror=\"alert(1)\""
        );

        Assert.Equal("https://example.com/safe.jpg", img.GetAttribute("src"));
        Assert.Equal("https://example.com/safe.jpg 2x", img.GetAttribute("srcset"));
        Assert.False(img.HasAttribute("onerror"));
    }
}
