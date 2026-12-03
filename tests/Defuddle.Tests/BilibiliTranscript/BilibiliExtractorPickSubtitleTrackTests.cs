// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

using static Defuddle.Tests.BilibiliTranscript.BilibiliTestHelpers;

namespace Defuddle.Tests.BilibiliTranscript;

/// <summary>Maps to <c>describe('BilibiliExtractor — pickSubtitleTrack')</c> in <c>tests/bilibili-transcript.test.ts</c>.</summary>
public sealed class BilibiliExtractorPickSubtitleTrackTests
{
    private static BilibiliExtractor.SubtitleTrack Track(
        string lan,
        double id,
        bool? ai = null,
        string? doc = null
    ) =>
        new()
        {
            Lan = lan,
            Id = id,
            IsAiSubtitle = ai,
            LanDoc = doc,
            SubtitleUrl = $"https://i0.hdslb.com/{id}.json",
        };

    [Fact]
    public void PrefersZhCnWhenNoPreference()
    {
        var picked = BilibiliExtractor.PickSubtitleTrack([Track("en", 1), Track("zh-cn", 2)], null);

        Assert.Equal("zh-cn", picked!.Lan);
    }

    [Fact]
    public void PrefersHumanOverAiSubtitle()
    {
        var picked = BilibiliExtractor.PickSubtitleTrack(
            [Track("zh-cn", 1, ai: true), Track("zh-cn", 2, ai: false)],
            null
        );

        Assert.Equal(2, picked!.Id);
    }

    [Fact]
    public void RespectsExplicitLanguagePreference()
    {
        var picked = BilibiliExtractor.PickSubtitleTrack([Track("zh-cn", 1), Track("en", 2)], "en");

        Assert.Equal("en", picked!.Lan);
    }

    [Fact]
    public void FallsBackToBaseLanguageMatch()
    {
        var picked = BilibiliExtractor.PickSubtitleTrack(
            [Track("en", 1), Track("zh-cn", 2)],
            "zh-TW"
        );

        Assert.Equal("zh-cn", picked!.Lan);
    }

    [Fact]
    public void ReturnsUndefinedForEmptyTracks() =>
        Assert.Null(BilibiliExtractor.PickSubtitleTrack([], null));

    [Fact]
    public void DetectsAiFromLanDoc()
    {
        var picked = BilibiliExtractor.PickSubtitleTrack(
            [Track("zh-cn", 1, doc: "中文（AI生成）"), Track("zh-cn", 2, doc: "中文")],
            null
        );

        Assert.Equal(2, picked!.Id);
    }
}
