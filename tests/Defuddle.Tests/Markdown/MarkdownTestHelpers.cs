// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

namespace Defuddle.Tests.Markdown;

/// <summary><c>Defuddle(parseDocument(html, url), url, { separateMarkdown: true })</c>.</summary>
internal static class MarkdownTestHelpers
{
    public static async Task<DefuddleResponse> ParseAsync(string html, string url)
    {
        using var client = TestHelpers.OfflineClient();
        return await new DefuddleParser(
            TestHelpers.ParseDocument(html),
            new DefuddleOptions
            {
                Url = url,
                SeparateMarkdown = true,
                HttpClient = client,
            }
        ).ParseAsync();
    }
}
