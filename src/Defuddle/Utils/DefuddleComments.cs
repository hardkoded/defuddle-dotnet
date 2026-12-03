// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

using System.Text.RegularExpressions;

namespace Defuddle;

/// <summary>A comment of a page. Maps to <c>CommentData</c> in <c>defuddle/src/utils/comments.ts</c>.</summary>
internal sealed class CommentData
{
    public string Author { get; init; } = string.Empty;

    public string Date { get; init; } = string.Empty;

    public string Content { get; init; } = string.Empty;

    public int? Depth { get; init; }

    public string? Score { get; init; }

    public string? Url { get; init; }
}

/// <summary>A quoted or reposted post. Maps to <c>QuotedPostData</c>.</summary>
internal sealed class QuotedPostData
{
    public string? Author { get; init; }

    public string? Date { get; init; }

    public string Content { get; init; } = string.Empty;

    public string? Url { get; init; }
}

/// <summary>
/// Standardized comment HTML construction, used by the site extractors to produce consistent comment markup.
/// Maps to <c>defuddle/src/utils/comments.ts</c>.
/// </summary>
/// <remarks>Metadata format (in markdown): <c>**author** · date · score</c>. The date is linked if a url is provided. The score is omitted if not provided.</remarks>
internal static class DefuddleComments
{
    /// <summary>
    /// Site identifiers used as the wrapper class alongside <c>post</c> / <c>comments</c>. <see cref="IsExtractorClass"/> keeps
    /// these classes alive through the attribute strip. Maps to <c>SITE_TOKENS</c>.
    /// </summary>
    public static readonly string[] SiteTokens =
    [
        "bluesky",
        "discourse",
        "github",
        "gmail",
        "hackernews",
        "linkedin",
        "lwn",
        "mastodon",
        "reddit",
        "threads",
        "twitter",
    ];

    private static readonly HashSet<string> s_siteTokenSet = new(
        SiteTokens,
        StringComparer.Ordinal
    );

    // The rest of the class vocabulary the extractors emit: the comment tree, the post wrappers in BuildContentHtml, plus
    // `post-text` (hackernews), `quoted-post` (BuildQuotedPost) and `x-article` (x-article, x-oembed).
    private static readonly Regex s_extractorClassToken = new(
        @"^(?:comments?|posts?|quoted-post|x-article)(?:-[\w-]+)?\z",
        RegexOptions.None,
        TimeSpan.FromSeconds(2)
    );

    /// <summary>
    /// Is this class token extractor-authored markup rather than something copied off the page? Used by the attribute strip to
    /// decide what survives. Maps to <c>isExtractorClass</c>.
    /// </summary>
    public static bool IsExtractorClass(string token) =>
        s_siteTokenSet.Contains(token)
        || s_extractorClassToken.IsMatch(token)
        || DefuddleTranscript.IsTranscriptClass(token);

    /// <summary>
    /// Builds the full content HTML for a post with an optional comments section. Maps to <c>buildContentHtml</c>.
    /// </summary>
    /// <param name="site">Site identifier for the wrapper class (for example <c>reddit</c>).</param>
    /// <param name="postContent">The main post body HTML.</param>
    /// <param name="comments">Pre-built comments HTML (from <see cref="BuildCommentTree"/>).</param>
    public static string BuildContentHtml(string site, string postContent, string? comments)
    {
        var commentsHtml = string.IsNullOrEmpty(comments)
            ? string.Empty
            : $"\n\t\t\t\t<hr>\n\t\t\t\t<div class=\"{site} comments\">\n\t\t\t\t\t<h2>Comments</h2>\n\t\t\t\t\t{comments}\n\t\t\t\t</div>\n\t\t\t";

        return (
            $"<article data-defuddle>\n\t\t\t<div class=\"{site} post\">\n\t\t\t\t<div class=\"post-content\">\n\t\t\t\t\t{postContent}\n\t\t\t\t</div>\n\t\t\t</div>\n\t\t\t{commentsHtml}\n\t\t</article>"
        );
    }

