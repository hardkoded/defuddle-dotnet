// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

using System.Text.Json.Nodes;
using static Defuddle.Tests.YoutubeTranscript.YoutubeTestHelpers;

namespace Defuddle.Tests.YoutubeTranscript;

public sealed class YoutubeInlineJsonTests
{
    [Fact]
    public void ReadsThePlayerResponseWhenAStringHoldsAnUnbalancedBrace() =>
        AssertReads(
            """{"videoDetails":{"videoId":"test123","title":"Closing } early","author":"Channel name"}}"""
        );

    [Fact]
    public void ReadsThePlayerResponseWhenAStringHoldsAnEscapedQuoteAndABrace() =>
        AssertReads("""{"videoDetails":{"videoId":"test123","title":"Say \"{\" twice"}}""");

    private static void AssertReads(string json)
    {
        var extractor = CreateExtractor(
            $"<html><body><script>var ytInitialPlayerResponse = {json};</script></body></html>"
        );

        Assert.True(
            JsonNode.DeepEquals(
                JsonNode.Parse(json),
                extractor.ParseInlineJson("ytInitialPlayerResponse")
            )
        );
    }
}
