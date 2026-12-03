// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

using static Defuddle.Tests.BilibiliTranscript.BilibiliTestHelpers;

namespace Defuddle.Tests.BilibiliTranscript;

/// <summary>Maps to <c>describe('BilibiliExtractor — getPageNumber')</c> in <c>tests/bilibili-transcript.test.ts</c>.</summary>
public sealed class BilibiliExtractorGetPageNumberTests
{
    [Fact]
    public void DefaultsToPage1() => Assert.Equal(1, CreateExtractor().GetPageNumber());

    [Fact]
    public void ExtractsPageNumberFromQuery() =>
        Assert.Equal(2, CreateExtractor(DefaultUrl + "?p=2").GetPageNumber());

    [Fact]
    public void ClampsInvalidPageNumbersTo1()
    {
        Assert.Equal(1, CreateExtractor(DefaultUrl + "?p=0").GetPageNumber());
        Assert.Equal(1, CreateExtractor(DefaultUrl + "?p=-1").GetPageNumber());
        Assert.Equal(1, CreateExtractor(DefaultUrl + "?p=abc").GetPageNumber());
    }
}
