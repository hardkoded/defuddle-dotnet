// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

using System.Text.Json;

namespace Defuddle.Tests.SvgSanitization;

public sealed class SvgSanitizationTests
{
    private const string Para =
        "<p>Lorem ipsum dolor sit amet consectetur adipiscing elit sed do eiusmod tempor incididunt ut labore et dolore magna aliqua ut enim ad minim veniam quis nostrud exercitation ullamco laboris.</p>";

    public static TheoryData<string, string> SmilPayloads() =>
        new()
        {
            {
                "animate href",
                "<svg><a><animate attributeName=\"href\" values=\"javascript:alert(1)\" dur=\"1s\" fill=\"freeze\">x</animate><text>click</text></a></svg>"
            },
            {
                "animate xlink:href",
                "<svg><a><animate attributeName=\"xlink:href\" values=\"javascript:alert(1)\" dur=\"1s\" fill=\"freeze\">x</animate><text>click</text></a></svg>"
            },
            {
                "set href",
                "<svg><a><set attributeName=\"href\" to=\"javascript:alert(1)\">x</set><text>click</text></a></svg>"
            },
            {
                "animateTransform",
                "<svg><a><animateTransform attributeName=\"transform\" values=\"javascript:alert(1)\" dur=\"1s\">x</animateTransform><text>click</text></a></svg>"
            },
            {
                "animateMotion",
                "<svg><a><animateMotion values=\"javascript:alert(1)\" dur=\"1s\">x</animateMotion><text>click</text></a></svg>"
            },
        };

    [Fact]
    public async Task StripsStyleInsideSvgToPreventCssBasedExternalFetches()
    {
        const string Html = """
            <!DOCTYPE html>
            <html>
            <head><title>SVG style leak</title></head>
            <body>
            <article>
            <h1>SVG style leak</h1>
            <p>Lorem ipsum dolor sit amet consectetur adipiscing elit sed do eiusmod tempor incididunt ut labore et dolore magna aliqua ut enim ad minim veniam quis nostrud exercitation ullamco laboris nisi ut aliquip ex ea commodo consequat.</p>
            <svg viewBox="0 0 200 200" width="200" height="200">
            <style>@import url("http://attacker.example/leak.css"); .x { fill: url("http://attacker.example/img.png"); }</style>
            <circle class="x" cx="100" cy="100" r="80"/>
            </svg>
            <p>More content paragraph two that helps ensure the article scoring picks the right element so the SVG is preserved within the chosen content element for inspection here.</p>
            <p>Third paragraph just adding more content to make this look like a real article worth extracting from the page properly without removal.</p>
            </article>
            </body>
            </html>
            """;

        var result = await TestHelpers.DefuddleAsync(Html, "https://example.com/svg-style");

        Assert.DoesNotContain("@import", result.Content);
        Assert.DoesNotContain("attacker.example", result.Content);
        Assert.DoesNotMatch("(?i)<style\\b", result.Content);
    }

    [Theory]
    [MemberData(nameof(SmilPayloads))]
    public async Task StripsSmilAnimationFromArticleContent(string name, string payload)
    {
        var html =
            "<!DOCTYPE html><html><head><title>SMIL</title></head><body><article><h1>SMIL</h1>"
            + Para
            + payload
            + Para
            + "</article></body></html>";

        var result = await TestHelpers.DefuddleAsync(html, "https://example.com/smil");

        Assert.True(
            !result.Content.Contains("javascript:", StringComparison.OrdinalIgnoreCase),
            name
        );
        Assert.DoesNotMatch("(?i)<animate|<set\\b", result.Content);
    }

    [Theory]
    [MemberData(nameof(SmilPayloads))]
    public async Task StripsSmilAnimationFromSchemaOrgTextFallback(string name, string payload)
    {
        var schema = JsonSerializer.Serialize(
            new Dictionary<string, string>
            {
                ["@context"] = "https://schema.org",
                ["@type"] = "Article",
                ["headline"] = "SMIL",
                ["articleBody"] =
                    payload + " one two three four five six seven eight nine ten eleven twelve",
            }
        );
        var html =
            "<!DOCTYPE html><html><head><title>SMIL</title><script type=\"application/ld+json\">"
            + schema
            + "</script></head><body><main><p>hi</p></main></body></html>";

        var result = await TestHelpers.DefuddleAsync(html, "https://example.com/smil-schema");

        Assert.True(
            !result.Content.Contains("javascript:", StringComparison.OrdinalIgnoreCase),
            name
        );
        Assert.DoesNotMatch("(?i)<animate|<set\\b", result.Content);
    }
}
