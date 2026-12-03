// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using AngleSharp.Dom;

namespace Defuddle;

/// <summary>Extracts a LinkedIn post and its comments. Maps to <c>LinkedInExtractor</c> in <c>defuddle/src/extractors/linkedin.ts</c>.</summary>
internal sealed class LinkedInExtractor : BaseExtractor
{
    private const string QuotedWrapperSelector = ".feed-shared-update-v2__update-content-wrapper";
    private const string CommentarySelector =
        ".update-components-text.update-components-update-v2__commentary";

    private static readonly Regex s_comment = Re(@"<!--[^\n\r\u2028\u2029]*?-->");
    private static readonly Regex s_paragraphSplit = Re(@"(?:<br\s*/?>\s*){2,}|\n{2,}");
    private static readonly Regex s_lineBreak = Re(@"<br\s*/?>");
    private static readonly Regex s_dateToken = Re(@"^([0-9]+[A-Za-z0-9_]+)");
    private static readonly Regex s_whitespace = Re(@"\s+");

    private static Regex Re(string pattern) =>
        new(pattern, RegexOptions.None, TimeSpan.FromSeconds(2));

    private readonly IElement? _postArticle;

    public LinkedInExtractor(
        IDocument document,
        string url,
        IReadOnlyList<JsonNode?>? schemaOrgData,
        ExtractorOptions? options
    )
        : base(document, url, schemaOrgData, options)
    {
        _postArticle = document.QuerySelector("[role=\"article\"].feed-shared-update-v2");
    }

    public override bool CanExtract() => _postArticle != null;

    public override ExtractorResult Extract()
    {
        var postContent = GetPostContent();
        var comments =
            Options.IncludeReplies != IncludeReplies.None ? ExtractComments() : string.Empty;
        var contentHtml = DefuddleComments.BuildContentHtml("linkedin", postContent, comments);

        var author = GetAuthorName();
        var description = CreateDescription();

        return new ExtractorResult
        {
            Content = contentHtml,
            ContentHtml = contentHtml,
            ExtractedContent = new Dictionary<string, string>
            {
                ["postUrn"] = _postArticle?.GetAttribute("data-urn") ?? string.Empty,
            },
            Variables = new Dictionary<string, string>
            {
                ["title"] = PostTitle(author, "LinkedIn"),
                ["author"] = author,
                ["site"] = "LinkedIn",
                ["description"] = description,
            },
        };
    }

    private string GetPostContent()
    {
        if (_postArticle == null)
        {
            return string.Empty;
        }

        // Get the main post text, only from the top-level commentary,
        // not from a quoted/reposted post nested inside
        var quotedWrapper = _postArticle.QuerySelector(QuotedWrapperSelector);
        var textEl = _postArticle.QuerySelector(CommentarySelector);
        var text =
            textEl != null && (quotedWrapper == null || !quotedWrapper.Contains(textEl))
                ? CleanTextContent(textEl)
                : string.Empty;

        var images = ExtractImages();
        var video = ExtractVideo();
        var quotedPost = ExtractQuotedPost(quotedWrapper);

        var html = string.Empty;
        if (text.Length > 0)
        {
            html += text;
        }

        if (images.Length > 0)
        {
            html += $"\n{images}";
        }

        if (video.Length > 0)
        {
            html += $"\n{video}";
        }

        if (quotedPost.Length > 0)
        {
            html += $"\n{quotedPost}";
        }

        return html;
    }

    /// <summary>Gets visible text from an element, stripping screen-reader duplicates and optionally additional selectors (for example badges).</summary>
    private static string GetVisibleText(IElement el, string? alsoRemove = null)
    {
        var clone = (IElement)el.Clone(true);
        var selector = alsoRemove != null ? $".visually-hidden, {alsoRemove}" : ".visually-hidden";
        foreach (var e in clone.QuerySelectorAll(selector).ToList())
        {
            e.Remove();
        }

        return clone.TextContent.TrimJs();
    }

