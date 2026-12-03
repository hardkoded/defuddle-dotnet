// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

using AngleSharp.Dom;

namespace Defuddle.Tests;

/// <summary>
/// The DOM helpers that stand in for AngleSharp members which take too long on large pages. These have no upstream test.
/// </summary>
public sealed class DefuddleDomTests
{
    private static IElement Body(string html) =>
        TestHelpers.ParseDocument("<html><body>" + html + "</body></html>").Body!;

    private static string Siblings(int count) =>
        string.Concat(Enumerable.Repeat("text<i></i><!--c-->", count));

    private static void AssertSiblingsMatchAngleSharp(INode node)
    {
        Assert.Same(node.NextSibling, DefuddleDom.NextSibling(node));
        Assert.Same(node.PreviousSibling, DefuddleDom.PreviousSibling(node));
        Assert.Same(
            node.Parent!.ChildNodes.SkipWhile(n => n != node)
                .Skip(1)
                .OfType<IElement>()
                .FirstOrDefault(),
            DefuddleDom.NextElementSibling(node)
        );
        Assert.Same(
            node.Parent!.ChildNodes.TakeWhile(n => n != node).OfType<IElement>().LastOrDefault(),
            DefuddleDom.PreviousElementSibling(node)
        );
    }

    [Theory]
    [InlineData(3)]
    [InlineData(40)]
    public void FindsSiblingsAfterTheChildrenChange(int count)
    {
        var body = Body(Siblings(count));
        var nodes = body.ChildNodes.ToList();
        foreach (var node in nodes)
        {
            AssertSiblingsMatchAngleSharp(node);
        }

        for (var i = 0; i < nodes.Count; i += 4)
        {
            body.RemoveChild(nodes[i]);
        }

        body.InsertBefore(body.Owner!.CreateElement("b"), body.FirstChild);
        foreach (var node in Enumerable.Reverse(body.ChildNodes.ToList()))
        {
            AssertSiblingsMatchAngleSharp(node);
        }

        Assert.Null(DefuddleDom.NextSibling(nodes[0]));
    }

    [Fact]
    public void NormalizeMergesAdjacentTextAndRemovesEmptyText()
    {
        var body = Body("<div><i></i></div>");
        var document = body.Owner!;
        var div = body.FirstElementChild!;
        foreach (var text in new[] { "", "a", "", "b", "c" })
        {
            div.AppendChild(document.CreateTextNode(text));
        }

        div.InsertBefore(document.CreateTextNode(""), div.FirstChild);
        div.FirstElementChild!.AppendChild(document.CreateTextNode("d"));
        div.FirstElementChild!.AppendChild(document.CreateTextNode("e"));

        DefuddleDom.Normalize(body);

        Assert.Equal(2, div.ChildNodes.Length);
        Assert.Equal("abc", div.LastChild!.TextContent);
        Assert.Equal("de", Assert.Single(div.FirstElementChild!.ChildNodes).TextContent);
    }

    [Fact]
    public void MovesChildrenIntoAFragmentOfAnotherDocument()
    {
        var body = Body("a<p>b</p>");
        var other = TestHelpers.ParseDocument("<html></html>");
        var fragment = other.CreateDocumentFragment();

        DefuddleDom.MoveChildren(body, fragment);

        Assert.False(body.HasChildNodes);
        Assert.Equal(2, fragment.ChildNodes.Length);
        Assert.All(fragment.ChildNodes, node => Assert.Same(other, node.Owner));
        Assert.All(fragment.ChildNodes, node => Assert.Same(fragment, node.Parent));
    }

    [Fact]
    public void RemovesTheDivAfterTheLoadMorePostsElement()
    {
        var result = DefuddleParser.ParseHtml(
            "<html><body><article><p>Kept paragraph.</p><span data-testid=\"load-more-posts\">m</span>\n"
                + "<div><p>Removed paragraph.</p></div><div><p>Another kept paragraph.</p></div></article></body></html>"
        );

        Assert.DoesNotContain("Removed paragraph.", result.Content);
        Assert.Contains("Another kept paragraph.", result.Content);
    }
}
