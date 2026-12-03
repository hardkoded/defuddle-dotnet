// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

using System.Net;
using System.Net.Http;
using AngleSharp.Html.Parser;

namespace Defuddle.Tests;

/// <summary>
/// Hostile input. A stack overflow ends the process and cannot be caught, so everything that parses page text has to bound
/// the depth of what it recurses over. These have no upstream test.
/// </summary>
public sealed class RobustnessTests
{
    private const int Depth = 20000;

    private static string Repeat(string text, int count) =>
        string.Concat(Enumerable.Repeat(text, count));

    private static readonly string s_deep =
        Repeat("<div>", Depth) + "deep" + Repeat("</div>", Depth);

    private static string Page(string body) =>
        $"<html><head><title>T</title></head><body><article><p>Some words here to read.</p>{body}</article></body></html>";

    [Theory]
    [InlineData("element")]
    [InlineData("template")]
    [InlineData("declarative shadow root")]
    public void ReturnsTheTextOfADocumentThatNestsTooDeeply(string kind)
    {
        var body = kind switch
        {
            "element" => s_deep,
            "template" => "<template>" + s_deep + "</template>",
            _ => "<div><template shadowrootmode=\"open\">" + s_deep + "</template></div>",
        };

        var result = DefuddleParser.ParseHtml(
            Page(body),
            new DefuddleOptions { Debug = true, SeparateMarkdown = true }
        );

        Assert.Contains("Some words here to read.", result.Content);
        Assert.Contains("deeper than", Assert.Single(result.Debug!.Errors!));
    }

    [Fact]
    public void DoesNotRecurseOverDeeplyNestedMathMlInAnAttribute()
    {
        var mathml = WebUtility.HtmlEncode(
            "<math>" + Repeat("<mrow>", Depth) + "<mi>x</mi>" + Repeat("</mrow>", Depth) + "</math>"
        );

        var result = DefuddleParser.ParseHtml(
            Page($"<p><span class=\"MathJax\" data-mathml=\"{mathml}\">x</span></p>")
        );

        Assert.Contains("Some words here to read.", result.Content);
    }

    [Fact]
    public void DoesNotRecurseOverDeeplyNestedHtmlInASubstackPreload()
    {
        var result = DefuddleParser.ParseHtml(
            "<html><head><title>T</title></head><body><script id=\"preloads-json\" type=\"application/json\">"
                + "{\"post\":{\"title\":\"A\",\"body_html\":\""
                + s_deep
                + "\"}}</script><script>window._preloads = 1</script></body></html>",
            new DefuddleOptions { Url = "https://example.substack.com/p/a" }
        );

        Assert.Equal("substack", result.ExtractorType);
        Assert.Contains("deep", result.Content);
    }

    [Fact]
    public void DoesNotRecurseOverChainedStreamingBoundaries()
    {
        var hidden = string.Concat(
            Enumerable
                .Range(0, 900)
                .Select(i =>
                    $"<div hidden id=\"S:{i}\"><div><template id=\"B:{i + 1}\"></template><!--/$--></div></div>"
                )
        );
        var swaps = string.Concat(
            Enumerable.Range(0, 900).Select(i => $"$RC(\"B:{i}\",\"S:{i}\");")
        );

        var result = DefuddleParser.ParseHtml(
            Page(
                hidden + "<template id=\"B:0\"></template><!--/$--><script>" + swaps + "</script>"
            ),
            new DefuddleOptions { Debug = true }
        );

        Assert.Contains("Some words here to read.", result.Content);
        Assert.Contains(result.Debug!.Errors!, error => error.Contains("streamed content"));
    }

    [Fact]
    public void CreateMarkdownContentKeepsTheHtmlItCannotConvert()
    {
        var markdown = MarkdownConverter.CreateMarkdownContent(s_deep);

        Assert.StartsWith("Partial conversion completed with errors", markdown);
        Assert.Contains("deep", markdown);
    }

    [Fact]
    public void ReadsALongSrcsetInLinearTime()
    {
        var html = Page(
            $"<p><img srcset=\"{Repeat("a,", 100000)}\" src=\"x.jpg\" alt=\"x\"><img srcset=\"b.jpg 600w, {new string('a', 200000)}\" alt=\"y\"></p>"
        );

        var result = DefuddleParser.ParseHtml(
            html,
            new DefuddleOptions { Url = "https://example.com/", Debug = true }
        );

        Assert.Null(result.Debug!.Errors);
        Assert.Contains("https://example.com/b.jpg", result.Content);
    }

    [Fact]
    public void KeepsALoneSurrogateInRebuiltMathMl()
    {
        var lone = ((char)0xD800).ToString();
        var document = new HtmlParser().ParseDocument(
            "<html><body><mjx-container><mjx-math><mjx-mi></mjx-mi></mjx-math></mjx-container></body></html>"
        );
        document.QuerySelector("mjx-mi")!.TextContent = lone;

        var math = DefuddleMathBase.ReconstructMathMLFromMjx(
            document.QuerySelector("mjx-math")!,
            document
        );

        Assert.Contains(lone, math!.Mathml);
    }

    [Theory]
    [InlineData("http://[")]
    [InlineData("https://")]
    [InlineData("::::")]
    [InlineData("not a url")]
    [InlineData("https://www.youtube.com:99999/watch?v=%zz")]
    [InlineData("https://www.reddit.com/r/%zz/comments/%zz")]
    [InlineData("https://www.bilibili.com/video/BV1x?p=%zz")]
    [InlineData("https://x.com/a/status/1")]
    public async Task ParsesAPageWhateverItsUrlIs(string url)
    {
        using var client = new HttpClient(new NotFoundHandler());

        var result = await DefuddleParser.ParseHtmlAsync(
            Page("<p><a href=\"http://[\">x</a><img src=\"https://%zz:99999\" alt=\"y\"></p>"),
            new DefuddleOptions { Url = url, HttpClient = client }
        );

        Assert.NotNull(result.Content);
    }

    [Fact]
    public async Task ParseAsyncThrowsWhenAlreadyCanceled() =>
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            DefuddleParser.ParseHtmlAsync(Page(string.Empty), null, new CancellationToken(true))
        );

    private sealed class NotFoundHandler : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken
        ) => Task.FromResult(new HttpResponseMessage(HttpStatusCode.NotFound));
    }
}
