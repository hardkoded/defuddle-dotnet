// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

using AngleSharp.Dom;

namespace Defuddle.Tests.ParseRetries;

public sealed class ParseRetriesTests
{
    [Fact]
    public void RemovesTheCoverImageOnEveryParseOfTheSameDocument()
    {
        var words = string.Join(" ", Enumerable.Range(0, 30).Select(i => "word" + i));
        var document = TestHelpers.ParseDocument(
            "<html><head><title>Post</title>"
                + "<meta property=\"og:image\" content=\"https://cdn.example.com/w_400/cover.jpg\">"
                + "</head><body><article><h1>Post</h1>"
                + "<img src=\"https://cdn.example.com/w_400/cover.jpg\" srcset=\"https://cdn.example.com/w_400/cover.jpg 400w, https://cdn.example.com/w_1600/cover.jpg 1600w\" alt=\"\">"
                + $"<p>{words}.</p><p>{words}.</p></article></body></html>"
        );
        var parser = new DefuddleParser(
            document,
            new DefuddleOptions { Url = "https://example.com/post" }
        );

        foreach (var result in new[] { parser.Parse(), parser.Parse() })
        {
            Assert.Equal("https://cdn.example.com/w_1600/cover.jpg", result.Image);
            Assert.DoesNotContain("cover.jpg", result.Content);
        }
    }

    [Fact]
    public void RunsASiteExtractorOnceForAShortPost()
    {
        var document = TestHelpers.ParseDocument(
            TestHelpers.ReadFixture("comments--mastodon.social-@user-12345678")
        );
        var finds = 0;
        var parser = new DefuddleParser(
            document,
            new DefuddleOptions { Url = "https://mastodon.social/@user/12345678" }
        )
        {
            StepHook = name => finds += name == "findExtractor" ? 1 : 0,
        };

        var result = parser.Parse();

        Assert.Equal("mastodon", result.ExtractorType);
        Assert.True(result.WordCount < 200);
        Assert.Equal(1, finds);
    }
}
