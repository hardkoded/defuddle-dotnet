// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

using AngleSharp.Dom;

namespace Defuddle.Tests.ClassSelectors;

/// <summary>Maps to <c>describe('Generated selectors (%s)')</c> in <c>tests/class-selectors.test.ts</c>.</summary>
public sealed class GeneratedSelectorsTests
{
    private const string Url = "https://example.com/article";

    private const string Prose =
        "<p>This is the main article with meaningful prose about a practical experiment. It explains the methods used to collect observations and the reasoning behind the conclusions. Readers need the complete text to understand how the results were obtained and what they mean.</p>";

    private static readonly string s_longProse = string.Concat(Enumerable.Repeat(Prose, 4));

    private static IDocument Parse(string html) => TestHelpers.ParseDocument(html);

    private static string SelectorFor(IDocument document, IElement element) =>
        new DefuddleParser(document).GetElementSelector(element);

    [Theory]
    [InlineData("@container/main")]
    [InlineData("group/scroll-root")]
    [InlineData("mb-5.5")]
    [InlineData("2xl:flex")]
    [InlineData("123")]
    [InlineData("a\"b")]
    [InlineData("a\\b")]
    [InlineData("safe-class")]
    [InlineData("--custom")]
    [InlineData("pt-[131px]")]
    [InlineData("bg-[#fff]")]
    [InlineData("p-4!")]
    [InlineData("a,b")]
    [InlineData("a'b")]
    [InlineData("x\x0001y")]
    [InlineData("a b")]
    public void RoundTripsClassToTheExactElement(string className)
    {
        var document = Parse("<html><body><div>First</div><div>Second</div></body></html>");
        var target = document.Body!.Children[1];
        foreach (var element in document.Body.Children)
        {
            element.SetAttribute("class", className);
        }

        Assert.Same(target, document.QuerySelector(SelectorFor(document, target)));
    }

    [Theory]
    [InlineData("S:5")]
    [InlineData("123")]
    [InlineData("-5")]
    [InlineData("-")]
    [InlineData("a\"b")]
    [InlineData("a b")]
    [InlineData("a\\b")]
    [InlineData("étiquette")]
    [InlineData("post:")]
    [InlineData("a\nb")]
    public void RoundTripsId(string id)
    {
        var document = Parse("<html><body><div>Target</div></body></html>");
        var target = document.QuerySelector("div")!;
        target.Id = id;

        Assert.Same(target, document.QuerySelector(SelectorFor(document, target)));
    }

    [Fact]
    public void RoundTripsAMultiClassElementUnderATailwindArbitraryValueAncestor()
    {
        var document = Parse(
            "<html><body><section><div class=\"pt-[131px] bg-[#fff] container\"><article class=\"story lead\">Target</article><article class=\"story\">Other</article></div></section></body></html>"
        );
        var target = document.QuerySelector("article")!;

        var selector = SelectorFor(document, target);

        Assert.DoesNotContain(":nth-of-type", selector);
        Assert.Same(target, document.QuerySelector(selector));
    }

    [Fact]
    public void RoundTripsAParagraphUnderAnAncestorWithASpecialId()
    {
        var document = Parse("<html><body><div id=\"post:\"><p>Target</p></div></body></html>");
        var target = document.QuerySelector("p")!;

        Assert.Same(target, document.QuerySelector(SelectorFor(document, target)));
    }

    [Fact]
    public async Task ExtractsHiddenContentUnderATailwindArbitraryValueAncestor()
    {
        var html =
            $"<html><head><title>Selector example</title></head><body><p>Short visible content.</p><div class=\"pt-[131px] bg-[#fff]\"><div hidden class=\"story\">{s_longProse}</div><div class=\"story\">Unrelated sibling.</div></div></body></html>";

        var result = await TestHelpers.DefuddleAsync(html, Url);

        Assert.Contains("meaningful prose", result.Content);
        Assert.DoesNotContain("Short visible content", result.Content);
        Assert.DoesNotContain("Unrelated sibling", result.Content);
    }

    [Fact]
    public async Task ReturnsADebugContentSelectorThatResolvesInAFreshDocument()
    {
        var html =
            $"<html><head><title>Selector example</title></head><body><main><div style=\"display:none\">Hidden</div><div class=\"post\">{s_longProse}</div><div class=\"post\">Short</div></main></body></html>";

        var result = await TestHelpers.DefuddleAsync(
            html,
            Url,
            new DefuddleOptions { Debug = true }
        );

        var selector = result.Debug!.ContentSelector;
        var fresh = Parse(html);
        Assert.Contains("meaningful prose", fresh.QuerySelector(selector)?.TextContent);
        var retry = await TestHelpers.DefuddleAsync(
            html,
            Url,
            new DefuddleOptions { ContentSelector = selector }
        );
        Assert.Contains("meaningful prose", retry.Content);
        Assert.DoesNotContain("Short</", retry.Content);
    }

    [Theory]
    [InlineData("actual-story")]
    [InlineData("@container/main")]
    [InlineData("pt-[131px]")]
    public void KeepsUniqueClassStableAcrossShadowRootHoisting(string className)
    {
        var document = Parse(
            "<html><body><section><template shadowrootmode=\"open\"><div>Hoisted widget</div></template><div>Article</div><div>Other widget</div></section></body></html>"
        );
        var target = document.QuerySelector("section > div")!;
        target.ClassName = className;

        var selector = SelectorFor(document, target);

        Assert.DoesNotContain(":nth-of-type", selector);
        var clone = (IDocument)document.Clone(true);
        DefuddleParser.FlattenDeclarativeShadowRoots(clone);
        Assert.Equal("Article", clone.QuerySelector(selector)?.TextContent);
    }

    [Fact]
    public async Task KeepsTheHiddenContentSelectorValidAcrossStreamedContentSwaps()
    {
        var html =
            $"<html><head><title>Selector example</title></head><body><section><template id=\"B:0\"></template><div class=\"card\">Skeleton one</div><div class=\"card\">Skeleton two</div><!--/$--><div class=\"card\">Short visible teaser.</div><div class=\"card\"><div hidden>{s_longProse}</div></div></section><div hidden id=\"S:0\"><div class=\"card\">Streamed card.</div></div><script>$RC(\"B:0\",\"S:0\")</script></body></html>";
        var document = Parse(html);
        var parser = new DefuddleParser(document);

        var selector = parser.FindLargestHiddenContentSelector()!;

        var clone = (IDocument)document.Clone(true);
        parser.ResolveStreamedContent(clone);
        Assert.Contains("meaningful prose", clone.QuerySelector(selector)?.TextContent);
        var result = await TestHelpers.DefuddleAsync(html, Url);
        Assert.Contains("meaningful prose", result.Content);
        Assert.DoesNotContain("Short visible teaser", result.Content);
        Assert.DoesNotContain("Streamed card", result.Content);
    }
}
