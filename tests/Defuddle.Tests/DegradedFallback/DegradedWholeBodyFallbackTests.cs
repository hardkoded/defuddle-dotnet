// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

using AngleSharp.Dom;

namespace Defuddle.Tests.DegradedFallback;

public sealed class DegradedWholeBodyFallbackTests
{
    private const string Url = "https://example.com/";

    private const string Para =
        "<p>This is a substantial paragraph of genuine article body text that a content "
        + "extractor should confidently identify as the main content of this page rather than "
        + "as surrounding navigation or boilerplate chrome.</p>";

    private static readonly string s_html = Page(8);

    private static string Page(int paragraphs) =>
        "<!doctype html><html><head><title>Test Article</title></head><body>"
        + "<nav><a href=\"/\">Home</a><a href=\"/a\">Alpha</a><a href=\"/b\">Beta</a><a href=\"/c\">Gamma</a></nav>"
        + "<div class=\"content-body\"><h1>Test Article</h1>"
        + string.Concat(Enumerable.Repeat(Para, paragraphs))
        + "</div><footer><p>Copyright 2026 Example Inc. All rights reserved. Privacy Policy. Terms of Service.</p></footer>"
        + "</body></html>";

    private static DefuddleParser Parser(
        string html,
        Action<string>? hook = null,
        DefuddleOptions? options = null,
        string url = Url
    )
    {
        options ??= new DefuddleOptions();
        options.Url = url;
        return new DefuddleParser(TestHelpers.ParseDocument(html), options) { StepHook = hook };
    }

    // Fails the given step, the first time only or every time.
    private static Action<string> Throw(string step, string message, bool once = false)
    {
        var thrown = false;
        return name =>
        {
            if (name == step && !(once && thrown))
            {
                thrown = true;
                throw new InvalidOperationException(message);
            }
        };
    }

    private static Action<string> ThrowOnce() =>
        Throw("standardizeContent", "simulated pipeline failure", true);

    private static Action<string> ThrowAlways() =>
        Throw("standardizeContent", "simulated pipeline failure");

    private const string PipelineError = "InvalidOperationException: simulated pipeline failure";

    [Fact]
    public async Task AThrowingFirstParseStillRetriesAndReturnsRealContent()
    {
        var result = await Parser(s_html, ThrowOnce()).ParseAsync();

        Assert.DoesNotContain("Copyright 2026", result.Content);
        Assert.DoesNotContain("Gamma", result.Content);
        Assert.Contains("substantial paragraph", result.Content);
    }

    [Fact]
    public async Task ControlWithoutAThrowOutputIsIdentical()
    {
        var clean = await Parser(s_html).ParseAsync();
        var retried = await Parser(s_html, ThrowOnce()).ParseAsync();

        Assert.Equal(clean.Content, retried.Content);
    }

    [Fact]
    public void KeepsSuccessfulContentWhenLaterAttemptsFail()
    {
        var html = Page(2);
        var clean = Parser(html).Parse();
        Assert.InRange(clean.WordCount, 50, 199);

        var calls = 0;
        var retried = Parser(html, name =>
            {
                if (name == "standardizeContent" && ++calls > 1)
                {
                    throw new InvalidOperationException("simulated retry failure");
                }
            })
            .Parse();

        Assert.True(calls > 1);
        Assert.Equal(clean.Content, retried.Content);
        Assert.DoesNotContain("Copyright 2026", retried.Content);
        Assert.DoesNotContain("Gamma", retried.Content);
    }

    [Fact]
    public void ReturnsTheWholeBodyOnlyWhenEveryParseFails()
    {
        var result = Parser(s_html, ThrowAlways()).Parse();

        Assert.Contains("substantial paragraph", result.Content);
        Assert.Contains("Copyright 2026", result.Content);
        Assert.Equal("Test Article", result.Title);
    }

    [Fact]
    public async Task ParseAsyncStillTriesAsyncExtractorsWhenEveryParseDegrades()
    {
        var asked = false;
        using var registration = TestHelpers.RegisterExtractor(
            "asked.degraded.test",
            () => new ExtractorResult(),
            onCanExtractAsync: () => asked = true
        );

        await Parser(s_html, ThrowAlways(), url: "https://asked.degraded.test/").ParseAsync();

        Assert.True(asked);
    }

    [Fact]
    public void DebugReportsErrorsCaughtByParseAttempts()
    {
        DefuddleResponse Parse(Action<string>? hook) =>
            Parser(s_html, hook, new DefuddleOptions { Debug = true }).Parse();

        Assert.Null(Parse(null).Debug?.Errors);

        var retried = Parse(ThrowOnce());
        Assert.Equal([PipelineError], retried.Debug?.Errors);
        Assert.NotEmpty(retried.Debug!.ContentSelector);

        var fallback = Parse(ThrowAlways());
        Assert.Equal([PipelineError], fallback.Debug?.Errors);
        Assert.Equal(string.Empty, fallback.Debug!.ContentSelector);
    }

