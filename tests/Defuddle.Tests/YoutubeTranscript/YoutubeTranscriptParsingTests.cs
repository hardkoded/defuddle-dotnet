// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

using System.Text.Json.Nodes;
using AngleSharp.Html.Parser;
using static Defuddle.Tests.YoutubeTranscript.YoutubeTestHelpers;

namespace Defuddle.Tests.YoutubeTranscript;

// The fetchPlayerData tests of "YouTube transcript parsing".
public sealed class YoutubeTranscriptParsingTests
{
    private static string PlayerResponse(string identity, string videoId = "test123") =>
        "{"
        + identity
        + "\"captions\":{\"playerCaptionsTracklistRenderer\":{\"captionTracks\":[{\"languageCode\":\"en\","
        + $"\"baseUrl\":\"https://www.youtube.com/api/timedtext?v={videoId}&lang=en\"}}]}}}}}}";

    private static string Page(string json) =>
        $"<html><body><script>var ytInitialPlayerResponse = {json};</script></body></html>";

    [Theory]
    [InlineData("failure")]
    [InlineData("no captions")]
    public async Task FetchPlayerData_rejects_stale_inline_data_after_API(string apiResult)
    {
        var calls = 0;
        DownloadFetch fetch = (_, _) =>
        {
            calls++;
            return apiResult == "failure"
                ? throw new InvalidOperationException("API unavailable")
                : Task.FromResult(DownloadResponse.Text("{}"));
        };
        var extractor = CreateExtractor(
            Page(PlayerResponse("\"videoDetails\":{\"videoId\":\"other456\"},", "other456")),
            options: new ExtractorOptions { Fetch = fetch }
        );

        Assert.Null(await extractor.FetchPlayerDataAsync("test123", default));
        Assert.Equal(3, calls);
    }

    [Theory]
    [InlineData("\"videoDetails\":{\"videoId\":\"test123\"},", true)]
    [InlineData(
        "\"microformat\":{\"playerMicroformatRenderer\":{\"externalVideoId\":\"test123\"}},",
        true
    )]
    [InlineData("", false)]
    [InlineData("\"videoDetails\":{\"videoId\":\"\"},", false)]
    public async Task FetchPlayerData_validates_inline_data_after_API_failure(
        string identity,
        bool accepted
    )
    {
        var calls = 0;
        DownloadFetch fetch = (_, _) =>
        {
            calls++;
            throw new InvalidOperationException("API unavailable");
        };
        var data = PlayerResponse(identity);
        var extractor = CreateExtractor(
            Page(data),
            options: new ExtractorOptions { Fetch = fetch }
        );

        var result = await extractor.FetchPlayerDataAsync("test123", default);

        if (accepted)
        {
            Assert.True(JsonNode.DeepEquals(JsonNode.Parse(data), result));
        }
        else
        {
            Assert.Null(result);
        }

        Assert.Equal(3, calls);
    }

    [Theory]
    [InlineData("test123")]
    [InlineData("other456")]
    public async Task FetchPlayerData_uses_the_requested_ID_after_navigation(string inlineVideoId)
    {
        var data = PlayerResponse(
            $"\"videoDetails\":{{\"videoId\":\"{inlineVideoId}\"}},",
            inlineVideoId
        );
        var document = new HtmlParser().ParseDocument("<html><body></body></html>");
        var calls = 0;
        DownloadFetch fetch = (_, request) =>
        {
            calls++;
            var body = JsonNode.Parse(System.Text.Encoding.UTF8.GetString(request.Body!))!;
            Assert.Equal("test123", (string?)body["videoId"]);
            if (calls == 1)
            {
                // The page changes while the player API request is pending.
                var script = document.CreateElement("script");
                script.TextContent = $"var ytInitialPlayerResponse = {data};";
                document.Body!.AppendChild(script);
            }

            throw new InvalidOperationException("API unavailable");
        };
        var extractor = new YoutubeExtractor(
            document,
            "https://www.youtube.com/watch?v=test123",
            null,
            new ExtractorOptions { Fetch = fetch }
        );

        var result = await extractor.FetchPlayerDataAsync("test123", default);

        if (inlineVideoId == "test123")
        {
            Assert.True(JsonNode.DeepEquals(JsonNode.Parse(data), result));
        }
        else
        {
            Assert.Null(result);
        }

        Assert.Equal(3, calls);
    }
}
