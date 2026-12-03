// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

namespace Defuddle.Tests.FixtureComparison;

/// <summary>Maps to <c>tests/fixture-comparison.test.ts</c>.</summary>
public sealed class FixtureComparisonTests
{
    [Fact]
    public void FixtureComparisonsIgnoreAttributeOrderButRetainAttributesAndContent()
    {
        const string html = "<p id=\"a\" class=\"b\">Text</p>";
        var normalized = TestHelpers.NormalizeHtmlAttributes(html);

        Assert.Equal(
            normalized,
            TestHelpers.NormalizeHtmlAttributes("<p class=\"b\" id=\"a\">Text</p>")
        );
        foreach (
            var changed in new[]
            {
                "<p id=\"a\">Text</p>",
                "<p id=\"a\" class=\"c\">Text</p>",
                "<p id=\"a\" class=\"b\">Other</p>",
            }
        )
        {
            Assert.NotEqual(normalized, TestHelpers.NormalizeHtmlAttributes(changed));
        }
    }

    [Fact]
    public void MarkdownComparisonsNormalizeEmbeddedSvgWithoutParsingMarkdownAsHtml()
    {
        const string prefix = "```html\n<p id=\"a\" class=\"b\">Example</p>\n```\n\n";
        const string svg =
            "<svg viewBox=\"0 0 10 10\"><path stroke=\"red\" fill=\"none\"></path></svg>";
        const string reordered =
            "<svg viewBox=\"0 0 10 10\"><path fill=\"none\" stroke=\"red\"></path></svg>";
        var normalized = TestHelpers.NormalizeMarkdownHtml(prefix + svg);

        Assert.Equal(normalized, TestHelpers.NormalizeMarkdownHtml(prefix + reordered));
        Assert.Contains(prefix, normalized);
        Assert.NotEqual(
            TestHelpers.NormalizeMarkdownHtml(svg),
            TestHelpers.NormalizeMarkdownHtml(svg.Replace("red", "blue"))
        );
        foreach (var fence in new[] { "```", "````", "~~~" })
        {
            var code = $"{fence}html\n{svg}\n{fence}\n";
            Assert.Equal(code, TestHelpers.NormalizeMarkdownHtml(code));
            Assert.NotEqual(
                TestHelpers.NormalizeMarkdownHtml(code),
                TestHelpers.NormalizeMarkdownHtml(code.Replace(svg, reordered))
            );
        }
    }
}
