// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

using AngleSharp.Dom;

namespace Defuddle.Tests.SelectorRemovals;

public sealed class InlineContentAnchorIdsTests
{
    [Theory]
    [InlineData("span")]
    [InlineData("a")]
    [InlineData("em")]
    [InlineData("strong")]
    public void PreservesATermInsideAParagraph(string tag)
    {
        var document = Remove(
            $"<html><body><p>“<{tag} id=\"term-related-claim\">related claim</{tag}>” means a claim for damages.</p></body></html>"
        );

        Assert.Equal("“related claim” means a claim for damages.", Paragraph(document));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void PreservesNestedInlineAnchors(bool debug)
    {
        var document = Remove(
            "<html><body><p>A <em><a href=\"/definition\" id=\"term-related-claim\"><span>related claim</span></a></em> must be considered.</p></body></html>",
            debug ? [] : null
        );

        var link = document.QuerySelector("a");
        Assert.Equal("related claim", link?.TextContent);
        Assert.Equal("/definition", link?.GetAttribute("href"));
    }

    [Theory]
    [InlineData("class")]
    [InlineData("data-component")]
    [InlineData("data-test")]
    [InlineData("data-testid")]
    [InlineData("data-test-id")]
    [InlineData("data-qa")]
    [InlineData("data-cy")]
    public void StillChecksAttributeForInlineClutter(string attribute)
    {
        var document = Remove(
            $"<html><body><p>Article <span id=\"term-related-claim\" {attribute}=\"related-posts\">Read more stories</span> continues.</p></body></html>"
        );

        Assert.Null(document.QuerySelector("span"));
        Assert.Equal("Article  continues.", Paragraph(document));
    }

    [Theory]
    [InlineData("hidden")]
    [InlineData("class=\"promo\"")]
    [InlineData("id=\"comments\"")]
    public void StillRemovesExactSelectorMatches(string attribute)
    {
        var document = Remove(
            $"<html><body><p>Article <span {attribute}>Clutter</span> continues.</p></body></html>"
        );

        Assert.Null(document.QuerySelector("span"));
    }

    [Fact]
    public void StillRemovesABlockLevelRelatedPostsContainer()
    {
        var document = Remove(
            "<html><body><p>Article text.</p><div id=\"related-posts\"><p>Read more stories.</p></div></body></html>"
        );

        Assert.Null(document.GetElementById("related-posts"));
        Assert.Equal("Article text.", Paragraph(document));
    }

    [Fact]
    public void StillChecksIdsOnTheParagraphItself()
    {
        var document = Remove(
            "<html><body><p id=\"related-posts\">Read more stories.</p></body></html>"
        );

        Assert.Null(document.QuerySelector("p"));
    }

    [Fact]
    public void StillChecksInlineIdsOutsideParagraphs()
    {
        var document = Remove(
            "<html><body><div><span id=\"related-posts\">Read more stories.</span></div></body></html>"
        );

        Assert.Null(document.QuerySelector("span"));
    }

    private static IDocument Remove(string html, List<DebugRemoval>? debugRemovals = null)
    {
        var document = TestHelpers.ParseDocument(html);
        DefuddleSelectors.RemoveBySelector(document, true, true, null, false, debugRemovals);
        return document;
    }

    private static string? Paragraph(IDocument document) =>
        document.QuerySelector("p")?.TextContent;
}
