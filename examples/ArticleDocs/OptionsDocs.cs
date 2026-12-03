// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

using Defuddle;

internal static class OptionsDocs
{
    public static void IncludeReplyOption(string html)
    {
        #region include-replies
        var result = DefuddleParser.ParseHtml(
            html,
            new DefuddleOptions
            {
                Url = "https://news.ycombinator.com/item?id=1",
                IncludeReplies = IncludeReplies.None,
            }
        );
        #endregion
    }

    public static async Task HttpClientOption(string html, CancellationToken cancellationToken)
    {
        #region http-client
        using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(10) };

        var result = await DefuddleParser.ParseHtmlAsync(
            html,
            new DefuddleOptions
            {
                Url = "https://www.youtube.com/watch?v=dQw4w9WgXcQ",
                Language = "en",
                HttpClient = http,
            },
            cancellationToken
        );
        #endregion
    }

    public static async Task UseAsyncOption(string html)
    {
        #region use-async
        // No extractor requests: only the HTML you pass is read.
        var result = await DefuddleParser.ParseHtmlAsync(
            html,
            new DefuddleOptions { Url = "https://x.com/example/status/1", UseAsync = false }
        );
        #endregion
    }
}
