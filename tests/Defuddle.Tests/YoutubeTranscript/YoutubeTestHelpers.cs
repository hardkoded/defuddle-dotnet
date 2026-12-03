// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

using AngleSharp.Html.Parser;

namespace Defuddle.Tests.YoutubeTranscript;

internal static class YoutubeTestHelpers
{
    public static YoutubeExtractor CreateExtractor(
        string html = "<html><body></body></html>",
        string url = "https://www.youtube.com/watch?v=test123",
        ExtractorOptions? options = null
    ) => new(new HtmlParser().ParseDocument(html), url, null, options);
}
