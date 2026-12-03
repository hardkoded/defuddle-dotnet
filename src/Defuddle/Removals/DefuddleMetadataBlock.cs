// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

using System.Text.RegularExpressions;
using AngleSharp.Dom;

namespace Defuddle;

/// <summary>Maps to <c>defuddle/src/removals/metadata-block.ts</c>.</summary>
internal static class DefuddleMetadataBlock
{
    private const string Month =
        "(?:Jan(?:uary)?|Feb(?:ruary)?|Mar(?:ch)?|Apr(?:il)?|May|Jun(?:e)?|Jul(?:y)?|Aug(?:ust)?|Sep(?:t(?:ember)?)?|Oct(?:ober)?|Nov(?:ember)?|Dec(?:ember)?)";

    // Matches dates: "March 24, 2026", "24 March 2026", or "2026-04-07"
    private static readonly Regex s_date = new(
        @"\b(?:"
            + Month
            + @"\s+\d{1,2}[\s,]+\d{4}|\d{1,2}(?:st|nd|rd|th)?\s+"
            + Month
            + @"\s+\d{4}|\d{4}[-/]\d{1,2}[-/]\d{1,2})\b",
        RegexOptions.IgnoreCase | RegexOptions.ECMAScript,
        TimeSpan.FromSeconds(2)
    );

    /// <summary>
    /// Removes a date-containing block that is a direct sibling of the h1. Only called when metadata extraction already
    /// confirmed the sibling is a byline, to avoid removing legitimate content. Maps to <c>removeMetadataBlock</c>.
    /// </summary>
    public static void RemoveMetadataBlock(IElement mainContent)
    {
        var contentH1 = mainContent.QuerySelector("h1");
        if (contentH1 == null)
        {
            return;
        }

        var sibling = contentH1.NextElementSibling;
        for (var i = 0; i < 3 && sibling != null; i++)
        {
            var next = sibling.NextElementSibling;
            var text = sibling.TextContent.TrimJs();
            // Short element adjacent to h1 containing a date: it's a metadata block
            if (text.Length > 0 && text.Length < 300)
            {
                var hasDate =
                    s_date.IsMatch(text)
                    || sibling
                        .QuerySelectorAll("p, time")
                        .Any(el => s_date.IsMatch(el.TextContent.TrimJs()));
                if (hasDate)
                {
                    sibling.Remove();
                    break;
                }
            }

            sibling = next;
        }
    }
}
