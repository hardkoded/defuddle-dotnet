// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

using static Defuddle.Tests.BilibiliTranscript.BilibiliTestHelpers;

namespace Defuddle.Tests.BilibiliTranscript;

/// <summary>Maps to <c>describe('BilibiliExtractor — groupSubtitleLines')</c> in <c>tests/bilibili-transcript.test.ts</c>.</summary>
public sealed class BilibiliExtractorGroupSubtitleLinesTests
{
    [Fact]
    public void GroupsAdjacentLinesWithinGapThreshold()
    {
        var groups = BilibiliExtractor.GroupSubtitleLines([
            new(0, 3, "Hello"),
            new(3, 6, "world."),
        ]);

        Assert.Equal("Hello world.", Assert.Single(groups).Text);
    }

    [Fact]
    public void SplitsOnLongGap()
    {
        var groups = BilibiliExtractor.GroupSubtitleLines([
            new(0, 3, "First."),
            new(30, 33, "Second."),
        ]);

        Assert.Equal(2, groups.Count);
        Assert.True(groups[1].SpeakerChange);
    }

    [Fact]
    public void SplitsWhenGroupExceedsMaxDuration()
    {
        var groups = BilibiliExtractor.GroupSubtitleLines([
            .. Enumerable
                .Range(0, 16)
                .Select(i => new BilibiliExtractor.SubtitleLine(i * 2, i * 2 + 2, $"Line {i}.")),
        ]);

        Assert.True(groups.Count > 1);
    }
}
