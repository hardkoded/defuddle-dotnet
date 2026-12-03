// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using AngleSharp.Dom;

namespace Defuddle;

/// <summary>Extracts Hacker News items, comment pages and listings. Maps to <c>HackerNewsExtractor</c> in <c>defuddle/src/extractors/hackernews.ts</c>.</summary>
internal sealed class HackerNewsExtractor : BaseExtractor
{
    private static readonly TimeSpan s_timeout = TimeSpan.FromSeconds(2);

    private static readonly Regex s_titleSuffix = new(
        @"\s*\|\s*Hacker News\z",
        RegexOptions.None,
        s_timeout
    );

    private static readonly Regex s_commentCount = new(
        @"\d+\s*comment",
        RegexOptions.None,
        s_timeout
    );

    // The user link. Upstream no longer relies on the hnuser class.
    private const string AuthorSelector = "a[href^=\"user?id\"]";

    private static readonly Regex s_postId = new(@"id=(\d+)", RegexOptions.None, s_timeout);

    private readonly IElement? _mainPost;
    private readonly bool _isListingPage;
    private readonly bool _isCommentPage;
    private readonly IElement? _mainComment;

    public HackerNewsExtractor(
        IDocument document,
        string url,
        IReadOnlyList<JsonNode?>? schemaOrgData,
        ExtractorOptions? options
    )
        : base(document, url, schemaOrgData, options)
    {
        _mainPost = document.QuerySelector(".fatitem");
        _isListingPage = DetectListingPage();
        _isCommentPage = DetectCommentPage();
        _mainComment = _isCommentPage ? FindMainComment() : null;
    }

    public override bool CanExtract() => _mainPost != null || _isListingPage;

    public override ExtractorResult Extract()
    {
        if (_isListingPage)
        {
            return ExtractListing();
        }

        var postContent = GetPostContent();
        var comments =
            Options.IncludeReplies != IncludeReplies.None ? ExtractComments() : string.Empty;
        var contentHtml = CreateContentHtml(postContent, comments);
        var postTitle = GetPostTitle();
        var postAuthor = GetPostAuthor();
        var description = CreateDescription();
        var published = GetPostDate();

        return new ExtractorResult
        {
            Content = contentHtml,
            ContentHtml = contentHtml,
            ExtractedContent = new Dictionary<string, string>
            {
                ["postId"] = GetPostId(),
                ["postAuthor"] = postAuthor,
            },
            Variables = new Dictionary<string, string>
            {
                ["title"] = postTitle,
                ["author"] = postAuthor,
                ["site"] = "Hacker News",
                ["description"] = description,
                ["published"] = published,
            },
        };
    }

    private bool DetectListingPage()
    {
        if (_mainPost != null)
        {
            return false;
        }

        return Document.QuerySelectorAll("tr.athing").Length > 1;
    }

    // Comment pages have an "on: <story title>" link but no story title row
    private bool DetectCommentPage() =>
        _mainPost?.QuerySelector(".onstory") != null
        && _mainPost.QuerySelector(".titleline") == null;

    // Use the tr.athing row which contains both the comment metadata (.comhead) and the comment text (.commtext). The
    // .comment div alone doesn't include the author (a[href^="user?id"]) or timestamp (.age) which are in the sibling .comhead.
    private IElement? FindMainComment() => _mainPost?.QuerySelector("tr.athing");

    private (string Url, string Text)? GetMoreLink()
    {
        var moreLink = Document.QuerySelector(".morelink");
        if (moreLink == null)
        {
            return null;
        }

        var href = moreLink.GetAttribute("href") ?? string.Empty;
        var text = moreLink.TextContent.Trim();
        return (href, text.Length > 0 ? text : "More");
    }

    private ExtractorResult ExtractListing()
    {
        var stories = ExtractStories();
        var moreLink = GetMoreLink();
        var contentHtml = BuildListingHtml(stories, moreLink);
        var title = s_titleSuffix.Replace(Document.Title ?? string.Empty, string.Empty).Trim();
        if (title.Length == 0)
        {
            title = "Hacker News";
        }

        return new ExtractorResult
        {
            Content = contentHtml,
            ContentHtml = contentHtml,
            ExtractedContent = [],
            Variables = new Dictionary<string, string>
            {
                ["title"] = title,
                ["site"] = "Hacker News",
            },
        };
    }

