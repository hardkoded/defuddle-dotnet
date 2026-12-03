// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

namespace Defuddle.Tests.ExtractorOptionsTests;

public sealed class OptionsFetchTests
{
    [Fact]
    public async Task RedditExtractorRoutesItsRequestsThroughAnInjectedFetch()
    {
        var document = TestHelpers.ParseDocument(
            "<html><body><shreddit-post></shreddit-post></body></html>"
        );
        var requested = new List<string>();
        var options = new ExtractorOptions
        {
            Fetch = (url, _) =>
            {
                requested.Add(url);
                return Task.FromResult(new DownloadResponse(403, null));
            },
        };
        var extractor = new RedditExtractor(
            document,
            "https://www.reddit.com/r/PKMS/comments/1uqti0c/x/",
            null,
            options
        );

        // Both sources refuse, so the extraction fails: the point is that the injected fetch was reached.
        var exception = await Assert.ThrowsAnyAsync<Exception>(() => extractor.ExtractAsync());

        Assert.Contains("403", exception.Message);
        Assert.Contains("https://old.reddit.com/r/PKMS/comments/1uqti0c/x/", requested);
        Assert.Contains(requested, url => url.EndsWith(".rss", StringComparison.Ordinal));
    }
}
