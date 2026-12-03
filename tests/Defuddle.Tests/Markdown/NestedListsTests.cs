// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

namespace Defuddle.Tests.Markdown;

/// <summary>Port of <c>describe('nested lists')</c> in <c>tests/markdown.test.ts</c>.</summary>
public sealed class NestedListsTests
{
    [Fact]
    public void ShouldGiveSiblingItemsAtTheSameDepthTheSameIndentation()
    {
        var markdown = MarkdownConverter.CreateMarkdownContent(
            "<article><ul><li>A<ul><li>B1</li><li>B2</li><li>B3</li></ul></li></ul></article>",
            "https://example.com"
        );
        Assert.Contains("- A\n\t- B1\n\t- B2\n\t- B3", markdown);
    }

    [Fact]
    public void ShouldIndentByExactlyOneTabPerLevelOfNesting()
    {
        var markdown = MarkdownConverter.CreateMarkdownContent(
            "<article><ul><li>A1</li><li>A2<ul><li>B1</li><li>B2<ul><li>C1</li><li>C2</li></ul></li><li>B3</li></ul></li><li>A3</li></ul></article>",
            "https://example.com"
        );
        Assert.Contains("- A1\n- A2\n\t- B1\n\t- B2\n\t\t- C1\n\t\t- C2\n\t- B3\n- A3", markdown);
    }

    [Fact]
    public void ShouldIndentNestedOrderedListsWithoutBreakingNumbering()
    {
        var markdown = MarkdownConverter.CreateMarkdownContent(
            "<article><ol start=\"3\"><li>one<ol><li>a</li><li>b</li></ol></li><li>two</li></ol></article>",
            "https://example.com"
        );
        Assert.Contains("3. one\n\t1. a\n\t2. b\n4. two", markdown);
    }

    [Fact]
    public void ShouldIndentAnOrderedListNestedInsideAnUnorderedList()
    {
        var markdown = MarkdownConverter.CreateMarkdownContent(
            "<article><ul><li>bullet<ol><li>first</li><li>second</li></ol></li></ul></article>",
            "https://example.com"
        );
        Assert.Contains("- bullet\n\t1. first\n\t2. second", markdown);
    }

    [Fact]
    public void ShouldKeepIndentingContinuationParagraphsInsideAListItem()
    {
        var markdown = MarkdownConverter.CreateMarkdownContent(
            "<article><ul><li><p>para one</p><p>para two</p></li><li>next</li></ul></article>",
            "https://example.com"
        );
        Assert.Contains("- para one\n\n\tpara two\n- next", markdown);
    }

    [Fact]
    public void ShouldIndentAListThatIsADirectChildOfAnotherList()
    {
        var markdown = MarkdownConverter.CreateMarkdownContent(
            "<article><ul><li>A1</li><ul><li>B1</li><li>B2</li></ul><li>A2</li></ul></article>",
            "https://example.com"
        );
        Assert.Contains("- A1\n\t- B1\n\t- B2\n- A2", markdown);
    }
}
