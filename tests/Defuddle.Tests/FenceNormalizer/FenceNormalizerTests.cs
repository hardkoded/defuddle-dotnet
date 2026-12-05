// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

using Defuddle.MathMlToLatex;
using FenceNormalizerUnderTest = Defuddle.MathMlToLatex.FenceNormalizer;

namespace Defuddle.Tests.FenceNormalizer;

/// <summary>
/// Maps to <c>data/usecases/mathml-to-latex-convertion/fence-normalizer.test.ts</c>, <c>describe('FenceNormalizer')</c> in <c>mathml-to-latex@1.8.0</c>.
/// </summary>
public sealed class FenceNormalizerTests
{
    private static MathMlElement El(
        string name,
        string value = "",
        List<MathMlElement>? children = null
    ) => new(name, value, children ?? []);

    private static MathMlElement Mo(string value) => El("mo", value);

    private static MathMlElement Mi(string value) => El("mi", value);

    private static MathMlElement Parent(params MathMlElement[] children) =>
        El("mrow", "", [.. children]);

    private static void AssertFenced(MathMlElement element, string open, string close)
    {
        Assert.Equal("mfenced", element.Name);
        Assert.Equal(open, element.Attributes["open"]);
        Assert.Equal(close, element.Attributes["close"]);
    }

    private static void AssertLeaf(MathMlElement element, string name, string value)
    {
        Assert.Equal(name, element.Name);
        Assert.Equal(value, element.Value);
    }

    private static string NameAndValue(MathMlElement c) => $"{c.Name}:{c.Value}";

    private static string NameAndOpenOrValue(MathMlElement c) =>
        $"{c.Name}:{(c.Attributes.TryGetValue("open", out var open) ? open : c.Value)}";

    [Fact]
    public void PairsSiblingParensIntoAnMfencedAndPassesALoneChildDirectly()
    {
        var root = Parent(Mo("("), Mi("x"), Mo(")"));

        new FenceNormalizerUnderTest(root).Normalize();

        Assert.Single(root.Children);
        var fenced = root.Children[0];
        Assert.Equal("mfenced", fenced.Name);
        Assert.Equal(
            new Dictionary<string, string> { ["open"] = "(", ["close"] = ")" },
            fenced.Attributes
        );
        Assert.Single(fenced.Children);
        AssertLeaf(fenced.Children[0], "mi", "x");
    }

    [Fact]
    public void WrapsMultiNodeContentInASingleMrowToAvoidSeparators()
    {
        var root = Parent(Mo("("), Mi("a"), Mo("+"), Mi("b"), Mo(")"));

        new FenceNormalizerUnderTest(root).Normalize();

        var fenced = root.Children[0];
        Assert.Equal("mfenced", fenced.Name);
        Assert.Single(fenced.Children);
        Assert.Equal("mrow", fenced.Children[0].Name);
        Assert.Equal(["a", "+", "b"], fenced.Children[0].Children.Select(c => c.Value));
    }

    [Fact]
    public void NestsPairs()
    {
        var root = Parent(Mo("("), Mo("["), Mi("a"), Mo("]"), Mo(")"));

        new FenceNormalizerUnderTest(root).Normalize();

        Assert.Single(root.Children);
        var outer = root.Children[0];
        AssertFenced(outer, "(", ")");
        var inner = outer.Children[0];
        AssertFenced(inner, "[", "]");
        AssertLeaf(inner.Children[0], "mi", "a");
    }

    [Fact]
    public void PairsMixedTypesParenWithBracket()
    {
        var root = Parent(Mo("("), Mi("a"), Mo("]"));

        new FenceNormalizerUnderTest(root).Normalize();

        AssertFenced(root.Children[0], "(", "]");
    }

    [Fact]
    public void LeavesAnUnmatchedOpenerUntouched()
    {
        var root = Parent(Mo("("), Mi("a"));

        new FenceNormalizerUnderTest(root).Normalize();

        Assert.Equal(["mo:(", "mi:a"], root.Children.Select(NameAndValue));
    }

    [Fact]
    public void LeavesAnUnmatchedCloserUntouched()
    {
        var root = Parent(Mi("a"), Mo(")"));

        new FenceNormalizerUnderTest(root).Normalize();

        Assert.Equal(["mi:a", "mo:)"], root.Children.Select(NameAndValue));
    }

