// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

using static Defuddle.Tests.BilibiliTranscript.BilibiliTestHelpers;

namespace Defuddle.Tests.BilibiliTranscript;

/// <summary>Maps to <c>describe('BilibiliExtractor — concatTranscriptText')</c> in <c>tests/bilibili-transcript.test.ts</c>.</summary>
public sealed class BilibiliExtractorConcatTranscriptTextTests
{
    [Fact]
    public void JoinsCjkWithoutSpace() =>
        Assert.Equal("你好世界", BilibiliExtractor.ConcatTranscriptText("你好", "世界"));

    [Fact]
    public void JoinsAlphanumericWithSpace() =>
        Assert.Equal("hello world", BilibiliExtractor.ConcatTranscriptText("hello", "world"));

    [Fact]
    public void HandlesEmptyStrings()
    {
        Assert.Equal("hello", BilibiliExtractor.ConcatTranscriptText("", "hello"));
        Assert.Equal("hello", BilibiliExtractor.ConcatTranscriptText("hello", ""));
    }
}
