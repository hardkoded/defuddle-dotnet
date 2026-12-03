// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

using System.Globalization;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using AngleSharp.Dom;

namespace Defuddle;

/// <summary>Extracts LWN.net articles and their comments. Maps to <c>LwnExtractor</c> in <c>defuddle/src/extractors/lwn.ts</c>.</summary>
internal sealed class LwnExtractor(
    IDocument document,
    string url,
    IReadOnlyList<JsonNode?>? schemaOrgData,
    ExtractorOptions? options
) : BaseExtractor(document, url, schemaOrgData, options)
{
    private static readonly TimeSpan s_timeout = TimeSpan.FromSeconds(2);

    private static readonly Regex s_author = new(
        @"by\s+([A-Za-z0-9_]+)",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant,
        s_timeout
    );

    private static readonly Regex s_posted = new(
        @"Posted\s+([A-Za-z0-9_]+\s+[0-9]+,\s+[0-9]{4})",
        RegexOptions.None,
        s_timeout
    );

    public override bool CanExtract() =>
        Document.QuerySelector(".PageHeadline") != null
        && Document.QuerySelector(".ArticleText") != null;

    public override ExtractorResult Extract()
    {
        var main = Document.QuerySelector(".ArticleText main");
        var articleContent = main != null ? GetArticleContent(main) : string.Empty;
        var comments =
            Options.IncludeReplies != IncludeReplies.None && main != null
                ? ExtractComments(main)
                : string.Empty;

        var contentHtml = DefuddleComments.BuildContentHtml("lwn", articleContent, comments);
        var byline = Document.QuerySelector(".Byline")?.TextContent.TrimJs() ?? string.Empty;
        var authorMatch = s_author.Match(byline);

        return new ExtractorResult
        {
            Content = contentHtml,
            ContentHtml = contentHtml,
            ExtractedContent = [],
            Variables = new Dictionary<string, string>
            {
                ["title"] = Document.QuerySelector(".PageHeadline h1")?.TextContent.TrimJs()
                    ?? string.Empty,
                ["author"] = authorMatch.Success ? authorMatch.Groups[1].Value : string.Empty,
                ["site"] = "LWN.net",
                ["published"] = ParseDate(byline),
                ["description"] = Document
                    .QuerySelector("meta[property=\"og:description\"]")
                    ?.GetAttribute("content")
                    ?? string.Empty,
            },
        };
    }

    private static string ParseDate(string text)
    {
        var match = s_posted.Match(text);
        if (!match.Success)
        {
            return string.Empty;
        }

        return DateTimeOffset.TryParse(
            match.Groups[1].Value,
            CultureInfo.InvariantCulture,
            DateTimeStyles.AssumeUniversal,
            out var date
        )
            ? date.UtcDateTime.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
            : string.Empty;
    }

    private static string GetArticleContent(IElement main)
    {
        var clone = (IElement)main.Clone(true);
        foreach (
            var el in clone
                .QuerySelectorAll("details.CommentBox, form, a[name^=\"Comm\"]")
                .ToArray()
        )
        {
            el.Remove();
        }

        // Remove trailing <hr> and <br clear="all"> separating article from comments
        var lastEl = clone.LastElementChild;
        while (
            lastEl != null
            && (
                lastEl.TagName == "HR"
                || (lastEl.TagName == "BR" && !string.IsNullOrEmpty(lastEl.GetAttribute("clear")))
            )
        )
        {
            var prev = DefuddleDom.PreviousElementSibling(lastEl);
            lastEl.Remove();
            lastEl = prev;
        }

        return clone.InnerHtml;
    }

    private string ExtractComments(IElement main)
    {
        var commentData = new List<CommentData>();
        foreach (var box in main.QuerySelectorAll("details.CommentBox"))
        {
            var depth = GetCommentDepth(box, main);
            var data = ExtractCommentData(box, depth);
            if (data != null)
            {
                commentData.Add(data);
            }
        }

        return commentData.Count > 0
            ? DefuddleComments.BuildCommentTree(commentData)
            : string.Empty;
    }

    private static int GetCommentDepth(IElement el, IElement root)
    {
        var depth = 0;
        var parent = el.ParentElement;
        while (parent != null && parent != root)
        {
            if (parent.TagName == "DETAILS" && parent.ClassList.Contains("CommentBox"))
            {
                depth++;
            }

            parent = parent.ParentElement;
        }

        return depth;
    }

    private CommentData? ExtractCommentData(IElement box, int depth)
    {
        var poster = box.QuerySelector(":scope > summary .CommentPoster");
        if (poster == null)
        {
            return null;
        }

        var author = poster.QuerySelector("b")?.TextContent.TrimJs() ?? string.Empty;
        var articlePath = poster.QuerySelector("a[href^=\"/Articles/\"]")?.GetAttribute("href")
            ?? string.Empty;
        var url = articlePath.Length > 0 ? $"https://lwn.net{articlePath}" : string.Empty;
        var date = ParseDate(poster.TextContent);
        var title = box.QuerySelector(":scope > summary h3.CommentTitle")?.TextContent.TrimJs()
            ?? string.Empty;

        // Only include title if it differs from the parent comment's title
        var parentBox = box.ParentElement?.Closest("details.CommentBox");
        var parentTitle = parentBox
            ?.QuerySelector(":scope > summary h3.CommentTitle")
            ?.TextContent.TrimJs()
            ?? string.Empty;
        var uniqueTitle = title.Length > 0 && title != parentTitle ? title : string.Empty;

        var content = GetCommentContent(box, uniqueTitle);
        return new CommentData
        {
            Author = author,
            Date = date,
            Content = content,
            Depth = depth,
            Url = url,
        };
    }

    private string GetCommentContent(IElement box, string title)
    {
        var content = string.Empty;
        if (title.Length > 0)
        {
            content += $"<p><strong>{DefuddleDom.EscapeHtml(title)}</strong></p>";
        }

        var formatted = box.QuerySelector(":scope > .FormattedComment");
        if (formatted != null)
        {
            content += formatted.InnerHtml;
        }
        else
        {
            // Collect direct content nodes, skipping structural elements
            var tempContainer = Document.CreateElement("div");
            foreach (var child in box.ChildNodes.ToArray())
            {
                if (child is IElement el)
                {
                    var tag = el.TagName;
                    if (
                        tag is "SUMMARY" or "DETAILS"
                        || el.ClassList.Contains("CommentReplyButton")
                    )
                    {
                        continue;
                    }

                    if (tag == "FORM")
                    {
                        continue;
                    }

                    if (
                        tag == "A"
                        && (
                            el.GetAttribute("name")
                                ?.StartsWith("CommAnchor", StringComparison.Ordinal)
                            ?? false
                        )
                    )
                    {
                        continue;
                    }

                    if (tag == "P" && el.TextContent.TrimJs().Length == 0)
                    {
                        continue;
                    }
                }

                tempContainer.AppendChild(child.Clone(true));
            }

            var text = tempContainer.InnerHtml.TrimJs();
            if (text.Length > 0)
            {
                content += text;
            }
        }

        return content;
    }
}
