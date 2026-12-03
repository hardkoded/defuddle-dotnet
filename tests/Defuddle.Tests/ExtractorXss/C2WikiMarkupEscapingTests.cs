// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

using System.Reflection;

namespace Defuddle.Tests.ExtractorXss;

public sealed class C2WikiMarkupEscapingTests
{
    private static string Render(string text) =>
        (string)
            typeof(C2WikiExtractor)
                .GetMethod(
                    "RenderPage",
                    BindingFlags.Static | BindingFlags.Instance | BindingFlags.NonPublic
                )!
                .Invoke(null, [text, null])!;

    [Fact]
    public void WikiSourceCannotInjectAnElementWithAnEventHandler()
    {
        var html = Render("Some text <img src=x onerror=alert(1)> more text");

        ExtractorOutputXssSanitizationTests.AssertNoExecutableAttributes(html);
        Assert.DoesNotMatch("(?i)<img\\b", html);
        Assert.Contains("&lt;img", html);
    }

    [Fact]
    public void WikiSourceCannotInjectAScriptTag()
    {
        var html = Render("Intro <script>alert(1)</script> outro");

        Assert.DoesNotMatch("(?i)<script\\b", html);
        Assert.Contains("&lt;script&gt;", html);
    }

    [Fact]
    public void WikiSourceCannotInjectATemplateToSmuggleAHandler()
    {
        var html = Render(
            "Intro <svg><template><img src=x onerror=alert(1)></template></svg> outro"
        );

        ExtractorOutputXssSanitizationTests.AssertNoExecutableAttributes(html);
        Assert.DoesNotMatch("(?i)<template\\b", html);
    }

    [Fact]
    public void WikiMarkupStillRenders()
    {
        var html = Render("This is '''bold''' and ''italic'' text");

        Assert.Contains("<strong>bold</strong>", html);
        Assert.Contains("<em>italic</em>", html);
    }

    [Fact]
    public void ABareUrlStillBecomesALinkWithAmpersandRenderedOnce()
    {
        var html = Render("See http://example.com/p?a=1&b=2 for details");

        Assert.Contains(
            "<a href=\"http://example.com/p?a=1&amp;b=2\" rel=\"nofollow\" target=\"_blank\">http://example.com/p?a=1&amp;b=2</a>",
            html
        );
        Assert.DoesNotContain("&amp;amp;", html);
    }

    [Fact]
    public void AnEscapedDelimiterAfterAUrlIsNotSwallowedIntoTheHref()
    {
        var html = Render("See http://example.com/p<b>x</b>");

        Assert.Contains("href=\"http://example.com/p\"", html);
        Assert.DoesNotContain("&lt;b&gt;x&lt;/b&gt;\"", html);
    }
}
