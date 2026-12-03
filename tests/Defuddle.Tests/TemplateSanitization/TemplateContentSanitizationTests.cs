// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

namespace Defuddle.Tests.TemplateSanitization;

public sealed class TemplateContentSanitizationTests
{
    private const string Para =
        "<p>Lorem ipsum dolor sit amet consectetur adipiscing elit sed do eiusmod tempor incididunt ut labore et dolore magna aliqua ut enim ad minim veniam quis nostrud exercitation ullamco laboris.</p>";

    public static TheoryData<string, string> Payloads() =>
        new()
        {
            {
                "event handler in an SVG-wrapped template",
                "<svg><template><img src=\"x\" onerror=\"alert(document.domain)\"></template></svg>"
            },
            { "script in a bare template", "<template><script>alert(1)</script></template>" },
            {
                "javascript: URL in a template",
                "<template><a href=\"javascript:alert(1)\">click</a></template>"
            },
            {
                "srcdoc iframe in a template",
                "<template><iframe srcdoc=\"&lt;script&gt;alert(1)&lt;/script&gt;\"></iframe></template>"
            },
            {
                "nested templates",
                "<template><template><img src=\"x\" onerror=\"alert(1)\"></template></template>"
            },
        };

    [Theory]
    [MemberData(nameof(Payloads))]
    public async Task Strips(string name, string payload)
    {
        var html =
            "<!DOCTYPE html><html><head><title>Template payload</title></head><body><article><h1>Template payload</h1>"
            + Para
            + "<p>before "
            + payload
            + " after</p>"
            + Para
            + Para
            + "</article></body></html>";

        var result = await TestHelpers.DefuddleAsync(html, "https://example.com/template");

        Assert.True(
            !System.Text.RegularExpressions.Regex.IsMatch(result.Content, "(?i)<template\\b"),
            name
        );
        Assert.DoesNotMatch("(?i)\\son[a-z]+\\s*=", result.Content);
        Assert.DoesNotMatch("(?i)<script\\b", result.Content);
        Assert.DoesNotContain("javascript:", result.Content);
        Assert.DoesNotContain("srcdoc", result.Content);
        Assert.Contains("before", result.Content);
        Assert.Contains("after", result.Content);
    }
}
