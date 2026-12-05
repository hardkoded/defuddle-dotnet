// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

using Defuddle.MathMlToLatex;
using Defuddle.Tests.MathMlStringsFixtures;

namespace Defuddle.Tests.XmlToMathMlAdapter;

/// <summary>
/// Maps to <c>infra/usecases/xmldom-to-mathml-elements/xml-to-mathml-adapter.test.ts</c>, <c>describe('#convert')</c> in <c>mathml-to-latex@1.8.0</c>.
/// </summary>
/// <remarks>
/// Upstream builds the adapter with an <c>ErrorHandler</c>. The port has none, because its HTML parser accepts attributes
/// without a value (see <see cref="Defuddle.MathMlToLatex.XmlToMathMlAdapter"/>). Like upstream's <c>toMatchObject</c>, the
/// attributes are a subset match and the children match one to one.
/// </remarks>
public sealed class ConvertTests
{
    private static Defuddle.MathMlToLatex.XmlToMathMlAdapter MakeSut() => new(new ElementsToMathMlAdapter());

    [Fact]
    public void GivenMathStringWithMiTagReturnArrayWithSingleMathmlInterfaceOfNameMathAndChildMi()
    {
        var result = MakeSut().Convert(MathMlStrings.SingleMi);

        Assert.Single(result);
        AssertMatchesObject(E("math", "", [], [E("mi", "a")]), result[0]);
    }

    [Fact]
    public void GivenMathTagOutsideAnyOtherTagReturnArrayWithSingleMathmlInterfaceOfNameMathAndChildMi()
    {
        var result = MakeSut().Convert(MathMlStrings.SingleMiNoRoot);

        Assert.Single(result);
        AssertMatchesObject(E("math", "", [], [E("mi", "b")]), result[0]);
    }

    [Fact]
    public void GivenMathStringWithNestedTagsReturnContentInAThreeAndKeepValueOnEachChild()
    {
        var result = MakeSut().Convert(MathMlStrings.Mrow);

        Assert.Single(result);
        AssertMatchesObject(
            E("math", "", [], [E("mrow", "", [], [E("mn", "2"), E("mo", "+"), E("mn", "2")])]),
            result[0]
        );
    }

    [Fact]
    public void GivenMathStringWithMfencedWithThreeContentsWithSeparatorAttributeAddAttributesToChildrenRelatedWithNameMfenced()
    {
        var result = MakeSut().Convert(MathMlStrings.MfencedWithSeparatorAttribute);

        Assert.Single(result);
        AssertMatchesObject(
            E(
                "math",
                "",
                [],
                [
                    E(
                        "mfenced",
                        "",
                        new() { ["separators"] = ";;;" },
                        [E("mn", "3"), E("mn", "2"), E("mn", "1")]
                    ),
                ]
            ),
            result[0]
        );
    }

    [Fact]
    public void GivenMathStringWithMfencedWithSingleContentOpenAttrSettledAsAndVoidCloseTagAddAttributesToChildrenRelatedWithNameMfenced()
    {
        var result = MakeSut().Convert(MathMlStrings.MfencedWithBrokenAttributeCase1);

        Assert.Single(result);
        AssertMatchesObject(
            E("math", "", [], [E("mfenced", "", new() { ["open"] = "{" }, [E("mn", "3")])]),
            result[0]
        );
    }

    [Fact]
    public void GivenMathWithTwoBrokenMfencedAddAttributesToChildrenRelatedWithNameMfencedCase3()
    {
        var result = MakeSut().Convert(MathMlStrings.MfencedWithBrokenAttributeCase3);

        Assert.Single(result);
        AssertMatchesObject(
            E(
                "math",
                "",
                [],
                [
                    E("mfenced", "", new() { ["open"] = "{" }, [E("mn", "3")]),
                    E("mfenced", "", new() { ["open"] = "{" }, [E("mn", "5")]),
                ]
            ),
            result[0]
        );
    }

    [Fact]
    public void GivenMathWithTwoBrokenArgumentsIgnoreBrokenArgs()
    {
        var result = MakeSut().Convert(MathMlStrings.MfencedWithBrokenAttributeCase5);

        Assert.Single(result);
        AssertMatchesObject(
            E("math", "", [], [E("mfenced", "", [], [E("mn", "3")])]),
            result[0]
        );
    }

    [Fact]
    public void GivenMathStringWithMfencedWithSingleContentOpenAttrSettledAsAndCloseAttributeWithEqualsOnlyAddAttributesToChildrenRelatedWithNameMfenced()
    {
        var result = MakeSut().Convert(MathMlStrings.MfencedWithBrokenAttributeCase2);

        Assert.Single(result);
        AssertMatchesObject(
            E("math", "", [], [E("mfenced", "", new() { ["open"] = "{" }, [E("mn", "3")])]),
            result[0]
        );
    }

    [Fact]
    public void GivenMathWithTwoBrokenMfencedAddAttributesToChildrenRelatedWithNameMfencedCase4()
    {
        var result = MakeSut().Convert(MathMlStrings.MfencedWithBrokenAttributeCase4);

        Assert.Single(result);
        AssertMatchesObject(
            E(
                "math",
                "",
                [],
                [
                    E("mfenced", "", new() { ["open"] = "{" }, [E("mn", "3")]),
                    E("mfenced", "", new() { ["open"] = "{" }, [E("mn", "5")]),
                ]
            ),
            result[0]
        );
    }

    private static MathMlElement E(
        string name,
        string value = "",
        Dictionary<string, string>? attributes = null,
        List<MathMlElement>? children = null
    ) => new(name, value, children, attributes);

    // Jest's toMatchObject: name and value are equal, the expected attributes are a subset, the children match in order.
    private static void AssertMatchesObject(MathMlElement expected, MathMlElement actual)
    {
        Assert.Equal(expected.Name, actual.Name);
        Assert.Equal(expected.Value, actual.Value);
        foreach (var attribute in expected.Attributes)
        {
            Assert.Equal(attribute.Value, actual.Attributes[attribute.Key]);
        }

        Assert.Equal(expected.Children.Count, actual.Children.Count);
        for (var i = 0; i < expected.Children.Count; i++)
        {
            AssertMatchesObject(expected.Children[i], actual.Children[i]);
        }
    }
}