    /// <summary>
    /// Builds a nested comment tree from a flat list of comments with depth. Uses <c>&lt;blockquote&gt;</c> elements to
    /// represent the reply hierarchy. Maps to <c>buildCommentTree</c>.
    /// </summary>
    public static string BuildCommentTree(IEnumerable<CommentData> comments)
    {
        var parts = new List<string>();
        var blockquoteStack = new List<int>();

        foreach (var comment in comments)
        {
            var depth = comment.Depth ?? 0;

            if (depth == 0)
            {
                while (blockquoteStack.Count > 0)
                {
                    parts.Add("</blockquote>");
                    blockquoteStack.RemoveAt(blockquoteStack.Count - 1);
                }

                parts.Add("<blockquote>");
                blockquoteStack.Add(0);
            }
            else
            {
                var currentDepth =
                    blockquoteStack.Count > 0 ? blockquoteStack[blockquoteStack.Count - 1] : -1;
                if (depth < currentDepth)
                {
                    while (
                        blockquoteStack.Count > 0
                        && blockquoteStack[blockquoteStack.Count - 1] >= depth
                    )
                    {
                        parts.Add("</blockquote>");
                        blockquoteStack.RemoveAt(blockquoteStack.Count - 1);
                    }
                }

                // Open a new level if needed (handles both deeper nesting and reopening after closing, e.g. depth 2 → 1 → 1)
                var newCurrentDepth =
                    blockquoteStack.Count > 0 ? blockquoteStack[blockquoteStack.Count - 1] : -1;
                if (depth > newCurrentDepth)
                {
                    parts.Add("<blockquote>");
                    blockquoteStack.Add(depth);
                }
            }

            parts.Add(BuildComment(comment));
        }

        while (blockquoteStack.Count > 0)
        {
            parts.Add("</blockquote>");
            blockquoteStack.RemoveAt(blockquoteStack.Count - 1);
        }

        return string.Concat(parts);
    }

    /// <summary>
    /// Builds a single comment div with metadata and content. Metadata order: author · date · score. The date is wrapped in a
    /// link if a url is provided. The score is omitted if not provided. Maps to <c>buildComment</c>.
    /// </summary>
    public static string BuildComment(CommentData comment)
    {
        var author =
            $"<span class=\"comment-author\"><strong>{DefuddleDom.EscapeHtml(comment.Author)}</strong></span>";
        var safeUrl =
            !string.IsNullOrEmpty(comment.Url) && !DefuddleDom.IsDangerousUrl(comment.Url!)
                ? comment.Url!
                : string.Empty;
        var dateHtml =
            safeUrl.Length > 0
                ? $"<a href=\"{DefuddleDom.EscapeHtml(safeUrl)}\" class=\"comment-link\">{DefuddleDom.EscapeHtml(comment.Date)}</a>"
                : $"<span class=\"comment-date\">{DefuddleDom.EscapeHtml(comment.Date)}</span>";
        var scoreHtml = !string.IsNullOrEmpty(comment.Score)
            ? $" · <span class=\"comment-points\">{DefuddleDom.EscapeHtml(comment.Score!)}</span>"
            : string.Empty;

        return $"<div class=\"comment\">\n\t<div class=\"comment-metadata\">\n\t\t{author} · {dateHtml}{scoreHtml}\n\t</div>\n\t<div class=\"comment-content\">{comment.Content}</div>\n</div>";
    }

    /// <summary>
    /// Builds a quoted or reposted post blockquote. Used by Twitter (quote tweets) and LinkedIn (reposts with commentary).
    /// Maps to <c>buildQuotedPost</c>.
    /// </summary>
    public static string BuildQuotedPost(QuotedPostData post)
    {
        var header = string.Empty;
        if (!string.IsNullOrEmpty(post.Author))
        {
            header += $"<p><strong>{DefuddleDom.EscapeHtml(post.Author!)}</strong>";
            if (!string.IsNullOrEmpty(post.Date))
            {
                header += $" · {DefuddleDom.EscapeHtml(post.Date!)}";
            }

            header += "</p>";
        }

        var footer = string.Empty;
        if (!string.IsNullOrEmpty(post.Url))
        {
            var safeUrl = DefuddleDom.IsDangerousUrl(post.Url!) ? string.Empty : post.Url!;
            if (safeUrl.Length > 0)
            {
                footer =
                    $"\n<p><a href=\"{DefuddleDom.EscapeHtml(safeUrl)}\">{DefuddleDom.EscapeHtml(safeUrl)}</a></p>";
            }
        }

        return $"<blockquote class=\"quoted-post\">{header}{post.Content}{footer}</blockquote>";
    }
}
