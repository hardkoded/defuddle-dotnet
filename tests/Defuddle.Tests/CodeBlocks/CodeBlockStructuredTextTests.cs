// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

using AngleSharp.Dom;

namespace Defuddle.Tests.CodeBlocks;

/// <summary>
/// Maps to <c>describe('code block structured text')</c> in <c>tests/code-blocks.test.ts</c>. Upstream also counts the
/// <c>querySelector</c> calls with a spy; see <c>tests/parity/not-ported.md</c>.
/// </summary>
public sealed class CodeBlockStructuredTextTests
{
    private static IElement Transform(IElement element, IDocument document) =>
        DefuddleCode.CodeBlockRules[0].Transform(element, document);

    [Fact]
    public void ScansAHighlightedTableBodyAtMostOnceForLineElements()
    {
        var document = TestHelpers.ParseDocument(
            TestHelpers.ReadFixture("codeblocks--highlight-table")
        );

        var result = Transform(document.QuerySelector("table")!, document);

        Assert.Equal(
            "const first = 1;\nconst second = 2;\nconsole.log(first + second);",
            result.QuerySelector("code")?.TextContent
        );
    }

    [Fact]
    public void DoesNotRepeatLineSearchesAsAGistStyleTableGrows()
    {
        var rows = Enumerable
            .Range(0, 1000)
            .Select(i => $"<tr><td>{i + 1}</td><td>const value{i} = {i};</td></tr>");
        var document = TestHelpers.ParseDocument(
            $"<html><body><table class=\"highlight\"><tbody>\n{string.Join("\n", rows)}\n</tbody></table></body></html>"
        );

        var result = Transform(document.QuerySelector("table")!, document);

        Assert.Equal(
            string.Join(
                "\n",
                Enumerable.Range(0, 1000).Select(i => $"{i + 1}const value{i} = {i};")
            ),
            result.TextContent
        );
    }

    [Fact]
    public void DoesNotSearchForLineElementsForNonWhitespaceTextNodes()
    {
        var document = TestHelpers.ParseDocument("<html><body><pre></pre></body></html>");
        var pre = document.QuerySelector("pre")!;
        for (var i = 0; i < 1000; i++)
        {
            pre.AppendChild(document.CreateTextNode($"value{i} "));
        }

        var expected = pre.TextContent.Trim();

        var result = Transform(pre, document);

        Assert.Equal(expected, result.TextContent);
    }

    [Theory]
    [InlineData("data-line=\"\"")]
    [InlineData("class=\"line\"")]
    public void SkipsSeparatorsButPreservesBlankLinesWith(string attribute)
    {
        var document = TestHelpers.ParseDocument(
            $"<html><body><pre><code>\n<span {attribute}>first</span>\n<span {attribute}></span>\n<span {attribute}>  second</span>\n</code></pre></body></html>"
        );

        var result = Transform(document.QuerySelector("pre")!, document);

        Assert.Equal("first\n\n  second", result.TextContent);
    }
}
