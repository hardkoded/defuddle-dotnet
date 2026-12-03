// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

namespace Defuddle.Tests.InlineTightSpacing;

/// <summary>
/// Regression for #367: cleanupEmptyElements must not invent a space around sub/sup/code. Those sit tight against
/// neighbours.
/// </summary>
public sealed class TightInlineSpacing367Tests
{
    private static readonly string s_filler =
        "<p>"
        + string.Concat(
            Enumerable.Repeat(
                "Lorem ipsum dolor sit amet consectetur adipiscing elit sed do eiusmod tempor. ",
                30
            )
        )
        + "</p>";

    private static async Task<string> ExtractAsync(string body)
    {
        var html =
            $"<!doctype html><html><head><title>T</title></head><body><article>{body}{s_filler}</article></body></html>";
        using var client = TestHelpers.OfflineClient();
        var response = await new DefuddleParser(
            TestHelpers.ParseDocument(html),
            new DefuddleOptions { Url = "https://example.com/a", HttpClient = client }
        ).ParseAsync();
        return response.Content;
    }

    [Fact]
    public async Task DoesNotInsertSpacesAroundChemicalSubscripts()
    {
        var content = await ExtractAsync(
            "<p>For example, H<sub>2</sub>O is water and (CH<sub>3</sub>)<sub>3</sub>CH is isobutane.</p>"
        );

        Assert.Contains("H<sub>2</sub>O", content, StringComparison.Ordinal);
        Assert.Contains("(CH<sub>3</sub>)<sub>3</sub>CH", content, StringComparison.Ordinal);
        Assert.DoesNotContain("H <sub>2</sub> O", content, StringComparison.Ordinal);
    }

    [Fact]
    public async Task PreservesAnAuthoredSpaceBeforeAUnitAfterASuperscript()
    {
        var content = await ExtractAsync(
            "<p>The Boltzmann constant is 1.380649×10<sup>−23</sup> J⋅K<sup>−1</sup>.</p>"
        );

        Assert.Contains("10<sup>−23</sup> J", content, StringComparison.Ordinal);
        Assert.DoesNotContain("10 <sup>−23</sup>", content, StringComparison.Ordinal);
    }

    [Fact]
    public async Task DoesNotInsertSpacesAroundInlineCode()
    {
        var content = await ExtractAsync("<p>Use the foo<code>x</code>bar identifier.</p>");

        Assert.Contains("foo<code>x</code>bar", content, StringComparison.Ordinal);
        Assert.DoesNotContain("foo <code>x</code> bar", content, StringComparison.Ordinal);
    }

    [Fact]
    public async Task StillSeparatesAFootnoteMarkerFromFollowingProse()
    {
        var content = await ExtractAsync(
            "<p>A claim<sup id=\"fnref:1\"><a href=\"#fn:1\">1</a></sup>continues in the same sentence.</p>"
        );

        Assert.Matches(@"</sup>\s+continues", content);
        Assert.DoesNotContain("</sup>continues", content, StringComparison.Ordinal);
    }
}
