// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

using static Defuddle.Tests.BilibiliTranscript.BilibiliTestHelpers;

namespace Defuddle.Tests.BilibiliTranscript;

/// <summary>Maps to <c>describe('BilibiliExtractor — canExtract / getBvid')</c> in <c>tests/bilibili-transcript.test.ts</c>.</summary>
public sealed class BilibiliExtractorCanExtractGetBvidTests
{
    [Fact]
    public void CanExtractReturnsTrueForValidBilibiliVideoUrl() =>
        Assert.True(CreateExtractor().CanExtract());

    [Fact]
    public void CanExtractReturnsFalseForNonBilibiliUrl() =>
        Assert.False(CreateExtractor("https://www.youtube.com/watch?v=test").CanExtract());

    [Fact]
    public void CanExtractReturnsFalseForBilibiliUrlWithoutBvId() =>
        Assert.False(CreateExtractor("https://www.bilibili.com/").CanExtract());

    [Fact]
    public void GetBvidExtractsBvIdFromPathname() =>
        Assert.Equal("BV1nNkFBMEDS", CreateExtractor().GetBvid());

    [Fact]
    public void GetBvidExtractsBvIdWithTrailingSlash() =>
        Assert.Equal("BV1nNkFBMEDS", CreateExtractor(DefaultUrl + "/").GetBvid());

    [Fact]
    public void GetBvidReturnsEmptyForUrlWithoutBvId() =>
        Assert.Equal(
            string.Empty,
            CreateExtractor("https://www.bilibili.com/bangumi/play/ep123").GetBvid()
        );
}
