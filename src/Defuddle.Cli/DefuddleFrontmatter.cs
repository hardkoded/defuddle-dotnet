// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

using System.Globalization;

namespace Defuddle.Cli;

/// <summary>Maps to `frontmatter.ts`.</summary>
internal static class DefuddleFrontmatter
{
    private const int MaxDescriptionWords = 300;

    /// <summary>
    /// Builds a YAML frontmatter block from extracted metadata. `source:` is only emitted when a source URL is given (file
    /// and standard input have none). Maps to `buildFrontmatter`.
    /// </summary>
    public static string BuildFrontmatter(DefuddleResponse result, string? sourceUrl = null)
    {
        var lines = new List<string> { "---" };

        if (!string.IsNullOrEmpty(result.Title))
        {
            lines.Add("title: \"" + Escape(result.Title) + "\"");
        }

        if (!string.IsNullOrEmpty(result.Author))
        {
            lines.Add("author: \"" + Escape(result.Author) + "\"");
        }

        if (!string.IsNullOrEmpty(result.Site))
        {
            lines.Add("site: \"" + Escape(result.Site) + "\"");
        }

        if (!string.IsNullOrEmpty(result.Published))
        {
            lines.Add("published: " + result.Published);
        }

        if (!string.IsNullOrEmpty(sourceUrl))
        {
            lines.Add("source: \"" + sourceUrl + "\"");
        }

        if (!string.IsNullOrEmpty(result.Domain))
        {
            lines.Add("domain: \"" + result.Domain + "\"");
        }

        if (!string.IsNullOrEmpty(result.Language))
        {
            lines.Add("language: \"" + result.Language + "\"");
        }

        if (!string.IsNullOrEmpty(result.Description))
        {
            var description =
                ContentScorer.CountWords(result.Description) > MaxDescriptionWords
                    ? TruncateWords(result.Description, MaxDescriptionWords)
                    : result.Description;
            lines.Add("description: \"" + Escape(description) + "\"");
        }

        if (result.WordCount != 0)
        {
            lines.Add("word_count: " + result.WordCount.ToString(CultureInfo.InvariantCulture));
        }

        lines.Add("---");
        return string.Join("\n", lines) + "\n\n";
    }

    // Escapes a string for use as a YAML double-quoted value.
    private static string Escape(string value) => value.Replace("\"", "\\\"").Replace('\n', ' ');

    // Counts words, treating each CJK character as one word (mirrors CountWords), and truncates the text once maxWords is
    // exceeded.
    private static string TruncateWords(string text, int maxWords)
    {
        var words = 0;
        var inWord = false;

        for (var i = 0; i < text.Length; i++)
        {
            int code = text[i];
            if (IsCjk(code))
            {
                words++;
                inWord = false;
            }
            else if (code <= 32)
            {
                inWord = false;
            }
            else if (!inWord)
            {
                words++;
                inWord = true;
            }

            if (words > maxWords)
            {
                return text[..i].TrimEndJs() + "…";
            }
        }

        return text;
    }

    private static bool IsCjk(int code) =>
        code
            is (>= 0x3040 and <= 0x30ff)
                or (>= 0x3400 and <= 0x4dbf)
                or (>= 0x4e00 and <= 0x9fff)
                or (>= 0xf900 and <= 0xfaff)
                or (>= 0xac00 and <= 0xd7af);
}
