// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

using AngleSharp.Html.Parser;

namespace Defuddle.Tests.HeadingSerialization;

// Upstream runs this for linkedom and jsdom; the port has one DOM, AngleSharp.
public sealed class HeadingSerializationWithTests
{
    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    [InlineData(5)]
    [InlineData(6)]
    public void SerializesCleanedHTagsInLowercase(int level)
    {
        var html =
            $"<!doctype html><html><body><h{level} id=\"section\"><a href=\"#section\">#</a> Keep what matters</h{level}></body></html>";
        var doc = new HtmlParser().ParseDocument(html);

        var heading = DefuddleHeadings
            .HeadingRules[0]
            .Transform(doc.QuerySelector($"h{level}")!, doc);

        Assert.Equal($"<h{level}>Keep what matters</h{level}>", heading.OuterHtml);
    }
}
