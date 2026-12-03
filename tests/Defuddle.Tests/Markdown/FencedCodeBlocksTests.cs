// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

namespace Defuddle.Tests.Markdown;

/// <summary>Port of <c>describe('fenced code blocks')</c> in <c>tests/markdown.test.ts</c>.</summary>
public sealed class FencedCodeBlocksTests
{
    [Fact]
    public void ShouldNotEscapeBackticksInsideACodeBlock()
    {
        var markdown = MarkdownConverter.CreateMarkdownContent(
            "<article><pre><code class=\"language-javascript\">res.write(`data: ${payload}`);</code></pre></article>",
            "https://example.com"
        );
        Assert.Contains("res.write(`data: ${payload}`);", markdown);
        Assert.DoesNotContain("\\`", markdown);
    }

    [Fact]
    public void ShouldLengthenTheFenceWhenTheCodeContainsAFenceLine()
    {
        var markdown = MarkdownConverter.CreateMarkdownContent(
            """
            <article><pre><code class="language-markdown">```js
            const a = 1;
            ```</code></pre></article>
            """,
            "https://example.com"
        );
        Assert.Contains("````markdown\n```js\nconst a = 1;\n```\n````", markdown);
    }

    [Fact]
    public void ShouldSizeTheFencePastTheLongestFenceLineInTheCode()
    {
        var markdown = MarkdownConverter.CreateMarkdownContent(
            "<article><pre><code>a\n`````\nb</code></pre></article>",
            "https://example.com"
        );
        Assert.Contains("``````\na\n`````\nb\n``````", markdown);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void ShouldLengthenTheFenceForAClosingFenceIndentedByNSpaces(int indent)
    {
        var code = "before\n" + new string(' ', indent) + "```\nafter";
        var markdown = MarkdownConverter.CreateMarkdownContent(
            "<article><pre><code>" + code + "</code></pre><p>Following paragraph</p></article>",
            "https://example.com"
        );
        Assert.Equal("````\n" + code + "\n````\n\nFollowing paragraph", markdown);
    }

    [Fact]
    public void ShouldSizeTheFencePastTheLongestIndentedBacktickRun()
    {
        var markdown = MarkdownConverter.CreateMarkdownContent(
            "<article><pre><code>before\n```\n  `````\nafter</code></pre></article>",
            "https://example.com"
        );
        Assert.Equal("``````\nbefore\n```\n  `````\nafter\n``````", markdown);
    }

    [Fact]
    public void ShouldKeepTheStandardFenceForCodeWithoutBackticks()
    {
        var markdown = MarkdownConverter.CreateMarkdownContent(
            "<article><pre><code class=\"language-python\">print(\"hi\")</code></pre></article>",
            "https://example.com"
        );
        Assert.Contains("```python\nprint(\"hi\")\n```", markdown);
    }

    [Fact]
    public void ShouldLeaveCodeUntouchedByTheMarkdownCleanup()
    {
        var markdown = MarkdownConverter.CreateMarkdownContent(
            """
            <article><p>Intro</p><pre><code>a = 1



            b = y[](z)
            print("wow!![a](b)")
            &gt;
            &gt;
            &gt;</code></pre></article>
            """,
            "https://example.com"
        );
        Assert.Equal(
            "Intro\n\n```\na = 1\n\n\n\nb = y[](z)\nprint(\"wow!![a](b)\")\n>\n>\n>\n```",
            markdown
        );
    }

    [Fact]
    public void ShouldNotEndACodeBlockAtAShorterFenceInsideIt()
    {
        var markdown = MarkdownConverter.CreateMarkdownContent(
            "<article><pre><code>a\n```\n\n\n\nb</code></pre></article>",
            "https://example.com"
        );
        Assert.Equal("````\na\n```\n\n\n\nb\n````", markdown);
    }

    [Fact]
    public void ShouldNotStartACodeBlockAtInlineCodeThatOpensALine()
    {
        var markdown = MarkdownConverter.CreateMarkdownContent(
            "<article><p><code>a`b``c</code> starts the line</p><p>First</p><a href=\"https://example.com/x\"></a><p>Second</p></article>",
            "https://example.com"
        );
        Assert.Equal("```a`b``c``` starts the line\n\nFirst\n\nSecond", markdown);
    }

    [Fact]
    public void ShouldKeepBlankLinesInCodeInsideAListItem()
    {
        var markdown = MarkdownConverter.CreateMarkdownContent(
            "<article><ul><li>Item<pre><code>a\n\nb</code></pre></li></ul></article>",
            "https://example.com"
        );
        Assert.Equal("- Item\n\t```\n\ta\n\t\n\tb\n\t```", markdown);
    }

    [Fact]
    public void ShouldKeepBlankLinesInCodeInsideABlockquote()
    {
        var markdown = MarkdownConverter.CreateMarkdownContent(
            "<article><blockquote><pre><code>a\n\n\nb</code></pre></blockquote></article>",
            "https://example.com"
        );
        Assert.Equal("> ```\n> a\n> \n> \n> b\n> ```", markdown);
    }
}
