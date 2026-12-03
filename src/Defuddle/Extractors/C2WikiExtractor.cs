// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

using System.Text;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using AngleSharp.Dom;

namespace Defuddle;

/// <summary>Extracts pages of the C2 wiki through its JSON API. Maps to <c>C2WikiExtractor</c> in <c>defuddle/src/extractors/c2-wiki.ts</c>.</summary>
internal sealed class C2WikiExtractor(
    IDocument document,
    string url,
    IReadOnlyList<JsonNode?>? schemaOrgData,
    ExtractorOptions? options
) : BaseExtractor(document, url, schemaOrgData, options)
{
    private const string C2Api = "https://c2.com/wiki/remodel/pages/";

    private static readonly TimeSpan s_timeout = TimeSpan.FromSeconds(2);
    private static readonly TimeSpan s_fetchTimeout = TimeSpan.FromMilliseconds(4000);
    private static readonly Regex s_pageTitle = new(
        @"[?&]([A-Za-z]\w*)",
        RegexOptions.ECMAScript,
        s_timeout
    );
    private static readonly Regex s_camelCase = new(
        @"([a-z])([A-Z])",
        RegexOptions.ECMAScript,
        s_timeout
    );
    private static readonly Regex s_lineContinuation = new(@"\\\n", RegexOptions.None, s_timeout);
    private static readonly Regex s_lineBreak = new(@"\r?\n", RegexOptions.None, s_timeout);
    private static readonly Regex s_blank = new(@"^\s*\z", RegexOptions.ECMAScript, s_timeout);
    private static readonly Regex s_rule = new(@"^-----*", RegexOptions.None, s_timeout);
    private static readonly Regex s_definition = new(
        @"^(\t+)(.+):\t",
        RegexOptions.None,
        s_timeout
    );
    private static readonly Regex s_tabBullet = new(@"^(\t+)\*", RegexOptions.None, s_timeout);
    private static readonly Regex s_starBullet = new(@"^(\*+)", RegexOptions.None, s_timeout);
    private static readonly Regex s_ordered = new(
        @"^(\t+)\d+\.?",
        RegexOptions.ECMAScript,
        s_timeout
    );
    private static readonly Regex s_leadingSpace = new(@"^\s", RegexOptions.ECMAScript, s_timeout);
    private static readonly Regex s_bold = new(@"'''(.*?)'''", RegexOptions.None, s_timeout);
    private static readonly Regex s_italic = new(@"''(.*?)''", RegexOptions.None, s_timeout);
    private static readonly Regex s_imageUrl = new(
        @"\.(gif|jpg|jpeg|png)\z",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant,
        s_timeout
    );
    private static readonly Regex s_url = new(
        @"\b(https?|ftp|mailto|file|telnet|news):(?:(?!&(?:lt|gt|quot);)[^\s<>[\]""'()])*(?:(?!&(?:lt|gt|quot);)[^\s<>[\]""'(),.?])",
        RegexOptions.ECMAScript,
        s_timeout
    );

    private bool _pageTitleRead;
    private string? _pageTitle;

    public override bool CanExtract() => false;

    public override bool CanExtractAsync() => GetPageTitle() != null;

    public override bool PrefersAsync() => true;

    public override ExtractorResult Extract() => new();

    public override async Task<ExtractorResult> ExtractAsync(
        CancellationToken cancellationToken = default
    )
    {
        var title = GetPageTitle();
        if (string.IsNullOrEmpty(title))
        {
            return new ExtractorResult();
        }

        var response = await FetchWithTimeoutAsync(
                C2Api + title,
                new HeaderCollection(),
                s_fetchTimeout,
                cancellationToken: cancellationToken
            )
            .ConfigureAwait(false);
        var json = JsonNode.Parse(response.Body ?? []) as JsonObject;
        var text =
            json?["text"] is JsonValue textValue && textValue.TryGetValue<string>(out var t)
                ? t
                : null;
        if (string.IsNullOrEmpty(text))
        {
            return new ExtractorResult();
        }

        var date =
            json?["date"] is JsonValue dateValue && dateValue.TryGetValue<string>(out var d)
                ? d
                : null;
        var words = s_camelCase.Replace(title, "$1 $2");
        var contentHtml = RenderPage(text!, date);
        var variables = new Dictionary<string, string> { ["title"] = words, ["site"] = "C2 Wiki" };
        if (!string.IsNullOrEmpty(date))
        {
            variables["published"] = date!;
        }

        return new ExtractorResult
        {
            Content = contentHtml,
            ContentHtml = contentHtml,
            Variables = variables,
        };
    }

    private string? GetPageTitle()
    {
        if (_pageTitleRead)
        {
            return _pageTitle;
        }

        _pageTitleRead = true;
        if (Uri.TryCreate(Url, UriKind.Absolute, out var uri))
        {
            // The query as URL.search has it, with the leading "?".
            var match = s_pageTitle.Match(uri.Query);
            _pageTitle = match.Success ? match.Groups[1].Value : "WelcomeVisitors";
        }

        return _pageTitle;
    }

    internal static string RenderPage(string text, string? date)
    {
        var body = Markup(text);
        var footer = string.IsNullOrEmpty(date)
            ? ""
            : $"<hr><p>Last edit {DefuddleDom.EscapeHtml(date!)}</p>";
        return body + footer;
    }

    private static string Markup(string text)
    {
        var lines = s_lineBreak.Split(s_lineContinuation.Replace(text, " "));
        var parts = new List<string>();
        var openTags = new List<string>();
        foreach (var line in lines)
        {
            // Escape source before generated wiki markup is added.
            var html = ApplyBullets(DefuddleDom.EscapeHtml(line), openTags);
            parts.Add(ApplyInline(html));
        }

        while (openTags.Count > 0)
        {
            parts.Add($"</{Pop(openTags)}>");
        }

        return string.Join("\n", parts);
    }

    private static string Pop(List<string> tags)
    {
        var tag = tags[tags.Count - 1];
        tags.RemoveAt(tags.Count - 1);
        return tag;
    }

    // Updates openTags in place and returns the HTML of the line.
    private static string ApplyBullets(string text, List<string> openTags)
    {
        var prefix = new StringBuilder();

        void CloseToDepth(int depth, string? tag = null)
        {
            while (openTags.Count > depth)
            {
                prefix.Append("</").Append(Pop(openTags)).Append('>');
            }

            if (tag != null && openTags.Count < depth)
            {
                while (openTags.Count < depth)
                {
                    prefix.Append('<').Append(tag).Append('>');
                    openTags.Add(tag);
                }
            }
            else if (tag != null && openTags.Count == depth && openTags[depth - 1] != tag)
            {
                prefix.Append("</").Append(Pop(openTags)).Append("><").Append(tag).Append('>');
                openTags.Add(tag);
            }
        }

        if (s_blank.IsMatch(text))
        {
            if (openTags.Any(t => t is "ul" or "ol" or "dl"))
            {
                return "";
            }

            CloseToDepth(0);
            return prefix + "<p></p>";
        }

        if (s_rule.IsMatch(text))
        {
            CloseToDepth(0);
            return prefix + "<hr>";
        }

        var definition = s_definition.Match(text);
        if (definition.Success)
        {
            CloseToDepth(definition.Groups[1].Length, "dl");
            return prefix
                + $"<dt>{definition.Groups[2].Value}<dd>"
                + text.Substring(definition.Length);
        }

        var tabBullet = s_tabBullet.Match(text);
        if (tabBullet.Success)
        {
            CloseToDepth(tabBullet.Groups[1].Length, "ul");
            return prefix + "<li>" + text.Substring(tabBullet.Length);
        }

        var starBullet = s_starBullet.Match(text);
        if (starBullet.Success)
        {
            CloseToDepth(starBullet.Groups[1].Length, "ul");
            return prefix + "<li>" + text.Substring(starBullet.Length);
        }

        var ordered = s_ordered.Match(text);
        if (ordered.Success)
        {
            CloseToDepth(ordered.Groups[1].Length, "ol");
            return prefix + "<li>" + text.Substring(ordered.Length);
        }

        if (s_leadingSpace.IsMatch(text))
        {
            CloseToDepth(1, "pre");
            return prefix + text;
        }

        CloseToDepth(0);
        return prefix + text;
    }

    private static string ApplyInline(string text)
    {
        text = s_bold.Replace(text, "<strong>$1</strong>");
        text = s_italic.Replace(text, "<em>$1</em>");
        return s_url.Replace(text, match =>
        {
            var url = match.Value;

            // Already escaped before inline processing; avoid double-escaping &.
            if (DefuddleDom.IsDangerousUrl(url))
            {
                return url;
            }

            if (s_imageUrl.IsMatch(url))
            {
                return $"<img src=\"{EscapeAttr(url)}\">";
            }

            return $"<a href=\"{EscapeAttr(url)}\" rel=\"nofollow\" target=\"_blank\">{url}</a>";
        });
    }

    private static string EscapeAttr(string text) =>
        text.Replace("\"", "&quot;").Replace("'", "&#39;");
}