    private string CleanTextContent(IElement el)
    {
        var clone = (IElement)el.Clone(true);

        // Remove screen-reader-only duplicates and UI elements
        foreach (
            var e in clone
                .QuerySelectorAll(
                    ".visually-hidden, .feed-shared-inline-show-more-text__see-more-less-toggle"
                )
                .ToList()
        )
        {
            e.Remove();
        }

        // Clean up links: keep href and text, strip LinkedIn's internal attributes
        foreach (var link in clone.QuerySelectorAll("a").ToList())
        {
            var href = link.GetAttribute("href") ?? string.Empty;
            var text = link.TextContent.TrimJs();
            if (href.Length > 0 && text.Length > 0)
            {
                var cleanLink = Document.CreateElement("a");
                cleanLink.SetAttribute("href", href);
                cleanLink.TextContent = text;
                link.Replace(cleanLink);
            }
            else
            {
                link.Replace(Document.CreateTextNode(link.TextContent));
            }
        }

        // Unwrap all spans and divs (keep their content)
        foreach (var e in clone.QuerySelectorAll("span, div").ToList())
        {
            DefuddleDom.ReplaceWithChildren(e);
        }

        var html = DefuddleDom.SerializeHtml(clone).TrimJs();

        // Strip HTML comments
        html = s_comment.Replace(html, string.Empty);

        // Split on double <br> or double newline for paragraphs
        var paragraphs = s_paragraphSplit
            .Split(html)
            .Select(p => s_whitespace.Replace(s_lineBreak.Replace(p, " "), " ").TrimJs())
            .Where(p => p.Length > 0);

        return string.Join("\n", paragraphs.Select(p => $"<p>{p}</p>"));
    }

    private string ExtractQuotedPost(IElement? wrapper)
    {
        if (wrapper == null)
        {
            return string.Empty;
        }

        var actorTitle = wrapper.QuerySelector(".update-components-actor__title");
        var authorName =
            actorTitle != null
                ? GetVisibleText(
                    actorTitle,
                    ".update-components-actor__supplementary-actor-info, .text-view-model__verified-icon"
                )
                : string.Empty;

        // Get date from sub-description (e.g. "1w • 🌐")
        var subDesc = wrapper.QuerySelector(".update-components-actor__sub-description");
        var date = string.Empty;
        if (subDesc != null)
        {
            var visible = subDesc.QuerySelector("[aria-hidden=\"true\"]");
            var raw = (visible ?? subDesc).TextContent.TrimJs();
            var match = s_dateToken.Match(raw);
            date = match.Success ? match.Groups[1].Value : string.Empty;
        }

        var textEl = wrapper.QuerySelector(CommentarySelector);
        var content = textEl != null ? CleanTextContent(textEl) : string.Empty;

        var linkEl = wrapper.QuerySelector(
            "a.update-components-mini-update-v2__link-to-details-page"
        );
        var postUrl = linkEl?.GetAttribute("href") ?? string.Empty;
        var url = string.Empty;
        if (postUrl.Length > 0)
        {
            var absolute = postUrl.StartsWith("http", StringComparison.Ordinal)
                ? postUrl
                : $"https://www.linkedin.com{postUrl}";
            url = absolute.Split('?')[0];
        }

        return DefuddleComments.BuildQuotedPost(
            new QuotedPostData
            {
                Author = authorName.Length > 0 ? authorName : null,
                Date = date.Length > 0 ? date : null,
                Content = content,
                Url = url.Length > 0 ? url : null,
            }
        );
    }

    private string ExtractImages()
    {
        if (_postArticle == null)
        {
            return string.Empty;
        }

        var images = new List<string>();
        foreach (
            var img in _postArticle.QuerySelectorAll(
                ".update-components-image img, .feed-shared-image img"
            )
        )
        {
            var src = img.GetAttribute("src") ?? string.Empty;
            var alt = img.GetAttribute("alt") ?? string.Empty;
            if (
                src.Length > 0
                && !src.Contains("profile-displayphoto", StringComparison.Ordinal)
                && !src.Contains("avm-avatar", StringComparison.Ordinal)
            )
            {
                images.Add(
                    $"<img src=\"{DefuddleDom.EscapeHtml(src)}\" alt=\"{DefuddleDom.EscapeHtml(alt)}\" />"
                );
            }
        }

        return string.Join("\n", images);
    }

