// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

using static Defuddle.Tests.BilibiliTranscript.BilibiliTestHelpers;

namespace Defuddle.Tests.BilibiliTranscript;

/// <summary>Maps to <c>describe('BilibiliExtractor — normalizeSubtitleUrl')</c> in <c>tests/bilibili-transcript.test.ts</c>.</summary>
public sealed class BilibiliExtractorNormalizeSubtitleUrlTests
{
    [Fact]
    public void NormalizesProtocolRelativeUrl() =>
        Assert.Equal(
            "https://i0.hdslb.com/bfs/subtitle/foo.json",
            BilibiliExtractor
                .NormalizeSubtitleUrl("//i0.hdslb.com/bfs/subtitle/foo.json")
                ?.AbsoluteUri
        );

    [Fact]
    public void AcceptsHttpsUrl() =>
        Assert.Equal(
            "https",
            BilibiliExtractor
                .NormalizeSubtitleUrl("https://aisubtitle.hdslb.com/bfs/ai_subtitle/prod/123")
                ?.Scheme
        );

    [Fact]
    public void RejectsHttpUrl() =>
        Assert.Null(
            BilibiliExtractor.NormalizeSubtitleUrl("http://i0.hdslb.com/bfs/subtitle/foo.json")
        );

    [Fact]
    public void ReturnsNullForEmptyOrWhitespace()
    {
        Assert.Null(BilibiliExtractor.NormalizeSubtitleUrl(""));
        Assert.Null(BilibiliExtractor.NormalizeSubtitleUrl("   "));
    }

    [Fact]
    public void ReturnsNullForInvalidUrl() =>
        Assert.Null(BilibiliExtractor.NormalizeSubtitleUrl("not a url"));
}
