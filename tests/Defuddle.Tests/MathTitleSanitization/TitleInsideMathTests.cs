// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

namespace Defuddle.Tests.MathTitleSanitization;

/// <summary>
/// Maps to <c>describe('Title inside math (%s)')</c> in <c>tests/math-title-sanitization.test.ts</c> (GHSA-w8hh-2cpq-9whp).
/// </summary>
public sealed class TitleInsideMathTests
{
    private const string Url = "https://example.com/math";

    private const string Para =
        "<p>This paper studies a simple model and explains the derivation in detail, step by step, with worked examples.</p>";

    private static string MakeArticle(string math) =>
        $"""
            <!DOCTYPE html><html><head><title>Math title</title></head><body><article>
            <h1>Math title</h1>{Para}{Para}
            <p>Value {math} here.</p>
            {Para}{Para}
            </article></body></html>
            """;

    [Theory]
    [InlineData("<math><mi>x</mi><title>&lt;img src=x onerror=alert(1)&gt;</title></math>")]
    [InlineData(
        "<math><mrow><title>&lt;img src=x onerror=alert(1)&gt;</title><mi>y</mi></mrow></math>"
    )]
    public async Task RemovesATitle(string math)
    {
        var result = await TestHelpers.DefuddleAsync(
            MakeArticle(math),
            Url,
            new DefuddleOptions { UseAsync = false }
        );
        var reparsed = TestHelpers.ParseDocument($"<body>{result.Content}</body>");

        Assert.Empty(reparsed.QuerySelectorAll("[onerror]"));
        Assert.Null(reparsed.QuerySelector("math title"));
        Assert.Contains("Value", result.Content);
    }
}
