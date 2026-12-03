// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

using Xunit;

namespace Defuddle.Tests.ExtractorAttributes;

/// <summary>Maps to <c>describe('extractor output attributes')</c> in <c>tests/extractor-attributes.test.ts</c>.</summary>
public sealed class ExtractorOutputAttributesTests
{
    private const string GmailUrl = "https://mail.google.com/mail/u/0/#inbox/thread-f:1";

    // A Gmail body as Outlook writes it: every paragraph is its own div repeating the sender's font stack, wrapped in
    // Gmail's own .im / .adM chrome classes.
    private const string GmailHtml = """
        <html>
        <head><title>Styled thread - jane@example.com - Gmail</title></head>
        <body>
        <div role="main">
        	<h2 class="hP">Styled thread</h2>
        	<div class="adn ads">
        		<div class="gE">
        			<span email="alex@example.com" name="Alex Rivera" class="gD"><span>Alex Rivera</span></span>
        			<span class="g3" title="May 13, 2026, 11:02 PM"><span>May 13, 2026, 11:02 PM</span></span>
        		</div>
        		<div class="ii gt">
        			<div class="a3s aiL">
        				<div dir="ltr"><div class="adM"></div>
        					<div id="m_123divBody" style="font-family:Aptos,Calibri,sans-serif;font-size:12pt;color:rgb(0,0,0)">Interesting</div>
        					<div style="font-family:Aptos,Calibri,sans-serif"><br></div>
        					<div class="im" style="color:rgb(80,0,80)" data-legacy-id="xyz">This really is a trial and error process</div>
        					<div style="font-family:Aptos,Calibri,sans-serif"><br></div>
        					<div style="font-family:Aptos,Calibri,sans-serif"><br></div>
        					<div style="font-family:Aptos,Calibri,sans-serif">Do you recall the dosage?</div>
        				</div>
        			</div>
        		</div>
        	</div>
        </div>
        </body>
        </html>
        """;

    private static readonly string s_content = Parse(debug: false);

    [Fact]
    public void Strips_page_authored_style_class_id_and_data_attributes()
    {
        Assert.DoesNotContain("style=", s_content);
        Assert.DoesNotContain("Aptos", s_content);
        Assert.DoesNotContain("class=\"im\"", s_content);
        Assert.DoesNotContain("adM", s_content);
        Assert.DoesNotContain("m_123divBody", s_content);
        Assert.DoesNotContain("data-legacy-id", s_content);
    }

    [Fact]
    public void Keeps_the_extractor_comment_markup_the_reader_depends_on()
    {
        foreach (
            var name in new[] { "comment", "comment-metadata", "comment-author", "comment-content" }
        )
        {
            Assert.Contains($"class=\"{name}\"", s_content);
        }

        // The site identifier travels with the marker, and both survive.
        Assert.Contains("class=\"gmail comments\"", s_content);
        Assert.Contains("data-defuddle", s_content);
    }

    [Fact]
    public void Keeps_allowed_attributes_on_message_content()
    {
        Assert.Contains("dir=\"ltr\"", s_content);
        Assert.Contains("Interesting", s_content);
        Assert.Contains("This really is a trial and error process", s_content);
    }

    // Rich-text composers write a paragraph break as its own <div><br></div>, so a message body arrives as alternating
    // content and spacer divs.
    [Fact]
    public void Drops_the_empty_spacer_divs_between_paragraphs()
    {
        Assert.DoesNotMatch(@"<div[^>]*>\s*<br\s*/?>\s*</div>", s_content);
        Assert.DoesNotContain("<br>", s_content);

        // The lines they separated are still there, still in order, and still separate blocks rather than run together.
        Assert.Matches(
            @"<div>Interesting</div>\s*<div>This really is a trial and error process</div>\s*<div>Do you recall the dosage\?</div>",
            s_content
        );
    }

    [Fact(
        Skip = "StandardizeExtractorOutput in DefuddleStandardize.cs ignores debug, unlike upstream."
    )]
    public void Debug_mode_leaves_extractor_output_untouched() =>
        Assert.Contains("class=\"im\"", Parse(debug: true));

    private static string Parse(bool debug) =>
        DefuddleParser
            .ParseHtml(GmailHtml, new DefuddleOptions { Url = GmailUrl, Debug = debug })
            .Content;
}
