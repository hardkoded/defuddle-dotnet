// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

using AngleSharp.Dom;

namespace Defuddle.Tests.PreferredAsync;

public sealed class PreferredAsyncExtractionTests
{
    private static Task<DefuddleResponse> ParseAsync(string host) =>
        TestHelpers.DefuddleAsync(
            TestHelpers.ReadFixture("issues--preferred-async-empty"),
            "https://" + host + "/article"
        );

    [Theory]
    [InlineData("")]
    [InlineData(" \n\t ")]
    [InlineData("<script>void 0</script>")]
    public async Task FallsThroughToDomExtractionForEmptySanitizedContent(string content)
    {
        var host = "empty" + content.Length + ".preferred.test";
        var clean = await ParseAsync(host);
        using var registration = TestHelpers.RegisterExtractor(
            host,
            () => new ExtractorResult { ContentHtml = content },
            preferred: true
        );

        var result = await ParseAsync(host);

        Assert.Equal(clean.Content, result.Content);
        Assert.Contains("This article remains available", result.Content);
        Assert.DoesNotContain("Copyright", result.Content);
    }

    [Theory]
    [InlineData(
        "<img src=\"https://example.com/photo.jpg\" alt=\"\">",
        "photo.jpg",
        "image.preferred.test"
    )]
    [InlineData(
        "<iframe src=\"https://example.com/video\"></iframe>",
        "/video",
        "frame.preferred.test"
    )]
    public async Task AcceptsContentWithNoWords(string content, string expected, string host)
    {
        using var registration = TestHelpers.RegisterExtractor(
            host,
            () => new ExtractorResult { ContentHtml = content },
            preferred: true
        );

        var result = await ParseAsync(host);

        Assert.Equal(0, result.WordCount);
        Assert.Contains(expected, result.Content);
        Assert.DoesNotContain("This article remains available", result.Content);
    }
}
