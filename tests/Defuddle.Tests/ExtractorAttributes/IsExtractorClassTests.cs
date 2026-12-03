// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

namespace Defuddle.Tests.ExtractorAttributes;

/// <summary>Maps to <c>describe('isExtractorClass')</c> in <c>tests/extractor-attributes.test.ts</c>.</summary>
public sealed class IsExtractorClassTests
{
    [Fact]
    public void AcceptsEveryClassTheExtractorsEmit()
    {
        string[] tokens =
        [
            "comment",
            "comments",
            "comment-author",
            "comment-content",
            "comment-date",
            "comment-link",
            "comment-metadata",
            "comment-points",
            "post",
            "post-content",
            "post-text",
            "quoted-post",
            "x-article",
            "transcript",
            "transcript-segment",
            "timestamp",
            "speaker-0",
            "speaker-1",
            .. DefuddleComments.SiteTokens,
            .. DefuddleTranscript.TranscriptSites,
        ];

        Assert.All(tokens, token => Assert.True(DefuddleComments.IsExtractorClass(token), token));
    }

    [Fact]
    public void RejectsPageMarkupIncludingTheCmsWordsTheMarkersShare()
    {
        string[] tokens =
        [
            "entry",
            "sponsored",
            "md",
            "richtext",
            "im",
            "adM",
            "CToWUd",
            "highlight",
            "postscript",
            "commentary",
            "x-articles",
            "transcripts",
            "speaker",
        ];

        Assert.All(tokens, token => Assert.False(DefuddleComments.IsExtractorClass(token), token));
    }
}
