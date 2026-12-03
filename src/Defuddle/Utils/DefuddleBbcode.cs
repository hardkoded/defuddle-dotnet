// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

using System.Text.RegularExpressions;

namespace Defuddle;

/// <summary>BBCode conversion of the content extractor. Maps to <c>defuddle/src/utils/bbcode.ts</c>.</summary>
internal static class DefuddleBbcode
{
    private static readonly TimeSpan s_timeout = TimeSpan.FromSeconds(2);

    private static Regex Re(string pattern) =>
        new(pattern, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, s_timeout);

    private static readonly Regex s_h1 = Re(@"\[h1\]([\s\S]*?)\[/h1\]");
    private static readonly Regex s_h2 = Re(@"\[h2\]([\s\S]*?)\[/h2\]");
    private static readonly Regex s_h3 = Re(@"\[h3\]([\s\S]*?)\[/h3\]");
    private static readonly Regex s_bold = Re(@"\[b\]([\s\S]*?)\[/b\]");
    private static readonly Regex s_italic = Re(@"\[i\]([\s\S]*?)\[/i\]");
    private static readonly Regex s_underline = Re(@"\[u\]([\s\S]*?)\[/u\]");
    private static readonly Regex s_strike = Re(@"\[s\]([\s\S]*?)\[/s\]");
    private static readonly Regex s_url = Re(@"\[url=[""']?([^""'\]]+)[""']?\]([\s\S]*?)\[/url\]");
    private static readonly Regex s_img = Re(@"\[img\]([\s\S]*?)\[/img\]");
    private static readonly Regex s_previewYoutube = Re(
        @"\[previewyoutube=[""']?([^;'""]+)[^""'\]]*[""']?\]\[/previewyoutube\]"
    );
    private static readonly Regex s_list = Re(@"\[list\]([\s\S]*?)\[/list\]");
    private static readonly Regex s_listItem = Re(@"\[\*\]([\s\S]*?)(?=\[\*\]|\[/list\]|\z)");
    private static readonly Regex s_olist = Re(@"\[olist\]([\s\S]*?)\[/olist\]");
    private static readonly Regex s_olistItem = Re(@"\[\*\]([\s\S]*?)(?=\[\*\]|\[/olist\]|\z)");
    private static readonly Regex s_quote = Re(@"\[quote(?:=[^\]]+)?\]([\s\S]*?)\[/quote\]");
    private static readonly Regex s_code = Re(@"\[code\]([\s\S]*?)\[/code\]");
    private static readonly Regex s_spoiler = Re(@"\[spoiler\]([\s\S]*?)\[/spoiler\]");
    private static readonly Regex s_paragraph = Re(@"\[p\]([\s\S]*?)\[/p\]");
    private static readonly Regex s_unknownTag = Re(@"\[[^\]]+\]");

    /// <summary>
    /// Converts Steam/forum-style BBCode to HTML. Core tags are standard across phpBB, vBulletin, MyBB, SMF, XenForo, and Steam.
    /// Steam-specific tags (for example <c>[previewyoutube]</c>) are included. Maps to <c>bbcodeToHtml</c>.
    /// </summary>
    public static string BbcodeToHtml(string bbcode)
    {
        var html = bbcode;

        // Headings
        html = s_h1.Replace(html, "<h1>$1</h1>");
        html = s_h2.Replace(html, "<h2>$1</h2>");
        html = s_h3.Replace(html, "<h3>$1</h3>");

        // Inline formatting
        html = s_bold.Replace(html, "<strong>$1</strong>");
        html = s_italic.Replace(html, "<em>$1</em>");
        html = s_underline.Replace(html, "<u>$1</u>");
        html = s_strike.Replace(html, "<s>$1</s>");

        // Links: [url=...] or [url="..."]
        html = s_url.Replace(html, match =>
        {
            var href = match.Groups[1].Value;
            var text = match.Groups[2].Value;
            return DefuddleDom.IsDangerousUrl(href) ? text : $"<a href=\"{href}\">{text}</a>";
        });

        // Images
        html = s_img.Replace(html, "<img src=\"$1\">");

        // Steam: YouTube preview [previewyoutube="videoId;full"][/previewyoutube]
        html = s_previewYoutube.Replace(html, "<img src=\"https://www.youtube.com/watch?v=$1\">");

        // Lists
        html = s_list.Replace(html, match =>
            $"<ul>{s_listItem.Replace(match.Groups[1].Value, "<li>$1</li>")}</ul>"
        );
        html = s_olist.Replace(html, match =>
            $"<ol>{s_olistItem.Replace(match.Groups[1].Value, "<li>$1</li>")}</ol>"
        );

        // Blockquote
        html = s_quote.Replace(html, "<blockquote>$1</blockquote>");

        // Code
        html = s_code.Replace(html, "<pre><code>$1</code></pre>");

        // Spoiler
        html = s_spoiler.Replace(html, "<details><summary>Spoiler</summary>$1</details>");

        // Paragraphs: [p]...[/p]
        html = s_paragraph.Replace(html, match =>
            $"<p>{match.Groups[1].Value.Replace("\n", "<br>")}</p>"
        );

        // Any remaining newlines as line breaks (content outside [p] tags)
        html = html.Replace("\n", "<br>");

        // Strip any remaining unrecognized BBCode tags
        return s_unknownTag.Replace(html, "");
    }
}