    private string ExtractVideo()
    {
        var video = _postArticle?.QuerySelector(".update-components-linkedin-video video[poster]");
        if (video == null)
        {
            return string.Empty;
        }

        var poster = video.GetAttribute("poster") ?? string.Empty;
        return $"<img src=\"{DefuddleDom.EscapeHtml(poster)}\" alt=\"Video thumbnail\" />";
    }

    private string ExtractComments()
    {
        if (_postArticle == null)
        {
            return string.Empty;
        }

        var commentData = new List<CommentData>();
        var topLevelComments = _postArticle.QuerySelectorAll(
            "article.comments-comment-entity:not(.comments-comment-entity--reply)"
        );

        foreach (var comment in topLevelComments)
        {
            var data = ExtractCommentData(comment, 0);
            if (data != null)
            {
                commentData.Add(data);
            }

            var replies = comment.QuerySelectorAll(
                ".comments-replies-list article.comments-comment-entity--reply"
            );
            foreach (var reply in replies)
            {
                var replyData = ExtractCommentData(reply, 1);
                if (replyData != null)
                {
                    commentData.Add(replyData);
                }
            }
        }

        return commentData.Count > 0
            ? DefuddleComments.BuildCommentTree(commentData)
            : string.Empty;
    }

    private CommentData? ExtractCommentData(IElement comment, int depth)
    {
        var author = comment
            .QuerySelector(".comments-comment-meta__description-title")
            ?.TextContent.TrimJs()
            ?? string.Empty;
        if (author.Length == 0)
        {
            return null;
        }

        var textEl = comment.QuerySelector(
            ".comments-comment-entity__content .update-components-text"
        );
        var content = textEl != null ? CleanTextContent(textEl) : string.Empty;

        var date = comment.QuerySelector("time.comments-comment-meta__data")?.TextContent.TrimJs()
            ?? string.Empty;

        var profileLink = comment.QuerySelector("a.comments-comment-meta__description-container");
        var profileHref = profileLink?.GetAttribute("href")?.Split('?')[0] ?? string.Empty;
        var url = string.Empty;
        if (profileHref.Length > 0)
        {
            url = profileHref.StartsWith("http", StringComparison.Ordinal)
                ? profileHref
                : $"https://www.linkedin.com{profileHref}";
        }

        var reactions = comment
            .QuerySelector(".comments-comment-social-bar__reactions-count--cr span.v-align-middle")
            ?.TextContent.TrimJs()
            ?? string.Empty;

        return new CommentData
        {
            Author = author,
            Date = date,
            Content = content,
            Depth = depth,
            Score = reactions.Length > 0 ? $"{reactions} reactions" : null,
            Url = url.Length > 0 ? url : null,
        };
    }

    private string GetAuthorName()
    {
        var nameEl = _postArticle?.QuerySelector(".update-components-actor__title");
        if (nameEl == null)
        {
            return string.Empty;
        }

        return GetVisibleText(
            nameEl,
            ".text-view-model__verified-icon, .update-components-actor__supplementary-actor-info"
        );
    }

    private string CreateDescription()
    {
        if (_postArticle == null)
        {
            return string.Empty;
        }

        // Skip text inside quoted posts, same as GetPostContent
        var quotedWrapper = _postArticle.QuerySelector(QuotedWrapperSelector);
        var textEl = _postArticle.QuerySelector(CommentarySelector);
        if (textEl == null || (quotedWrapper != null && quotedWrapper.Contains(textEl)))
        {
            return string.Empty;
        }

        var text = GetVisibleText(textEl);
        return s_whitespace.Replace(text.Length > 140 ? text.Substring(0, 140) : text, " ");
    }
}