    private sealed record Story(
        string Id,
        string Title,
        string Url,
        string Site,
        string Score,
        string Author,
        string Date,
        string Comments,
        string CommentsUrl
    );

    private List<Story> ExtractStories()
    {
        var stories = new List<Story>();
        foreach (var row in Document.QuerySelectorAll("tr.athing"))
        {
            var id = row.GetAttribute("id") ?? string.Empty;
            var titleEl = row.QuerySelector(".titleline a");
            if (titleEl == null)
            {
                continue;
            }

            var title = titleEl.TextContent.Trim();
            var storyUrl = titleEl.GetAttribute("href") ?? string.Empty;
            var site = row.QuerySelector(".sitestr")?.TextContent.Trim() ?? string.Empty;

            // The subtext row is the next sibling tr
            var subRow = DefuddleDom.NextElementSibling(row);
            var score = subRow?.QuerySelector(".score")?.TextContent.Trim() ?? string.Empty;
            var author = subRow?.QuerySelector(AuthorSelector)?.TextContent.Trim() ?? string.Empty;
            var timestamp = subRow?.QuerySelector(".age")?.GetAttribute("title") ?? string.Empty;
            var date = timestamp.Split('T')[0];

            var subLinks = subRow?.QuerySelectorAll("td.subtext a");
            var lastLink = subLinks is { Length: > 0 } ? subLinks[subLinks.Length - 1] : null;
            var commentsText = lastLink?.TextContent.Replace(' ', ' ').Trim() ?? string.Empty;
            var comments = s_commentCount.IsMatch(commentsText) ? commentsText : string.Empty;
            var commentsUrl =
                id.Length > 0 ? $"https://news.ycombinator.com/item?id={id}" : string.Empty;

            stories.Add(
                new Story(id, title, storyUrl, site, score, author, date, comments, commentsUrl)
            );
        }

        return stories;
    }

    private static string BuildListingHtml(List<Story> stories, (string Url, string Text)? moreLink)
    {
        if (stories.Count == 0)
        {
            return string.Empty;
        }

        var items = stories.Select(story =>
        {
            var html = "<li>";
            html +=
                $"<a href=\"{DefuddleDom.EscapeHtml(story.Url)}\">{DefuddleDom.EscapeHtml(story.Title)}</a>";
            if (story.Site.Length > 0)
            {
                html += $" <small>({DefuddleDom.EscapeHtml(story.Site)})</small>";
            }

            var meta = new List<string>();
            if (story.Score.Length > 0)
            {
                meta.Add(DefuddleDom.EscapeHtml(story.Score));
            }

            if (story.Author.Length > 0)
            {
                meta.Add($"by {DefuddleDom.EscapeHtml(story.Author)}");
            }

            if (story.Comments.Length > 0)
            {
                meta.Add(
                    $"<a href=\"{DefuddleDom.EscapeHtml(story.CommentsUrl)}\">{DefuddleDom.EscapeHtml(story.Comments)}</a>"
                );
            }

            if (meta.Count > 0)
            {
                html += $"<br><small>{string.Join(" · ", meta)}</small>";
            }

            html += "</li>";
            return html;
        });

        var result = $"<ol>{string.Concat(items)}</ol>";
        if (moreLink is { } link)
        {
            result +=
                $"<p><a href=\"{DefuddleDom.EscapeHtml(link.Url)}\">{DefuddleDom.EscapeHtml(link.Text)}</a></p>";
        }

        return result;
    }

    private static string CreateContentHtml(string postContent, string comments) =>
        DefuddleComments.BuildContentHtml("hackernews", postContent, comments);

