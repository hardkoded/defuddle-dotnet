// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

using System.Text.Json.Nodes;
using static Defuddle.Tests.BilibiliTranscript.BilibiliTestHelpers;

namespace Defuddle.Tests.BilibiliTranscript;

/// <summary>Maps to <c>describe('BilibiliExtractor — parseSubtitleTracks')</c> in <c>tests/bilibili-transcript.test.ts</c>.</summary>
public sealed class BilibiliExtractorParseSubtitleTracksTests
{
    private static List<BilibiliExtractor.SubtitleTrack> Parse(string json) =>
        BilibiliExtractor.ParseSubtitleTracks(JsonNode.Parse(json));

    [Fact]
    public void ParsesFromDataSubtitleSubtitles()
    {
        var tracks = Parse(
            """{"data":{"subtitle":{"subtitles":[{"lan":"zh-cn","subtitle_url":"https://i0.hdslb.com/zh.json","id":1}]}}}"""
        );

        Assert.Equal("zh-cn", Assert.Single(tracks).Lan);
    }

    [Fact]
    public void ParsesFromDataSubtitleList()
    {
        var tracks = Parse(
            """{"data":{"subtitle":{"list":[{"lan":"en","subtitle_url":"https://i0.hdslb.com/en.json","id":2}]}}}"""
        );

        Assert.Equal("en", Assert.Single(tracks).Lan);
    }

    [Fact]
    public void ReturnsEmptyForMissingData() => Assert.Empty(Parse("{}"));

    [Fact]
    public void FiltersOutTracksWithoutLanOrSubtitleUrl()
    {
        var tracks = Parse(
            """{"data":{"subtitle":{"subtitles":[{"lan":"","subtitle_url":"https://i0.hdslb.com/x.json"},{"lan":"zh-cn","subtitle_url":""},{"lan":"en","subtitle_url":"https://i0.hdslb.com/en.json","id":3}]}}}"""
        );

        Assert.Equal("en", Assert.Single(tracks).Lan);
    }
}
