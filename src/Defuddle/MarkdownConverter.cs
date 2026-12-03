// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

namespace Defuddle;

/// <summary>Converts HTML to Markdown. Maps to <c>createMarkdownContent</c> in <c>markdown.ts</c>.</summary>
public static class MarkdownConverter
{
    /// <summary>Converts the HTML of extracted content to Markdown.</summary>
    /// <param name="html">The HTML to convert.</param>
    /// <param name="url">URL of the page. Not used by the conversion, as upstream.</param>
    public static string CreateMarkdownContent(string html, string url = "")
    {
        if (html == null)
        {
            throw new ArgumentNullException(nameof(html));
        }

        return DefuddleMarkdown.CreateMarkdownContent(html);
    }

    // Maps to toMarkdown.
    internal static void ToMarkdown(DefuddleResponse result, DefuddleOptions options, string url)
    {
        if (options.Markdown)
        {
            result.Content = CreateMarkdownContent(result.Content, url);
        }
        else if (options.SeparateMarkdown)
        {
            result.ContentMarkdown = CreateMarkdownContent(result.Content, url);
        }
    }
}
