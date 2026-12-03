// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

using System.Diagnostics;

namespace Defuddle.Tests.ManySiblingDivs;

/// <summary>
/// .NET-only. Upstream has no test for this. AngleSharp searches a parent's child list on every tree change, so code that
/// worked on one sibling at a time took quadratic time on a page with many sibling divs (issue #7).
/// </summary>
public sealed class ManySiblingDivsTests
{
    [Theory]
    [InlineData("<div hidden><div><span>a</span></div></div>")]
    [InlineData("<div>some text here</div>")]
    [InlineData("<div><p>para</p></div>")]
    public async Task ConvertsManySiblingDivsInBoundedTime(string sibling)
    {
        var html =
            "<html><body><article><p>Hello world text that is long enough to count as content.</p>"
            + string.Concat(Enumerable.Repeat(sibling, 20_000))
            + "</article></body></html>";

        var timer = Stopwatch.StartNew();
        var result = await DefuddleParser.ParseHtmlAsync(html);

        Assert.Contains("Hello world", result.Content);
        // Before the fix this took 90 seconds or more.
        Assert.True(timer.Elapsed < TimeSpan.FromSeconds(30), $"Took {timer.Elapsed}.");
    }

    [Theory]
    [InlineData(5)]
    [InlineData(300)]
    public async Task KeepsTheSameOutputForFewAndManySiblings(int count)
    {
        var html =
            "<html><body><article><p>Hello world text that is long enough to count as content.</p>"
            + string.Concat(Enumerable.Range(0, count).Select(i => $"<div>sibling {i} text</div>"))
            + "</article></body></html>";

        var result = await DefuddleParser.ParseHtmlAsync(html);

        // The bulk path for many siblings must give the same paragraphs as editing them one at a time.
        var expected = string.Join(
            " ",
            Enumerable.Range(0, count).Select(i => $"sibling {i} text")
        );
        var text = string.Join(
            " ",
            System
                .Text.RegularExpressions.Regex.Replace(result.Content, "<[^>]+>", " ")
                .Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)
        );
        Assert.Contains(expected, text);
        Assert.Equal(
            count,
            System.Text.RegularExpressions.Regex.Matches(result.Content, "<p>sibling").Count
        );
    }
}
