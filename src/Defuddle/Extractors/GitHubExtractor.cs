// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

using System.Globalization;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using AngleSharp.Dom;

namespace Defuddle;

/// <summary>Extracts GitHub issues and pull requests. Maps to <c>GitHubExtractor</c> in <c>defuddle/src/extractors/github.ts</c>.</summary>
internal sealed class GitHubExtractor : BaseExtractor
{
    private static readonly TimeSpan s_timeout = TimeSpan.FromSeconds(2);

    private static readonly Regex s_issueUrl = new(@"/issues/\d+", RegexOptions.None, s_timeout);
    private static readonly Regex s_pullUrl = new(@"/pull/\d+", RegexOptions.None, s_timeout);
    private static readonly Regex s_numberUrl = new(
        @"/(issues|pull)/(\d+)",
        RegexOptions.None,
        s_timeout
    );
    private static readonly Regex s_repoUrl = new(
        @"github\.com/([^/]+)/([^/]+)",
        RegexOptions.None,
        s_timeout
    );
    private static readonly Regex s_repoTitle = new(
        @"([^/\s]+)/([^/\s]+)",
        RegexOptions.None,
        s_timeout
    );
    private static readonly Regex s_hrefUser = new(
        @"github\.com/([^/?#]+)",
        RegexOptions.None,
        s_timeout
    );
    private static readonly Regex s_titleNumber = new(@"#(\d+)", RegexOptions.None, s_timeout);
    private static readonly Regex s_highlightLang = new(
        @"highlight-source-(\w+)",
        RegexOptions.ECMAScript,
        s_timeout
    );
    private static readonly Regex s_whitespace = new(@"\s+", RegexOptions.None, s_timeout);

    private readonly bool _isIssue;
    private readonly bool _isPR;

    public GitHubExtractor(
        IDocument document,
        string url,
        IReadOnlyList<JsonNode?>? schemaOrgData,
        ExtractorOptions? options
    )
        : base(document, url, schemaOrgData, options)
    {
        _isIssue = s_issueUrl.IsMatch(url);
        _isPR = s_pullUrl.IsMatch(url);
    }

    public override bool CanExtract()
    {
        string[] githubIndicators =
        [
            "meta[name=\"expected-hostname\"][content=\"github.com\"]",
            "meta[name=\"octolytics-url\"]",
            "meta[name=\"github-keyboard-shortcuts\"]",
            ".js-header-wrapper",
            "#js-repo-pjax-container",
        ];

        if (!githubIndicators.Any(selector => Document.QuerySelector(selector) != null))
        {
            return false;
        }

        if (_isIssue)
        {
            return new[]
            {
                "[data-testid=\"issue-metadata-sticky\"]",
                "[data-testid=\"issue-title\"]",
            }.Any(selector => Document.QuerySelector(selector) != null);
        }

        if (_isPR)
        {
            return new[]
            {
                ".pull-discussion-timeline",
                ".discussion-timeline",
                ".gh-header-title",
                ".js-issue-title",
            }.Any(selector => Document.QuerySelector(selector) != null);
        }

        return false;
    }

    public override ExtractorResult Extract()
    {
        var (owner, repo) = ExtractRepoInfo();
        var number = ExtractNumber();
        var type = _isPR ? "pull" : "issue";
        var prBody = _isPR ? GetPRBody() : null;
        var (postContent, author, published) = _isPR ? GetPRContent(prBody) : GetIssueContent();
        var comments =
            Options.IncludeReplies != IncludeReplies.None
                ? (_isPR ? ExtractPRComments(prBody) : ExtractComments())
                : string.Empty;

        var contentHtml = CreateContentHtml(postContent, comments);

        return new ExtractorResult
        {
            Content = contentHtml,
            ContentHtml = contentHtml,
            ExtractedContent = new Dictionary<string, string>
            {
                ["type"] = type,
                ["number"] = number,
                ["repository"] = repo,
                ["owner"] = owner,
            },
            Variables = new Dictionary<string, string>
            {
                ["title"] = Document.Title ?? string.Empty,
                ["author"] = author,
                ["published"] = published,
                ["site"] = $"GitHub - {owner}/{repo}",
                ["description"] = CreateDescription(contentHtml),
            },
        };
    }

    private static string FormatDate(string timestamp)
    {
        // Upstream: new Date(timestamp).toISOString().split('T')[0]
        if (timestamp.Length == 0)
        {
            return string.Empty;
        }

        return DateTimeOffset.TryParse(
            timestamp,
            CultureInfo.InvariantCulture,
            DateTimeStyles.AssumeUniversal,
            out var parsed
        )
            ? parsed.UtcDateTime.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
            : string.Empty;
    }

