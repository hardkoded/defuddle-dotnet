// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

namespace Defuddle.Tests.Markdown;

/// <summary>Port of <c>describe('ragged table columns')</c> in <c>tests/markdown.test.ts</c>.</summary>
public sealed class RaggedTableColumnsTests
{
    [Fact]
    public async Task ShouldPreserveTrailingColumnsWhenBodyRowsAreWiderThanHeader()
    {
        var result = await MarkdownTestHelpers.ParseAsync(
            """
            <html><head><title>Test</title></head><body><article>
                            <table>
                                <tr><th>A</th><th>B</th></tr>
                                <tr><td>1</td><td>2</td><td>3</td></tr>
                                <tr><td>4</td><td>5</td><td>6</td></tr>
                            </table>
                        </article></body></html>
            """,
            "https://example.com"
        );
        Assert.Contains("| A | B |  |", result.ContentMarkdown);
        Assert.Contains("| --- | --- | --- |", result.ContentMarkdown);
        Assert.Contains("| 1 | 2 | 3 |", result.ContentMarkdown);
        Assert.Contains("| 4 | 5 | 6 |", result.ContentMarkdown);
    }

    [Fact]
    public async Task ShouldPadShortRowsWhenHeaderIsWiderThanBody()
    {
        var result = await MarkdownTestHelpers.ParseAsync(
            """
            <html><head><title>Test</title></head><body><article>
                            <table>
                                <tr><th>A</th><th>B</th><th>C</th></tr>
                                <tr><td>1</td><td>2</td></tr>
                                <tr><td>3</td></tr>
                            </table>
                        </article></body></html>
            """,
            "https://example.com"
        );
        Assert.Contains("| A | B | C |", result.ContentMarkdown);
        Assert.Contains("| --- | --- | --- |", result.ContentMarkdown);
        Assert.Contains("| 1 | 2 |  |", result.ContentMarkdown);
        Assert.Contains("| 3 |  |  |", result.ContentMarkdown);
    }

    [Fact]
    public async Task ShouldHandleTablesStartingWithAnEmptyOrNarrowRow()
    {
        var result = await MarkdownTestHelpers.ParseAsync(
            """
            <html><head><title>Test</title></head><body><article>
                            <table>
                                <tr><th></th></tr>
                                <tr><td>1</td><td>2</td></tr>
                            </table>
                        </article></body></html>
            """,
            "https://example.com"
        );
        Assert.Contains("|  |  |", result.ContentMarkdown);
        Assert.Contains("| --- | --- |", result.ContentMarkdown);
        Assert.Contains("| 1 | 2 |", result.ContentMarkdown);
    }

    [Fact]
    public async Task ShouldNotMiscountColumnsWhenCellsContainEscapedPipes()
    {
        var result = await MarkdownTestHelpers.ParseAsync(
            """
            <html><head><title>Test</title></head><body><article>
                            <table>
                                <tr><th>A | B</th><th>Example</th></tr>
                                <tr><td>OR</td><td>value</td></tr>
                            </table>
                        </article></body></html>
            """,
            "https://example.com"
        );
        Assert.Contains("| --- | --- |", result.ContentMarkdown);
        Assert.Contains("A \\| B", result.ContentMarkdown);
        Assert.DoesNotContain("| --- | --- | --- |", result.ContentMarkdown);
    }
}