    [Fact]
    public void PairsAMatchedVerticalBarPairAbsoluteValue()
    {
        var root = Parent(Mo("|"), Mi("a"), Mo("|"));

        new FenceNormalizerUnderTest(root).Normalize();

        Assert.Single(root.Children);
        AssertFenced(root.Children[0], "|", "|");
        AssertLeaf(root.Children[0].Children[0], "mi", "a");
    }

    [Fact]
    public void TogglesBarsSoConsecutivePairsDoNotCross()
    {
        var root = Parent(Mo("|"), Mi("a"), Mo("|"), Mo("+"), Mo("|"), Mi("b"), Mo("|"));

        new FenceNormalizerUnderTest(root).Normalize();

        Assert.Equal(["mfenced:|", "mo:+", "mfenced:|"], root.Children.Select(NameAndOpenOrValue));
    }

    [Fact]
    public void LeavesAnOddUnmatchedBarSelfBalanced()
    {
        var root = Parent(Mo("|"), Mi("a"), Mo("|"), Mi("b"), Mo("|"));

        new FenceNormalizerUnderTest(root).Normalize();

        Assert.Equal(["mfenced:|", "mi:b", "mo:|"], root.Children.Select(NameAndOpenOrValue));
    }

    [Fact]
    public void NestsABarPairInsideParenthesesAndViceVersa()
    {
        var parens = Parent(Mo("("), Mo("|"), Mi("x"), Mo("|"), Mo(")"));
        new FenceNormalizerUnderTest(parens).Normalize();
        var outer = parens.Children[0];
        AssertFenced(outer, "(", ")");
        AssertFenced(outer.Children[0], "|", "|");

        var bars = Parent(Mo("|"), Mo("("), Mi("x"), Mo(")"), Mo("|"));
        new FenceNormalizerUnderTest(bars).Normalize();
        var outerBar = bars.Children[0];
        AssertFenced(outerBar, "|", "|");
        AssertFenced(outerBar.Children[0], "(", ")");
    }

    [Fact]
    public void PairsAMatchedDoubleBarPairNorm()
    {
        var root = Parent(Mo("||"), Mi("a"), Mo("||"));

        new FenceNormalizerUnderTest(root).Normalize();

        Assert.Single(root.Children);
        AssertFenced(root.Children[0], "||", "||");
        AssertLeaf(root.Children[0].Children[0], "mi", "a");
    }

    [Fact]
    public void DoesNotCrossSingleAndDoubleBarsWhenImproperlyNested()
    {
        var root = Parent(Mo("|"), Mi("a"), Mo("||"), Mi("b"), Mo("|"));

        new FenceNormalizerUnderTest(root).Normalize();

        // A bar only closes a same-glyph bar on top, so nothing here pairs.
        Assert.Equal(["mo:|", "mi:a", "mo:||", "mi:b", "mo:|"], root.Children.Select(NameAndValue));
    }

    [Fact]
    public void NestsASingleBarPairInsideADoubleBarPair()
    {
        var root = Parent(Mo("||"), Mo("|"), Mi("x"), Mo("|"), Mo("||"));

        new FenceNormalizerUnderTest(root).Normalize();

        var outer = root.Children[0];
        AssertFenced(outer, "||", "||");
        AssertFenced(outer.Children[0], "|", "|");
    }

    [Fact]
    public void DescendsIntoNestedElements()
    {
        var root = Parent(El("mfrac", "", [Parent(Mo("("), Mi("x"), Mo(")")), Mi("y")]));

        new FenceNormalizerUnderTest(root).Normalize();

        var numerator = root.Children[0].Children[0];
        Assert.Single(numerator.Children);
        AssertFenced(numerator.Children[0], "(", ")");
    }

    [Fact]
    public void HandlesDeeplyNestedFencesWithoutOverflowingTheStack()
    {
        var depth = 20000;
        var openers = Enumerable.Range(0, depth).Select(_ => Mo("("));
        var closers = Enumerable.Range(0, depth).Select(_ => Mo(")"));
        var root = Parent([.. openers, Mi("x"), .. closers]);

        Assert.Null(Record.Exception(() => new FenceNormalizerUnderTest(root).Normalize()));

        // Walk down the nested mfenced chain and confirm the full depth was paired.
        var node = root.Children[0];
        var levels = 0;
        while (node is not null && node.Name == "mfenced")
        {
            levels += 1;
            node = node.Children[0];
        }

        Assert.Equal(depth, levels);
        AssertLeaf(node!, "mi", "x");
    }
}