    private static string ExtractAuthor(IElement container, string[] selectors)
    {
        foreach (var selector in selectors)
        {
            var authorLink = container.QuerySelector(selector);
            if (authorLink == null)
            {
                continue;
            }

            var href = authorLink.GetAttribute("href");
            if (string.IsNullOrEmpty(href))
            {
                continue;
            }

            if (href!.StartsWith("/", StringComparison.Ordinal))
            {
                return href.Substring(1);
            }

            if (href.Contains("github.com/", StringComparison.Ordinal))
            {
                var match = s_hrefUser.Match(href);
                if (match.Success && match.Groups[1].Length > 0)
                {
                    return match.Groups[1].Value;
                }
            }
        }

        return "Unknown";
    }

    private string CreateContentHtml(string postContent, string comments) =>
        DefuddleComments.BuildContentHtml("github", postContent, comments);

    private (string Content, string Author, string Published) GetIssueContent()
    {
        var issueContainer = Document.QuerySelector(
            "[data-testid=\"issue-viewer-issue-container\"]"
        );
        if (issueContainer == null)
        {
            return (string.Empty, string.Empty, string.Empty);
        }

        var author = ExtractAuthor(
            issueContainer,
            [
                "a[data-testid=\"issue-body-header-author\"]",
                ".IssueBodyHeaderAuthor-module__authorLoginLink--_S7aT",
                ".ActivityHeader-module__AuthorLink--iofTU",
                "a[href*=\"/users/\"][data-hovercard-url*=\"/users/\"]",
                "a[aria-label*=\"profile\"]",
            ]
        );

        var published = Datetime(issueContainer.QuerySelector("relative-time"));
        var issueBodyElement = issueContainer.QuerySelector(
            "[data-testid=\"issue-body-viewer\"] .markdown-body"
        );
        if (issueBodyElement == null)
        {
            return (string.Empty, author, published);
        }

        return (CleanBodyContent(issueBodyElement), author, published);
    }

    private string ExtractComments()
    {
        var commentElements = Document.QuerySelectorAll("[data-wrapper-timeline-id]");
        var processedComments = new HashSet<string>(StringComparer.Ordinal);
        var commentData = new List<CommentData>();

        foreach (var commentElement in commentElements)
        {
            var commentContainer = commentElement.QuerySelector(".react-issue-comment");
            if (commentContainer == null)
            {
                continue;
            }

            var commentId = commentElement.GetAttribute("data-wrapper-timeline-id");
            if (string.IsNullOrEmpty(commentId) || !processedComments.Add(commentId!))
            {
                continue;
            }

            var author = ExtractAuthor(
                commentContainer,
                [
                    ".ActivityHeader-module__AuthorLink--iofTU",
                    "a[data-testid=\"avatar-link\"]",
                    "a[href^=\"/\"][data-hovercard-url*=\"/users/\"]",
                ]
            );

            var date = FormatDate(Datetime(commentContainer.QuerySelector("relative-time")));
            var bodyElement = commentContainer.QuerySelector(".markdown-body");
            if (bodyElement == null)
            {
                continue;
            }

            var bodyContent = CleanBodyContent(bodyElement);
            if (bodyContent.Length == 0)
            {
                continue;
            }

            commentData.Add(
                new CommentData
                {
                    Author = author,
                    Date = date,
                    Content = bodyContent,
                }
            );
        }

        return DefuddleComments.BuildCommentTree(commentData);
    }

    private IElement? GetPRBody() =>
        // PR body is in [id^="pullrequest-"] or the first .timeline-comment
        Document.QuerySelector("[id^=\"pullrequest-\"]")
        ?? Document.QuerySelector(".timeline-comment");

    private (string Content, string Author, string Published) GetPRContent(IElement? prBody)
    {
        var bodyEl = prBody?.QuerySelector(".comment-body.markdown-body")
            ?? Document.QuerySelector(".comment-body.markdown-body");
        var content = bodyEl != null ? CleanBodyContent(bodyEl) : string.Empty;

        var authorEl = prBody?.QuerySelector(".author")
            ?? Document.QuerySelector(".gh-header-meta .author");
        var author = authorEl?.TextContent?.Trim() ?? string.Empty;

        var published = Datetime(prBody?.QuerySelector("relative-time"));
        return (content, author, published);
    }