    [Fact]
    public async Task ParseAsyncKeepsTheBodyFallbackOverAnEmptyAsyncResult()
    {
        using var registration = TestHelpers.RegisterExtractor("empty.degraded.test", () =>
            new ExtractorResult()
        );

        var result = await Parser(s_html, ThrowAlways(), url: "https://empty.degraded.test/")
            .ParseAsync();

        Assert.Contains("substantial paragraph", result.Content);
    }

    [Fact]
    public async Task ParseAsyncAcceptsAnAsyncResultWithContentButNoWords()
    {
        using var registration = TestHelpers.RegisterExtractor("image.degraded.test", () =>
            new ExtractorResult
            {
                ContentHtml = "<img src=\"https://example.com/photo.jpg\" alt=\"\">",
            }
        );

        var result = await Parser(s_html, ThrowAlways(), url: "https://image.degraded.test/")
            .ParseAsync();

        Assert.Contains("photo.jpg", result.Content);
        Assert.DoesNotContain("Copyright 2026", result.Content);
    }

    [Fact]
    public void ReturnsTheBodyFallbackWhenTheHiddenContentSearchThrows()
    {
        var html = s_html.Replace(
            "<div class=\"content-body\">",
            "<div hidden class=\"content-body\">"
        );

        var result = Parser(
                html,
                Throw("resolveStreamedContent", "simulated resolver failure"),
                new DefuddleOptions { Debug = true }
            )
            .Parse();

        Assert.Contains("Copyright 2026", result.Content);
        Assert.Equal(
            ["InvalidOperationException: simulated resolver failure"],
            result.Debug?.Errors
        );
    }

    [Fact]
    public void ReturnsTheBodyFallbackWhenTheSchemaOrgSearchThrows()
    {
        var body = string.Concat(Enumerable.Repeat("Schema article body text. ", 20));
        var html = s_html.Replace(
            "</head>",
            "<script type=\"application/ld+json\">{\"@type\":\"Article\",\"articleBody\":\""
                + body
                + "\"}</script></head>"
        );
        var throwAlways = ThrowAlways();
        var schema = Throw("findElementBySchemaText", "simulated schema failure");

        var result = Parser(
                html,
                name =>
                {
                    throwAlways(name);
                    schema(name);
                },
                new DefuddleOptions { Debug = true }
            )
            .Parse();

        Assert.Contains("Copyright 2026", result.Content);
        Assert.Contains(
            "InvalidOperationException: simulated schema failure",
            result.Debug!.Errors!
        );
    }

    [Fact]
    public async Task ReturnsTheBodyFallbackWhenPreprocessingThrows()
    {
        const string Preprocessing = "InvalidOperationException: simulated preprocessing failure";
        var preprocessing = Throw("normalizeAttributes", "simulated preprocessing failure");
        DefuddleParser Create(Action<string> hook) =>
            Parser(s_html, hook, new DefuddleOptions { Debug = true, UseAsync = false });

        var result = Create(preprocessing).Parse();
        Assert.Contains("Copyright 2026", result.Content);
        Assert.Equal([Preprocessing], result.Debug?.Errors);
        Assert.Equal("Test Article", result.Title);
        Assert.Equal("example.com", result.Domain);
        Assert.Equal(string.Empty, result.Description);
        Assert.Equal(string.Empty, result.Author);
        Assert.Equal("example.com", result.Site);
        Assert.Contains("Copyright 2026", (await Create(preprocessing).ParseAsync()).Content);

        var metadata = Throw("extractMetadata", "simulated metadata failure");
        var noMetadata = Create(name =>
            {
                preprocessing(name);
                metadata(name);
            })
            .Parse();
        Assert.Contains("Copyright 2026", noMetadata.Content);
        Assert.Equal("example.com", noMetadata.Domain);
        Assert.All(
            new[]
            {
                noMetadata.Title,
                noMetadata.Description,
                noMetadata.Favicon,
                noMetadata.Image,
                noMetadata.Language,
                noMetadata.Published,
                noMetadata.Author,
                noMetadata.Site,
            },
            value => Assert.Equal(string.Empty, value)
        );
        Assert.Null(noMetadata.SchemaOrgData);
        Assert.Equal(
            ["InvalidOperationException: simulated metadata failure", Preprocessing],
            noMetadata.Debug?.Errors
        );
    }

    [Fact]
    public async Task RemovesImagesFromTheWholeBodyFallbackWithoutTouchingTheLiveDocument()
    {
        var document = TestHelpers.ParseDocument(
            s_html.Replace("<h1>", "<img src=\"https://example.com/photo.jpg\" alt=\"Photo\"><h1>")
        );
        var parser = new DefuddleParser(
            document,
            new DefuddleOptions { Url = Url, RemoveImages = true }
        )
        {
            StepHook = ThrowAlways(),
        };

        var result = await parser.ParseAsync();

        Assert.Contains("substantial paragraph", result.Content);
        Assert.DoesNotContain("<img", result.Content);
        Assert.Single(document.QuerySelectorAll("img"));
    }
}
