// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

using System.Text.Json;

namespace Defuddle.Tests.SubstackPreloads;

/// <summary>Maps to <c>describe('SubstackExtractor preloads-json support')</c> in <c>tests/substack-preloads.test.ts</c>.</summary>
public sealed class SubstackExtractorPreloadsJsonSupportTests
{
    [Fact]
    public async Task ExtractsMetadataAndBodyHtmlFromScriptPreloadsJsonTopLevelPost()
    {
        var preload = JsonSerializer.Serialize(
            new
            {
                post = new
                {
                    title = "Preloads JSON Post",
                    subtitle = "Subtitle from preloads-json",
                    post_date = "2026-11-12T17:31:44.927Z",
                    canonical_url = "https://example.substack.com/p/preloads-json-post",
                    publishedBylines = new[] { new { name = "Alice Writer" } },
                    body_html = "<p>Hello from preloads-json body.</p>",
                },
            }
        );
        var html = $$"""
            <!doctype html>
            <html>
            <head>
            	<title>Fallback Title</title>
            	<meta property="og:description" content="Fallback og description" />
            </head>
            <body>
            	<script id="preloads-json" type="application/json">{{preload}}</script>
            	<script>window._preloads = JSON.parse(document.querySelector('script#preloads-json[type="application/json"]').textContent)</script>
            </body>
            </html>
            """;

        var result = await TestHelpers.DefuddleAsync(
            html,
            "https://example.substack.com/p/preloads-json-post"
        );

        Assert.Equal("substack", result.ExtractorType);
        Assert.Equal("Preloads JSON Post", result.Title);
        Assert.Equal("Subtitle from preloads-json", result.Description);
        Assert.Equal("2026-11-12T17:31:44.927Z", result.Published);
        Assert.Equal("Alice Writer", result.Author);
        Assert.Contains("Hello from preloads-json body.", result.Content);
    }

    [Fact]
    public async Task FallsBackToLegacyInlineWindowPreloadsJsonParseScript()
    {
        var payload = JsonSerializer.Serialize(
            new
            {
                feedData = new
                {
                    initialPost = new
                    {
                        post = new
                        {
                            title = "Legacy Preloads Post",
                            subtitle = "Legacy subtitle",
                            post_date = "2026-10-01T12:00:00.000Z",
                            publishedBylines = new[] { new { name = "Bob Legacy" } },
                            body_html = "<p>Hello from legacy preloads.</p>",
                        },
                    },
                },
            }
        );
        var html = $"""
            <!doctype html>
            <html>
            <body>
            	<script>window._preloads = JSON.parse({JsonSerializer.Serialize(payload)})</script>
            </body>
            </html>
            """;

        var result = await TestHelpers.DefuddleAsync(
            html,
            "https://example.substack.com/p/legacy-post"
        );

        Assert.Equal("substack", result.ExtractorType);
        Assert.Equal("Legacy Preloads Post", result.Title);
        Assert.Equal("Legacy subtitle", result.Description);
        Assert.Equal("2026-10-01T12:00:00.000Z", result.Published);
        Assert.Equal("Bob Legacy", result.Author);
        Assert.Contains("Hello from legacy preloads.", result.Content);
    }

    [Fact]
    public async Task IgnoresMalformedPreloadsJsonAndFallsBackToDomBodyMarkup()
    {
        const string html = """
            <!doctype html>
            <html>
            <head><title>DOM Fallback Title</title></head>
            <body>
            	<script id="preloads-json" type="application/json">{not valid json</script>
            	<div class="body markup"><p>Fallback DOM body content.</p></div>
            </body>
            </html>
            """;

        var result = await TestHelpers.DefuddleAsync(
            html,
            "https://example.substack.com/p/malformed"
        );

        Assert.Equal("substack", result.ExtractorType);
        Assert.Contains("Fallback DOM body content.", result.Content);
    }
}