    private string ExtractPRComments(IElement? prBody)
    {
        // Find all comment containers: regular comments (.timeline-comment)
        // and code review comments (.review-comment)
        var allComments = Document.QuerySelectorAll(".timeline-comment, .review-comment");
        var commentData = new List<CommentData>();

        foreach (var comment in allComments)
        {
            // Skip the PR description
            if (prBody != null && (comment == prBody || prBody.Contains(comment)))
            {
                continue;
            }

            var author = comment.QuerySelector(".author")?.TextContent?.Trim() ?? string.Empty;
            var date = FormatDate(Datetime(comment.QuerySelector("relative-time")));
            var bodyEl = comment.QuerySelector(".comment-body.markdown-body");
            if (bodyEl == null)
            {
                continue;
            }

            var bodyContent = CleanBodyContent(bodyEl);
            if (bodyContent.Length == 0)
            {
                continue;
            }

            commentData.Add(
                new CommentData
                {
                    Author = author,
                    Date = date,
                    Content = bodyContent,
                }
            );
        }

        return DefuddleComments.BuildCommentTree(commentData);
    }

    private static string Datetime(IElement? element) =>
        element?.GetAttribute("datetime") ?? string.Empty;

    private string CleanBodyContent(IElement bodyElement)
    {
        var cleanBody = (IElement)bodyElement.Clone(true);
        foreach (
            var el in cleanBody.QuerySelectorAll(
                "button, [data-testid*=\"button\"], [data-testid*=\"menu\"]"
            )
        )
        {
            el.Remove();
        }

        foreach (
            var el in cleanBody.QuerySelectorAll(".js-clipboard-copy, .zeroclipboard-container")
        )
        {
            el.Remove();
        }

        // Convert GitHub's highlighted code blocks to standard <pre><code>
        // GitHub uses <div class="highlight highlight-source-{lang}"><pre>spans...</pre></div>
        // The <pre> has no <code> child, which breaks markdown conversion.
        foreach (
            var pre in cleanBody.QuerySelectorAll(
                "div.highlight[class*=\"highlight-source-\"] pre, div.highlight pre"
            )
        )
        {
            var wrapper = pre.ParentElement;
            if (wrapper == null)
            {
                continue;
            }

            // Extract language from wrapper class (e.g. "highlight-source-ts")
            var langMatch = s_highlightLang.Match(wrapper.ClassName ?? string.Empty);
            var lang = langMatch.Success ? langMatch.Groups[1].Value : string.Empty;

            // Use data-snippet-clipboard-copy-content if available (clean text),
            // otherwise fall back to textContent
            var snippet = wrapper.GetAttribute("data-snippet-clipboard-copy-content");
            var content = !string.IsNullOrEmpty(snippet)
                ? snippet!
                : pre.TextContent ?? string.Empty;

            var code = Document.CreateElement("code");
            if (lang.Length > 0)
            {
                code.SetAttribute("class", $"language-{lang}");
                code.SetAttribute("data-lang", lang);
            }

            code.TextContent = content;
            var newPre = Document.CreateElement("pre");
            newPre.AppendChild(code);
            wrapper.Replace(newPre);
        }

        return cleanBody.InnerHtml.Trim();
    }

    private string ExtractNumber()
    {
        // Try URL first (most reliable)
        var urlMatch = s_numberUrl.Match(Url);
        if (urlMatch.Success)
        {
            return urlMatch.Groups[2].Value;
        }

        // Fallback to HTML extraction
        var titleMatch = s_titleNumber.Match(
            Document.QuerySelector("h1")?.TextContent ?? string.Empty
        );
        return titleMatch.Success ? titleMatch.Groups[1].Value : string.Empty;
    }

    private (string Owner, string Repo) ExtractRepoInfo()
    {
        // Try URL first (most reliable)
        var urlMatch = s_repoUrl.Match(Url);
        if (urlMatch.Success)
        {
            return (urlMatch.Groups[1].Value, urlMatch.Groups[2].Value);
        }

        // Fallback to HTML extraction
        var titleMatch = s_repoTitle.Match(Document.Title ?? string.Empty);
        return titleMatch.Success
            ? (titleMatch.Groups[1].Value, titleMatch.Groups[2].Value)
            : (string.Empty, string.Empty);
    }

    private string CreateDescription(string content)
    {
        if (content.Length == 0)
        {
            return string.Empty;
        }

        var tempDiv = Document.CreateElement("div");
        tempDiv.InnerHtml = content;
        var text = tempDiv.TextContent?.Trim() ?? string.Empty;
        if (text.Length > 140)
        {
            text = text.Substring(0, 140);
        }

        return s_whitespace.Replace(text, " ");
    }
}
