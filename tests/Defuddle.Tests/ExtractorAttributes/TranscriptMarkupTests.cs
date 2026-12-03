// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

namespace Defuddle.Tests.ExtractorAttributes;

/// <summary>Maps to <c>describe('transcript markup')</c> in <c>tests/extractor-attributes.test.ts</c>.</summary>
public sealed class TranscriptMarkupTests
{
    private const string YoutubeUrl = "https://www.youtube.com/watch?v=test123";

    private const string YoutubeHtml = """
        <html>
        <head><title>Test video - YouTube</title></head>
        <body>
        <ytd-engagement-panel-section-list-renderer target-id="engagement-panel-searchable-transcript">
        	<div id="segments-container">
        		<ytd-transcript-segment-renderer>
        			<div class="segment-timestamp">0:00</div>
        			<div class="segment-text">Hello world.</div>
        		</ytd-transcript-segment-renderer>
        		<ytd-transcript-segment-renderer>
        			<div class="segment-timestamp">0:05</div>
        			<div class="segment-text">Second line.</div>
        		</ytd-transcript-segment-renderer>
        	</div>
        </ytd-engagement-panel-section-list-renderer>
        </body>
        </html>
        """;

    private static string Parse(string html, string url) =>
        new DefuddleParser(TestHelpers.ParseDocument(html), new DefuddleOptions { Url = url })
            .Parse()
            .Content;

    // obsidian-clipper's reader syncs the transcript to the player through these classes and data-timestamp.
    [Fact]
    public void KeepsTheTranscriptWrapperSegmentAndTimestampMarkup()
    {
        var content = Parse(YoutubeHtml, YoutubeUrl);

        Assert.Contains("class=\"youtube transcript\"", content);
        Assert.Contains("class=\"transcript-segment\"", content);
        Assert.Contains("<span class=\"timestamp\" data-timestamp=\"5\">0:05</span>", content);
    }

    [Fact]
    public void StillStripsPageAuthoredDataAttributes()
    {
        var content = Parse(
            ExtractorOutputAttributesTests.GmailHtml.Replace("data-legacy-id", "data-timestamp"),
            ExtractorOutputAttributesTests.GmailUrl
        );

        Assert.DoesNotContain("data-timestamp", content);
    }
}
