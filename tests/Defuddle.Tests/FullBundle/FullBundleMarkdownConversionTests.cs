// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

namespace Defuddle.Tests.FullBundle;

/// <summary>
/// Maps to <c>describe('Full bundle markdown conversion')</c> in <c>tests/full-bundle.test.ts</c>. The port has one package;
/// <see cref="DefuddleParser.ParseHtml"/> is its synchronous parse that applies the Markdown options.
/// </summary>
public sealed class FullBundleMarkdownConversionTests
{
    private const string SimpleHtml = """
        <!DOCTYPE html>
        <html>
        <head><title>Test Page</title></head>
        <body>
        	<article>
        		<h1>Test Article</h1>
        		<p>This is a <strong>test</strong> paragraph with some content.</p>
        		<p>Another paragraph here.</p>
        	</article>
        </body>
        </html>
        """;

    [Fact]
    public void MarkdownTrueConvertsContentToMarkdown()
    {
        var result = DefuddleParser.ParseHtml(SimpleHtml, new DefuddleOptions { Markdown = true });

        // Content should be markdown (no HTML tags)
        Assert.DoesNotContain("<p>", result.Content);
        Assert.DoesNotContain("<strong>", result.Content);
        Assert.Contains("**test**", result.Content);
    }

    [Fact]
    public void SeparateMarkdownTruePopulatesContentMarkdownWhileKeepingContentAsHtml()
    {
        var result = DefuddleParser.ParseHtml(
            SimpleHtml,
            new DefuddleOptions { SeparateMarkdown = true }
        );

        Assert.Contains("<p>", result.Content);
        Assert.Contains("<strong>", result.Content);
        Assert.NotNull(result.ContentMarkdown);
        Assert.DoesNotContain("<p>", result.ContentMarkdown);
        Assert.Contains("**test**", result.ContentMarkdown);
    }

    [Fact]
    public void WithoutMarkdownOptionsNoMarkdownConversionHappens()
    {
        var result = DefuddleParser.ParseHtml(SimpleHtml);

        Assert.Contains("<p>", result.Content);
        Assert.Contains("<strong>", result.Content);
        Assert.Null(result.ContentMarkdown);
    }
}
