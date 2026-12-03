// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

using System.Globalization;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using AngleSharp.Dom;

namespace Defuddle;

/// <summary>Extracts Discourse topics. Maps to <c>DiscourseExtractor</c> in <c>defuddle/src/extractors/discourse.ts</c>.</summary>
internal sealed class DiscourseExtractor : BaseExtractor
{
    private static readonly Regex s_whitespace = new(
        @"\s+",
        RegexOptions.None,
        TimeSpan.FromSeconds(2)
    );

    private static readonly Regex s_leadingInteger = new(
        @"^\s*[+-]?[0-9]+",
        RegexOptions.None,
        TimeSpan.FromSeconds(2)
    );

    private readonly bool _isDiscourse;

    public DiscourseExtractor(
        IDocument document,
        string url,
        IReadOnlyList<JsonNode?>? schemaOrgData,
        ExtractorOptions? options
    )
        : base(document, url, schemaOrgData, options)
    {
        var generator = document.QuerySelector("meta[name=\"generator\"]")?.GetAttribute("content")
            ?? string.Empty;
        _isDiscourse = generator.StartsWith("Discourse", StringComparison.Ordinal);
    }

    public override bool CanExtract() =>
        _isDiscourse && Document.QuerySelector(".topic-post") != null;

    public override ExtractorResult Extract()
    {
        var title = GetTopicTitle();
        var siteName = Document
            .QuerySelector("meta[property=\"og:site_name\"]")
            ?.GetAttribute("content")
            ?? string.Empty;
        var category = Document.QuerySelector(".badge-category__name")?.TextContent.TrimJs()
            ?? string.Empty;
        var tags = GetTags();
        var published = GetPublishedDate();

        var posts = Document.QuerySelectorAll(".topic-post").ToList();
        var op = posts.Find(p => p.ClassList.Contains("topic-owner"));

        // OP content — may be absent on later pages
        var postContent = op != null ? ExtractPostContent(op) : string.Empty;
        var opAuthor = op != null ? GetAuthor(op) : string.Empty;

        // Remaining posts are replies
        var replyPosts = posts.Where(p => p != op).ToList();
        var comments =
            Options.IncludeReplies != IncludeReplies.None
                ? ExtractComments(replyPosts)
                : string.Empty;

        var contentHtml = DefuddleComments.BuildContentHtml("discourse", postContent, comments);
        var author = opAuthor.Length > 0 ? opAuthor : GetAuthor(posts[0]);
        var description = string.Empty;
        if (op != null)
        {
            var text = GetPostText(op);
            description = s_whitespace.Replace(
                text.Length > 140 ? text.Substring(0, 140) : text,
                " "
            );
        }

        var variables = new Dictionary<string, string>
        {
            ["title"] = title,
            ["author"] = author,
            ["site"] = siteName.Length > 0 ? siteName : "Discourse",
            ["description"] = description,
        };
        if (published.Length > 0)
        {
            variables["published"] = published;
        }

        return new ExtractorResult
        {
            Content = contentHtml,
            ContentHtml = contentHtml,
            ExtractedContent = new Dictionary<string, string>
            {
                ["topicId"] = Document
                    .QuerySelector("h1[data-topic-id]")
                    ?.GetAttribute("data-topic-id")
                    ?? string.Empty,
                ["category"] = category,
                ["tags"] = string.Join(", ", tags),
            },
            Variables = variables,
        };
    }

    private string GetTopicTitle()
    {
        var fancy = Document.QuerySelector(".fancy-title");
        if (fancy != null)
        {
            return fancy.TextContent.TrimJs();
        }

        var h1 = Document.QuerySelector("h1[data-topic-id]");
        if (h1 != null)
        {
            var clone = (IElement)h1.Clone(true);
            foreach (var e in clone.QuerySelectorAll("svg, .topic-statuses").ToArray())
            {
                e.Remove();
            }

            return clone.TextContent.TrimJs();
        }

        return string.Empty;
    }