    private string GetPostContent()
    {
        if (_mainPost == null)
        {
            return string.Empty;
        }

        // If this is a comment page, use the comment as the main content
        if (_isCommentPage && _mainComment != null)
        {
            var author = _mainComment.QuerySelector(AuthorSelector)?.TextContent ?? "[deleted]";
            var commtext = _mainComment.QuerySelector(".commtext");
            var commentText = commtext?.InnerHtml ?? string.Empty;
            var timestamp = _mainComment.QuerySelector(".age")?.GetAttribute("title")
                ?? string.Empty;
            var date = timestamp.Split('T')[0];
            var points = _mainComment.QuerySelector(".score")?.TextContent.Trim() ?? string.Empty;

            return DefuddleComments.BuildComment(
                new CommentData
                {
                    Author = author,
                    Date = date,
                    Content = commentText,
                    Score = points.Length > 0 ? points : null,
                }
            );
        }

        // Otherwise handle regular post content
        var titleRow = _mainPost.QuerySelector("tr.athing");
        var url = titleRow?.QuerySelector(".titleline a")?.GetAttribute("href") ?? string.Empty;

        var content = string.Empty;
        if (url.Length > 0)
        {
            content += $"<p><a href=\"{url}\" target=\"_blank\">{url}</a></p>";
        }

        var text = _mainPost.QuerySelector(".toptext");
        if (text != null)
        {
            content += $"<div class=\"post-text\">{text.InnerHtml}</div>";
        }

        return content;
    }

    private string ExtractComments() => ProcessComments(Document.QuerySelectorAll("tr.comtr"));

    private static string ProcessComments(IEnumerable<IElement> comments)
    {
        var commentData = new List<CommentData>();
        var processedIds = new HashSet<string>(StringComparer.Ordinal);

        foreach (var comment in comments)
        {
            var id = comment.GetAttribute("id");
            if (string.IsNullOrEmpty(id) || !processedIds.Add(id!))
            {
                continue;
            }

            var indent = comment.QuerySelector(".ind img")?.GetAttribute("width") ?? "0";
            var depth = ParseInt(indent) / 40;

            var commentText = comment.QuerySelector(".commtext");
            var author = comment.QuerySelector(AuthorSelector)?.TextContent ?? "[deleted]";
            var points = comment.QuerySelector(".score")?.TextContent.Trim() ?? string.Empty;
            if (commentText == null)
            {
                continue;
            }

            var commentUrl = $"https://news.ycombinator.com/item?id={id}";
            var timestamp = comment.QuerySelector(".age")?.GetAttribute("title") ?? string.Empty;
            var date = timestamp.Split('T')[0];

            commentData.Add(
                new CommentData
                {
                    Author = author,
                    Date = date,
                    Content = commentText.InnerHtml,
                    Depth = depth,
                    Score = points.Length > 0 ? points : null,
                    Url = commentUrl,
                }
            );
        }

        return DefuddleComments.BuildCommentTree(commentData);
    }

    // parseInt: leading digits, NaN (here 0) when there are none.
    private static int ParseInt(string value)
    {
        var trimmed = value.TrimStart();
        var end = 0;
        while (end < trimmed.Length && trimmed[end] is >= '0' and <= '9')
        {
            end++;
        }

        return end > 0 && int.TryParse(trimmed.Substring(0, end), out var parsed) ? parsed : 0;
    }

    private string GetPostId()
    {
        var match = s_postId.Match(Url);
        return match.Success ? match.Groups[1].Value : string.Empty;
    }

    private string GetPostTitle()
    {
        if (_isCommentPage && _mainComment != null)
        {
            var author = _mainComment.QuerySelector(AuthorSelector)?.TextContent ?? "[deleted]";
            var commentText = _mainComment.QuerySelector(".commtext")?.TextContent ?? string.Empty;

            // Use first 50 characters of comment as title
            var trimmed = commentText.Trim();
            var preview =
                (trimmed.Length > 50 ? trimmed.Substring(0, 50) : trimmed)
                + (commentText.Length > 50 ? "..." : string.Empty);
            return $"Comment by {author}: {preview}";
        }

        return _mainPost?.QuerySelector(".titleline")?.TextContent.Trim() ?? string.Empty;
    }

    private string GetPostAuthor() =>
        _mainPost?.QuerySelector(AuthorSelector)?.TextContent.Trim() ?? string.Empty;

    private string CreateDescription()
    {
        var title = GetPostTitle();
        var author = GetPostAuthor();

        if (_isCommentPage)
        {
            return $"Comment by {author} on Hacker News";
        }

        return $"{title} - by {author} on Hacker News";
    }

    private string GetPostDate()
    {
        if (_mainPost == null)
        {
            return string.Empty;
        }

        var timestamp = _mainPost.QuerySelector(".age")?.GetAttribute("title") ?? string.Empty;
        return timestamp.Split('T')[0];
    }
}
