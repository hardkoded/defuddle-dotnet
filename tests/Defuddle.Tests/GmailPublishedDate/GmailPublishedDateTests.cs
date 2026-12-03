// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

using Xunit;

namespace Defuddle.Tests.GmailPublishedDate;

/// <summary>
/// Maps to <c>describe('Gmail published date')</c> in <c>tests/gmail-published-date.test.ts</c>. The time zone case is not ported:
/// .NET cannot change the local time zone of a running process safely.
/// </summary>
public sealed class GmailPublishedDateTests
{
    private const string GmailUrl = "https://mail.google.com/mail/u/0/#inbox/thread-f:1";

    [Fact]
    public void Pads_single_digit_months_and_days() =>
        Assert.Equal("2026-01-05", Published("Jan 5, 2026, 9:00 PM"));

    // Non-English Gmail UIs render titles this parser cannot read. An empty value is better than a wrong one.
    [Fact]
    public void Is_empty_when_the_locale_formatted_title_cannot_be_parsed() =>
        Assert.Equal(string.Empty, Published("2026年5月13日 23:02"));

    private static string Published(string dateTitle)
    {
        var html = $"""
            <html>
            <head><title>Kickoff - jane@example.com - Gmail</title></head>
            <body>
            <div role="main">
            	<h2 class="hP">Kickoff</h2>
            	<div class="adn ads">
            		<div class="gE">
            			<span email="alex@example.com" name="Alex Rivera" class="gD"><span>Alex Rivera</span></span>
            			<span class="g3" title="{dateTitle}"><span>{dateTitle}</span></span>
            		</div>
            		<div class="ii gt"><div class="a3s aiL"><div>Morning.</div></div></div>
            	</div>
            </div>
            </body>
            </html>
            """;
        return DefuddleParser.ParseHtml(html, new DefuddleOptions { Url = GmailUrl }).Published
            ?? string.Empty;
    }
}