    private List<string> GetTags() =>
        Document
            .QuerySelectorAll("a.discourse-tag")
            .Select(el =>
            {
                var name = el.GetAttribute("data-tag-name");
                return string.IsNullOrEmpty(name) ? el.TextContent.TrimJs() : name!;
            })
            .Where(t => t.Length > 0)
            .ToList();

    private string GetPublishedDate()
    {
        var meta = Document.QuerySelector("meta[property=\"article:published_time\"]");
        if (meta != null)
        {
            var content = meta.GetAttribute("content") ?? string.Empty;
            if (
                DateTimeOffset.TryParse(
                    content,
                    CultureInfo.InvariantCulture,
                    DateTimeStyles.AssumeUniversal,
                    out var date
                )
            )
            {
                return date.UtcDateTime.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            }
        }

        return string.Empty;
    }

    private static string GetAuthor(IElement post)
    {
        var nameLink = post.QuerySelector(".names a[data-user-card]");
        var card = nameLink?.GetAttribute("data-user-card");
        return !string.IsNullOrEmpty(card) ? card! : nameLink?.TextContent.TrimJs() ?? string.Empty;
    }

    private static string GetPostDate(IElement post)
    {
        var dateEl = post.QuerySelector(".relative-date[data-time]");
        if (dateEl == null)
        {
            return string.Empty;
        }

        // parseInt of data-time (milliseconds since the epoch). 0 and NaN are falsy.
        var raw = s_leadingInteger.Match(dateEl.GetAttribute("data-time") ?? string.Empty).Value;
        if (
            !long.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out var time)
            || time == 0
        )
        {
            return string.Empty;
        }

        try
        {
            return DateTimeOffset
                .FromUnixTimeMilliseconds(time)
                .UtcDateTime.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        }
        catch (ArgumentOutOfRangeException)
        {
            return string.Empty;
        }
    }

    private string GetPostPermalink(IElement post)
    {
        var link = post.QuerySelector("a.post-date[href]");
        if (link == null)
        {
            return string.Empty;
        }

        var href = link.GetAttribute("href") ?? string.Empty;
        if (href.Length == 0)
        {
            return string.Empty;
        }

        return Uri.TryCreate(Url, UriKind.Absolute, out var baseUri)
            ? $"{Origin(baseUri)}{href}"
            : href;
    }

    // URL.origin
    private static string Origin(Uri uri) => uri.GetLeftPart(UriPartial.Authority);

    private static string GetLikeCount(IElement post)
    {
        var count = post.QuerySelector("button.like-count")?.TextContent.TrimJs() ?? string.Empty;
        return count.Length > 0 ? $"{count} likes" : string.Empty;
    }

    private static string GetPostText(IElement post) =>
        post.QuerySelector(".cooked")?.TextContent.TrimJs() ?? string.Empty;

    private static string ExtractPostContent(IElement post)
    {
        var cooked = post.QuerySelector(".cooked");
        if (cooked == null)
        {
            return string.Empty;
        }

        var clone = (IElement)cooked.Clone(true);

        // Remove selection barriers
        foreach (var e in clone.QuerySelectorAll(".cooked-selection-barrier").ToArray())
        {
            e.Remove();
        }

        // Remove heading anchor links (visual noise)
        foreach (var a in clone.QuerySelectorAll("a.anchor").ToArray())
        {
            a.Remove();
        }

        return clone.InnerHtml;
    }

    private string ExtractComments(List<IElement> replyPosts)
    {
        if (replyPosts.Count == 0)
        {
            return string.Empty;
        }

        var commentData = replyPosts.Select(post =>
        {
            var url = GetPostPermalink(post);
            var likes = GetLikeCount(post);
            return new CommentData
            {
                Author = GetAuthor(post),
                Date = GetPostDate(post),
                Content = ExtractPostContent(post),
                Depth = 0,
                Score = likes.Length > 0 ? likes : null,
                Url = url.Length > 0 ? url : null,
            };
        });

        return DefuddleComments.BuildCommentTree(commentData);
    }
}
