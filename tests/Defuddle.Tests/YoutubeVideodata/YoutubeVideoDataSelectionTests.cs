// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

using AngleSharp.Html.Parser;

namespace Defuddle.Tests.YoutubeVideodata;

// "YouTube videoData selection". Regression test for #211 / #293.
public sealed class YoutubeVideoDataSelectionTests
{
    private const string Url = "https://www.youtube.com/watch?v=abcdEFGH123";

    private const string CommentObject =
        """{"@context":"https://schema.org","@type":"VideoObject","@id":"https://www.youtube.com/watch?v=abcdEFGH123","name":"Comment-derived title","thumbnailUrl":"https://i.ytimg.com/vi/abcdEFGH123/maxresdefault.jpg","uploadDate":"2024-05-26T08:08:22-07:00","comment":[{"@type":"https://schema.org/Comment","text":"Nice video"}]}""";

    private const string MainObject =
        """{"@context":"https://schema.org","@type":"VideoObject","@id":"https://www.youtube.com/watch?v=abcdEFGH123","name":"Real video title","description":"The real description that should appear in the content.","duration":"PT2354S","embedUrl":"https://www.youtube.com/embed/abcdEFGH123","uploadDate":"2024-06-02T01:01:18-07:00","author":"Channel Author"}""";

    private static YoutubeExtractor CreateExtractor(params string[] objects)
    {
        var scripts = string.Concat(
            objects.Select(o => $"<script type=\"application/ld+json\">{o}</script>")
        );
        var document = new HtmlParser().ParseDocument($"<html><body>{scripts}</body></html>");
        return new YoutubeExtractor(document, Url, null, null);
    }

    [Fact]
    public void Prefers_the_VideoObject_with_a_description_over_a_comment_derived_one()
    {
        var videoData = CreateExtractor(CommentObject, MainObject).GetVideoData();

        Assert.Equal(
            "The real description that should appear in the content.",
            (string?)videoData["description"]
        );
        Assert.Equal("Real video title", (string?)videoData["name"]);
    }

    [Fact]
    public void Falls_back_to_the_comment_derived_VideoObject_when_none_has_a_description()
    {
        var videoData = CreateExtractor(CommentObject).GetVideoData();

        Assert.Equal("Comment-derived title", (string?)videoData["name"]);
        Assert.Null(videoData["description"]);
    }
}
