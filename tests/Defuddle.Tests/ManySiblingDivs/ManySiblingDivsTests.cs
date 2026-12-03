// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

using System.Diagnostics;
using AngleSharp.Html.Parser;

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
    [InlineData("<div>some text here</div>")]
    [InlineData("<div><div>nested text</div></div>")]
    [InlineData("<div><p>para</p></div>")]
    [InlineData("<section></section>")]
    public async Task ConvertsManySiblingsBelowTheTopLevelInBoundedTime(string sibling)
    {
        var html =
            "<html><body><article><p>Hello world text that is long enough to count as content.</p>"
            + "<section><div>"
            + string.Concat(Enumerable.Repeat(sibling, 20_000))
            + "</div></section></article></body></html>";

        var timer = Stopwatch.StartNew();
        var result = await DefuddleParser.ParseHtmlAsync(html);

        Assert.Contains("Hello world", result.Content);
        Assert.True(timer.Elapsed < TimeSpan.FromSeconds(30), $"Took {timer.Elapsed}.");
    }

    [Theory]
    [InlineData("<div>sibling {0} text</div>", 5)]
    [InlineData("<div>sibling {0} text</div>", 127)]
    [InlineData("<div>sibling {0} text</div>", 128)]
    [InlineData("<div>sibling {0} text</div>", 300)]
    [InlineData("<div></div><div>sibling {0} text</div>", 300)]
    [InlineData("<div><div>sibling {0} text</div></div>", 300)]
    [InlineData("<div><p>sibling {0} text</p></div>", 300)]
    [InlineData("<em>sibling {0} text</em>", 127)]
    [InlineData("<em>sibling {0} text</em>", 300)]
    [InlineData("<section><div>sibling {0} text</div></section>", 300)]
    [InlineData("<section><div><div>sibling {0} text</div></div><div></div></section>", 300)]
    public async Task KeepsTheSameOutputForFewAndManySiblings(string sibling, int count)
    {
        var html =
            "<html><body><article><p>Hello world text that is long enough to count as content.</p>"
            + string.Concat(Enumerable.Range(0, count).Select(i => string.Format(sibling, i)))
            + "</article></body></html>";

        var result = await DefuddleParser.ParseHtmlAsync(html);

        // The bulk path for many siblings must give the same text, in the same order, as editing them one at a time.
        var document = await new HtmlParser().ParseDocumentAsync(result.Content);
        var text = string.Join(
            " ",
            document.Body!.TextContent.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)
        );
        var expected = string.Join(
            " ",
            Enumerable.Range(0, count).Select(i => $"sibling {i} text")
        );
        Assert.Contains(expected, text);
        Assert.Equal(count, document.Body.TextContent.Split("sibling").Length - 1);
    }

    [Theory]
    [InlineData("<div>sibling {0} text</div>", 5)]
    [InlineData("<div>sibling {0} text</div>", 127)]
    [InlineData("<div>sibling {0} text</div>", 128)]
    [InlineData("<div>sibling {0} text</div>", 300)]
    [InlineData("<div></div><div>sibling {0} text</div>", 300)]
    [InlineData("<div><div>sibling {0} text</div></div>", 300)]
    [InlineData("<div><p>sibling {0} text</p></div>", 300)]
    [InlineData("<em>sibling {0} text</em>", 127)]
    [InlineData("<em>sibling {0} text</em>", 300)]
    [InlineData("<section><div>sibling {0} text</div></section>", 300)]
    [InlineData("<section><div><div>sibling {0} text</div></div><div></div></section>", 300)]
    public async Task KeepsTheSameOutputForFewAndManySiblingsBelowTheTopLevel(
        string sibling,
        int count
    )
    {
        var html =
            "<html><body><article><p>Hello world text that is long enough to count as content.</p><section><div>"
            + string.Concat(Enumerable.Range(0, count).Select(i => string.Format(sibling, i)))
            + "</div></section></article></body></html>";

        var result = await DefuddleParser.ParseHtmlAsync(html);

        // The bulk path for many siblings must give the same text, in the same order, as editing them one at a time.
        var document = await new HtmlParser().ParseDocumentAsync(result.Content);
        var text = string.Join(
            " ",
            document.Body!.TextContent.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)
        );
        var expected = string.Join(
            " ",
            Enumerable.Range(0, count).Select(i => $"sibling {i} text")
        );
        Assert.Contains(expected, text);
        Assert.Equal(count, document.Body.TextContent.Split("sibling").Length - 1);
    }
}
