// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

namespace Defuddle.Tests.SelectorArbitraryValues;

public sealed class PartialSelectorsWithTailwindArbitraryValuesTests
{
    [Theory]
    [InlineData(
        "scroll-mt-[calc(var(--marketing-header-height)+var(--article-breadcrumb-height)+var(--spacing-4))]"
    )]
    [InlineData("md:scroll-mt-[var(--article-breadcrumb-height)]")]
    [InlineData("[&_.sidebar]:hidden")]
    [InlineData("[--breadcrumb-height:4rem] scroll-mt-[var(--breadcrumb-height)]")]
    public void PreservesContentStyledWithClassName(string className)
    {
        var document = TestHelpers.ParseDocument(
            "<html><body><h2>Section heading</h2></body></html>"
        );
        var heading = document.QuerySelector("h2")!;
        heading.SetAttribute("class", className);

        DefuddleSelectors.RemoveBySelector(document, false, true, null, false);

        Assert.Same(heading, document.QuerySelector("h2"));
    }

    [Theory]
    [InlineData("class=\"breadcrumb scroll-mt-[var(--breadcrumb-height)]\"")]
    [InlineData("class=\"scroll-mt-[var(--breadcrumb-height)] breadcrumb\"")]
    [InlineData("class=\"[&amp;_p]:mt-0\" data-testid=\"article-breadcrumb\"")]
    [InlineData("class=\"scroll-mt-[var(--spacing-4)]\" id=\"article-breadcrumb\"")]
    [InlineData("class=\"[&amp;_p]:breadcrumb\"")]
    public void StillRemovesNavigationMarkedWithAttributes(string attributes)
    {
        var document = TestHelpers.ParseDocument(
            $"<html><body><div {attributes}>Navigation trail</div></body></html>"
        );

        DefuddleSelectors.RemoveBySelector(document, false, true, null, false);

        Assert.Null(document.QuerySelector("div"));
    }
}
