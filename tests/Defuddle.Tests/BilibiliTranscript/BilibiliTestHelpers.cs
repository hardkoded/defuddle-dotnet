// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

using AngleSharp.Html.Parser;

namespace Defuddle.Tests.BilibiliTranscript;

internal static class BilibiliTestHelpers
{
    public const string DefaultUrl = "https://www.bilibili.com/video/BV1nNkFBMEDS";

    public static BilibiliExtractor CreateExtractor(
        string url = DefaultUrl,
        ExtractorOptions? options = null
    ) => new(new HtmlParser().ParseDocument("<html><body></body></html>"), url, null, options);
}
