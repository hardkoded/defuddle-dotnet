// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

using static Defuddle.Tests.BilibiliTranscript.BilibiliTestHelpers;

namespace Defuddle.Tests.BilibiliTranscript;

/// <summary>Maps to <c>describe('BilibiliExtractor — isAllowedSubtitleHost')</c> in <c>tests/bilibili-transcript.test.ts</c>.</summary>
public sealed class BilibiliExtractorIsAllowedSubtitleHostTests
{
    private static bool Allowed(string url) =>
        BilibiliExtractor.IsAllowedSubtitleHost(new Uri(url));

    [Fact]
    public void AllowsHdslbComHosts() =>
        Assert.True(Allowed("https://i0.hdslb.com/bfs/subtitle/foo.json"));

    [Fact]
    public void AllowsBilibiliComHosts() =>
        Assert.True(Allowed("https://api.bilibili.com/x/v2/subtitle"));

    [Fact]
    public void RejectsUnrelatedHost() => Assert.False(Allowed("https://evil.com/subtitle.json"));
}
