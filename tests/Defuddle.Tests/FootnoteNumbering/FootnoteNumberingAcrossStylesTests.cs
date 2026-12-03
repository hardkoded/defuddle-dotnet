// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

using AngleSharp.Html.Parser;

namespace Defuddle.Tests.FootnoteNumbering;

public sealed class FootnoteNumberingAcrossStylesTests
{
    private static string FootnoteMarkdown(string body)
    {
        var doc = new HtmlParser().ParseDocument(
            $"<html><body><article>{body}</article></body></html>"
        );
        var article = doc.QuerySelector("article")!;
        DefuddleFootnotes.StandardizeFootnotes(article);
        return MarkdownConverter.CreateMarkdownContent(
            article.OuterHtml,
            "https://example.com/post"
        );
    }

    [Fact]
    public void KeepsAnInlineSidenoteNextToAFootnoteList()
    {
        var markdown = FootnoteMarkdown(
            """
            <p>Side<span class="sidenote-container"><span class="sidenote">Sidenote text</span></span> and list<sup id="fnref:1"><a href="#fn:1">1</a></sup>.</p>
            <div class="footnotes"><ol><li id="fn:1"><p>List text <a href="#fnref:1">↩</a></p></li></ol></div>
            """
        );

        Assert.Equal("Side[^1] and list[^2].\n\n[^1]: Sidenote text\n\n[^2]: List text", markdown);
    }

    [Fact]
    public void KeepsEveryListFootnoteNextToAHiddenAsideFootnote()
    {
        var markdown = FootnoteMarkdown(
            """
            <p>A<span data-definition="note-a"><a href="#">*</a></span> B<sup id="fnref:b"><a href="#fn:b">1</a></sup> C<sup id="fnref:c"><a href="#fn:c">2</a></sup>.</p>
            <aside id="note-a" style="display:none">Aside text</aside>
            <div class="footnotes"><ol><li id="fn:b"><p>Note B</p></li><li id="fn:c"><p>Note C</p></li></ol></div>
            """
        );

        Assert.Equal(
            "A[^1] B[^2] C[^3].\n\n[^1]: Aside text\n\n[^2]: Note B\n\n[^3]: Note C",
            markdown
        );
    }

    [Fact]
    public void CollectsAFootnoteOnceWhenTwoCollectorsFindIt()
    {
        var markdown = FootnoteMarkdown(
            """
            <p>Text<sup id="fnref:1"><a href="#fn:1">1</a></sup>.</p>
            <div class="footnotes"><aside><ol start="1"><li id="fn:1">Only note</li></ol></aside></div>
            """
        );

        Assert.Equal("Text[^1].\n\n[^1]: Only note", markdown);
    }
}
