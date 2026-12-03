// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

using System.Text.Json.Nodes;
using static Defuddle.Tests.BilibiliTranscript.BilibiliTestHelpers;

namespace Defuddle.Tests.BilibiliTranscript;

/// <summary>Maps to <c>describe('BilibiliExtractor — parseSubtitleJson')</c> in <c>tests/bilibili-transcript.test.ts</c>.</summary>
public sealed class BilibiliExtractorParseSubtitleJsonTests
{
    private static BuiltTranscript? Parse(string json) =>
        BilibiliExtractor.ParseSubtitleJson(JsonNode.Parse(json));

    [Fact]
    public void ParsesValidSubtitleJson()
    {
        var result = Parse(
            """{"body":[{"from":0,"to":3,"content":"Hello world."},{"from":3,"to":6,"content":"Second line."}]}"""
        );

        Assert.NotNull(result);
        Assert.Contains("Hello world.", result!.Text);
        Assert.Contains("<h2>Transcript</h2>", result.Html);
    }

    [Fact]
    public void ReturnsUndefinedForEmptyBody()
    {
        Assert.Null(Parse("""{"body":[]}"""));
        Assert.Null(Parse("{}"));
    }

    [Fact]
    public void FiltersOutLinesWithNoTextOrNonNumericFrom()
    {
        var result = Parse(
            """{"body":[{"from":"bad","content":"X"},{"from":0,"content":""},{"from":6,"to":9,"content":"Valid."}]}"""
        );

        Assert.NotNull(result);
        Assert.Contains("Valid.", result!.Text);
    }

    [Fact]
    public void SortsLinesByStartTime()
    {
        var result = Parse(
            """{"body":[{"from":5,"to":8,"content":"Second."},{"from":0,"to":3,"content":"First."}]}"""
        );

        Assert.Contains("First.", result!.Text.Split('\n')[0]);
    }
}
