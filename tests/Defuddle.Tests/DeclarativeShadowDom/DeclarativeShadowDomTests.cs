// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

using AngleSharp.Dom;

namespace Defuddle.Tests.DeclarativeShadowDom;

public sealed class DeclarativeShadowDomTests
{
    private const string Url = "https://example.com/dsd";

    private const string Para =
        "<p>Lorem ipsum dolor sit amet consectetur adipiscing elit sed do eiusmod tempor incididunt ut labore et dolore magna aliqua ut enim ad minim veniam quis nostrud exercitation ullamco laboris.</p>";

    private static string Page(string inner) =>
        "<!DOCTYPE html><html><head><title>Declarative shadow DOM</title></head><body><article><h1>Declarative shadow DOM</h1>"
        + Para
        + "<div>"
        + inner
        + "</div>"
        + Para
        + Para
        + "</article></body></html>";

    private static Task<DefuddleResponse> ParseAsync(string inner) =>
        TestHelpers.DefuddleAsync(Page(inner), Url);

    [Theory]
    [InlineData("shadowrootmode")]
    [InlineData("shadowroot")]
    public async Task KeepsContentBehindATemplate(string attribute)
    {
        var result = await ParseAsync(
            $"<template {attribute}=\"open\"><p>Shadow body text worth keeping.</p></template>"
        );

        Assert.Contains("Shadow body text worth keeping.", result.Content);
        Assert.DoesNotMatch("(?i)<template\\b", result.Content);
    }

    [Theory]
    [InlineData("shadowrootmode")]
    [InlineData("shadowroot")]
    public async Task DoesNotHoistAnInvalidMode(string attribute)
    {
        var result = await ParseAsync(
            $"<template {attribute}=\"bogus\"><p>Inert shadow text must stay hidden.</p></template>"
        );

        Assert.DoesNotContain("Inert shadow text must stay hidden.", result.Content);
        Assert.DoesNotMatch("(?i)<template\\b", result.Content);
    }

    [Fact]
    public async Task KeepsContentBehindANestedDeclarativeShadowRoot()
    {
        var result = await ParseAsync(
            "<template shadowrootmode=\"open\"><div><template shadowrootmode=\"open\"><p>Nested shadow text worth keeping.</p></template></div></template>"
        );

        Assert.Contains("Nested shadow text worth keeping.", result.Content);
        Assert.DoesNotMatch("(?i)<template\\b", result.Content);
    }

    [Fact]
    public async Task StillSanitizesAPayloadInsideADeclarativeShadowRoot()
    {
        var result = await ParseAsync(
            "<template shadowrootmode=\"open\"><p>Shadow body text worth keeping.</p><img src=\"x\" onerror=\"alert(1)\"><script>alert(2)</script><a href=\"javascript:alert(3)\">z</a></template>"
        );

        Assert.Contains("Shadow body text worth keeping.", result.Content);
        Assert.DoesNotMatch("(?i)\\son[a-z]+\\s*=", result.Content);
        Assert.DoesNotMatch("(?i)<script\\b", result.Content);
        Assert.DoesNotContain("javascript:", result.Content);
    }

    [Fact]
    public async Task KeepsPositionalMappingWhenDeclarativeAndImperativeRootsCoexist()
    {
        var document = TestHelpers.ParseDocument(
            Page(
                "<template shadowrootmode=\"open\"><p>Declarative shadow one.</p><p>Declarative shadow two.</p></template>"
                    + "<div id=\"imperative-shadow-host\"></div>"
            )
        );
        var host = document.QuerySelector("#imperative-shadow-host")!;
        host.AttachShadow(ShadowRootMode.Open).InnerHtml = "<p>Imperative shadow text.</p>";

        var result = await TestHelpers.DefuddleAsync(document, Url);

        Assert.Contains("Declarative shadow one.", result.Content);
        Assert.Contains("Declarative shadow two.", result.Content);
        Assert.Contains("Imperative shadow text.", result.Content);
    }
}
