// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

using System.Diagnostics;
using System.Globalization;
using Xunit.Abstractions;

namespace Defuddle.Tests.Perf;

/// <summary>
/// Pages with thousands of sibling elements. Several DOM operations of AngleSharp scan siblings or the whole document, so
/// a careless traversal takes quadratic time or worse on them. These have no upstream test. The limits are several times
/// what a parse takes, so that only such a regression reaches them.
/// </summary>
public sealed class ManySiblingsPerformanceTests(ITestOutputHelper output)
{
    [Theory]
    [InlineData("<div style=\"display:none\">hidden</div>\n", 10000)]
    [InlineData("<div></div>\n", 20000)]
    [InlineData("<div><div></div></div>\n", 10000)]
    public void ParsesManySiblingDivsInReasonableTime(string unit, int count)
    {
        var html =
            "<html><head><title>T</title></head><body><article><p>Some words here to read.</p>"
            + string.Concat(Enumerable.Repeat(unit, count))
            + "</article></body></html>";

        var watch = Stopwatch.StartNew();
        var result = DefuddleParser.ParseHtml(html, new DefuddleOptions { Markdown = true });
        watch.Stop();

        output.WriteLine(
            string.Format(
                CultureInfo.InvariantCulture,
                "{0:F0} ms",
                watch.Elapsed.TotalMilliseconds
            )
        );
        Assert.Contains("Some words here to read.", result.Content);
        Assert.True(watch.Elapsed < TimeSpan.FromSeconds(40), "The parse took " + watch.Elapsed);
    }
}
