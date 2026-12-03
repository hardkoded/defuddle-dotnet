// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

using System.Diagnostics;
using System.Text.RegularExpressions;

namespace Defuddle.Tests.SlowPaths;

public sealed class SlowPathsTests
{
    private static readonly TimeSpan s_limit = TimeSpan.FromSeconds(2);

    private static readonly Regex s_entryPattern = new(
        @"(.+?)\s+([0-9]+(?:\.[0-9]+)?[wx])",
        RegexOptions.None,
        TimeSpan.FromSeconds(30)
    );

    private static TimeSpan Parse(string body, string head = "")
    {
        var html =
            "<html><head><title>T</title>"
            + head
            + "</head><body><article><p>Some real article text paragraph that is long enough for the extractor to find the content.</p>"
            + body
            + "</article></body></html>";
        var timer = Stopwatch.StartNew();
        new DefuddleParser(
            TestHelpers.ParseDocument(html),
            new DefuddleOptions { Url = "https://example.com/" }
        ).Parse();
        return timer.Elapsed;
    }

    [Fact]
    public void ScansUnclosedLatexDelimitersInLinearTime()
    {
        var text = string.Concat(Enumerable.Repeat("a \\( b $$ c \\[ d $ ", 4000));

        var elapsed = Parse(
            "<p>" + text + "</p>",
            "<script>MathJax = { tex: {} }</script>"
        );

        Assert.True(elapsed < s_limit, $"took {elapsed}");
    }

    [Fact]
    public void ConvertsClosedLatexDelimitersAfterUnclosedOnes()
    {
        var parser = new DefuddleParser(
            TestHelpers.ParseDocument(
                "<html><head><title>T</title><script>MathJax = {}</script></head><body><article>"
                    + "<p>Intro text for the article that is long enough to be selected as content here. $$ unclosed \\( then \\(x^2\\) and $\\alpha$ done.</p>"
                    + "</article></body></html>"
            ),
            new DefuddleOptions { Url = "https://example.com/" }
        );

        var content = parser.Parse().Content;

        Assert.Contains("x^2", content);
        Assert.Contains("alpha", content);
    }

    [Fact]
    public void ReadsHostileSrcsetsInLinearTime()
    {
        var spaces = "a" + new string(' ', 40000) + "b 100w";
        var lines = string.Concat(Enumerable.Repeat("a\n", 20000)) + " 100w";

        foreach (var srcset in new[] { spaces, lines })
        {
            var elapsed = Parse($"<img src=\"a.png\" srcset=\"{srcset}\">");
            Assert.True(elapsed < s_limit, $"took {elapsed}");
        }
    }

    [Theory]
    [InlineData("a.png 1x, b.png 2x")]
    [InlineData("a.png 100w,\nb.png  200w\n")]
    [InlineData("a,b.png 1.5x, c 3w")]
    [InlineData("x 12.w y 3w")]
    [InlineData("a \n b 1w \n\n c d 2x")]
    [InlineData("1w 2w 3x")]
    [InlineData("a   b")]
    [InlineData(" 1w")]
    [InlineData("a 1w\rb 2w")]
    public void SrcsetEntriesMatchTheEntryPattern(string srcset)
    {
        var expected = s_entryPattern
            .Matches(srcset)
            .Select(m => (m.Index, m.Length, m.Groups[1].Value, m.Groups[2].Value))
            .ToList();

        var actual = DefuddleDom
            .SrcsetEntries(srcset)
            .Select(e => (e.Index, e.Length, e.Url, e.Descriptor))
            .ToList();

        Assert.Equal(expected, actual);
    }
}
