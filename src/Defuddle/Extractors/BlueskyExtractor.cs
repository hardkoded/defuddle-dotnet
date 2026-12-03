// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

using System.Globalization;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using AngleSharp.Dom;

namespace Defuddle;

/// <summary>Extracts a Bluesky post, its thread and its replies. Maps to <c>BlueskyExtractor</c> in <c>defuddle/src/extractors/bluesky.ts</c>.</summary>
internal sealed class BlueskyExtractor : BaseExtractor
{
    private static readonly Regex s_handleFromTestId = Re(@"^postThreadItem-by-(.+)\z");
    private static readonly Regex s_avatarLabel = Re(@"^(.+)'s avatar\z");
    private static readonly Regex s_bidiMarkers = Re("[\u200E\u200F\u200B]");
    private static readonly Regex s_horizontalWhitespace = Re(@"[^\S\n]+");
    private static readonly Regex s_newlines = Re(@"\n+");
    private static readonly Regex s_whitespace = Re(@"\s+");

    private static Regex Re(string pattern) =>
        new(pattern, RegexOptions.None, TimeSpan.FromSeconds(2));

    private readonly IElement? _threadScreen;
    private readonly List<IElement> _postItems = [];

    public BlueskyExtractor(
        IDocument document,
        string url,
        IReadOnlyList<JsonNode?>? schemaOrgData,
        ExtractorOptions? options
    )
        : base(document, url, schemaOrgData, options)
    {
        _threadScreen = document.QuerySelector("[data-testid=\"postThreadScreen\"]");
        if (_threadScreen != null)
        {
            _postItems =
            [
                .. _threadScreen.QuerySelectorAll("[data-testid^=\"postThreadItem-by-\"]"),
            ];
        }
    }

    public override bool CanExtract() => _postItems.Count > 0;

    public override ExtractorResult Extract()
    {
        var mainHandle = GetHandle(_postItems[0]);

        // Classify posts: consecutive posts by the main author form the thread,
        // everything after the first post by a different person is a reply.
        var threadItems = new List<IElement>();
        var replyItems = new List<IElement>();
        var threadEnded = false;

        foreach (var item in _postItems)
        {
            var handle = GetHandle(item);
            if (!threadEnded && handle == mainHandle)
            {
                threadItems.Add(item);
            }
            else
            {
                threadEnded = true;
                replyItems.Add(item);
            }
        }

        var postParts = threadItems.Select(ExtractPostContent);
        var postContent = string.Join("\n<hr>\n", postParts);
        var comments =
            Options.IncludeReplies != IncludeReplies.None
                ? ExtractComments(replyItems)
                : string.Empty;
        var contentHtml = DefuddleComments.BuildContentHtml("bluesky", postContent, comments);

        var author = $"@{mainHandle}";
        var displayName = GetDisplayName(_postItems[0]);
        var description = CreateDescription(_postItems[0]);
        var published = GetPublishedDate();
        var title = PostTitle(displayName.Length > 0 ? displayName : author, "Bluesky");

        var variables = new Dictionary<string, string>
        {
            ["title"] = title,
            ["author"] = displayName.Length > 0 ? displayName : author,
            ["site"] = "Bluesky",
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
            ExtractedContent = new Dictionary<string, string> { ["postAuthor"] = mainHandle },
            Variables = variables,
        };
    }

    private string ExtractComments(List<IElement> replyItems)
    {
        if (replyItems.Count == 0)
        {
            return string.Empty;
        }

        var currentDepth = 0;
        var commentData = replyItems.Select(item =>
        {
            var handle = GetHandle(item);
            var displayName = GetDisplayName(item);
            var content = ExtractPostContent(item);
            var date = GetReplyDate(item);
            var permalink = GetPermalink(item);

            // Thread connector line in the top spacer area indicates this
            // post is a reply to the one above it (increment depth).
            // No connector = new top-level reply (reset to 0).
            if (HasTopConnector(item))
            {
                currentDepth++;
            }
            else
            {
                currentDepth = 0;
            }

            return new CommentData
            {
                Author = displayName.Length > 0 ? $"{displayName} @{handle}" : $"@{handle}",
                Date = date,
                Content = content,
                Depth = currentDepth,
                Url = permalink.Length > 0 ? permalink : null,
            };
        });

        // Materialized in order, so the depth above is computed top to bottom.
        return DefuddleComments.BuildCommentTree(commentData.ToList());
    }

    private static bool HasTopConnector(IElement item)
    {
        // The first child of a reply is the connector area (height: 12px).
        // If it contains a 2px-wide div with a background-color, there's a
        // thread line connecting this post to the one above.
        var connector = item.Children.FirstOrDefault();
        if (connector == null)
        {
            return false;
        }

        foreach (var div in connector.QuerySelectorAll("div"))
        {
            var style = div.GetAttribute("style") ?? string.Empty;
            if (
                style.Contains("width: 2px", StringComparison.Ordinal)
                && style.Contains("background-color", StringComparison.Ordinal)
            )
            {
                return true;
            }
        }

        return false;
    }

    private static string GetHandle(IElement item)
    {
        var testId = item.GetAttribute("data-testid") ?? string.Empty;
        var match = s_handleFromTestId.Match(testId);
        return match.Success ? match.Groups[1].Value : string.Empty;
    }

    private static string GetDisplayName(IElement item)
    {
        // Root post: avatar link has aria-label="{name}'s avatar"
        var avatarLink = item.QuerySelector("a[aria-label*=\"avatar\"]");
        if (avatarLink != null)
        {
            var label = avatarLink.GetAttribute("aria-label") ?? string.Empty;
            var match = s_avatarLabel.Match(label);
            if (match.Success)
            {
                return match.Groups[1].Value;
            }
        }

        // Reply posts: first link to profile with text content
        foreach (var link in item.QuerySelectorAll("a[href^=\"/profile/\"]"))
        {
            var text = link.TextContent.TrimJs();
            if (
                text.Length > 0
                && !text.StartsWith("@", StringComparison.Ordinal)
                && !text.Contains("avatar", StringComparison.Ordinal)
                && text.IndexOf('·') < 0
            )
            {
                return text;
            }
        }

        return string.Empty;
    }

    private string GetPublishedDate()
    {
        // Try twitter:value1 meta tag first (ISO date for root post)
        var metaTag = Document.QuerySelector("meta[name=\"twitter:value1\"]");
        if (metaTag != null)
        {
            try
            {
                return DefuddleDom.ToIsoDateString(metaTag.GetAttribute("content") ?? string.Empty);
            }
            catch (FormatException)
            {
                // fall through
            }
        }

        return string.Empty;
    }

    private static string GetReplyDate(IElement item)
    {
        var timeLink = item.QuerySelector("a[href*=\"/post/\"]");
        if (timeLink == null)
        {
            return string.Empty;
        }

        // aria-label format: "March 27, 2026 at 8:35 AM"
        var label = timeLink.GetAttribute("aria-label") ?? string.Empty;
        if (label.Length == 0)
        {
            return string.Empty;
        }

        // Remove " at " so the date can be parsed as "March 27, 2026 8:35 AM"
        if (
            DateTime.TryParse(
                label.Replace(" at ", " "),
                CultureInfo.InvariantCulture,
                DateTimeStyles.AssumeLocal,
                out var parsed
            )
        )
        {
            return parsed.ToUniversalTime().ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        }

        return string.Empty;
    }

    private static string GetPermalink(IElement item)
    {
        var link = item.QuerySelector("a[href*=\"/post/\"]");
        if (link == null)
        {
            return string.Empty;
        }

        var href = link.GetAttribute("href") ?? string.Empty;
        return href.StartsWith("http", StringComparison.Ordinal) ? href : $"https://bsky.app{href}";
    }

    private string ExtractPostContent(IElement item)
    {
        var parts = new List<string>();

        // Extract text from data-word-wrap div
        var textDiv = item.QuerySelector("div[data-word-wrap=\"1\"]");
        if (textDiv != null)
        {
            var text = CleanText(textDiv);
            if (text.Length > 0)
            {
                parts.Add(text);
            }
        }

        // Extract images
        var images = ExtractImages(item);
        if (images.Length > 0)
        {
            parts.Add(images);
        }

        // Extract link card
        var card = ExtractLinkCard(item);
        if (card.Length > 0)
        {
            parts.Add(card);
        }

        // Extract quoted post
        var quoted = ExtractQuotedPost(item);
        if (quoted.Length > 0)
        {
            parts.Add(quoted);
        }

        return string.Join("\n", parts);
    }

    private string CleanText(IElement textDiv)
    {
        var clone = (IElement)textDiv.Clone(true);

        // Clean up mention links: convert DID-based hrefs to readable URLs
        foreach (var link in clone.QuerySelectorAll("a[href*=\"/profile/\"]").ToList())
        {
            var text = link.TextContent.TrimJs();
            var href = link.GetAttribute("href") ?? string.Empty;

            if (text.StartsWith("@", StringComparison.Ordinal))
            {
                var handle = text.Substring(1);
                var cleanLink = Document.CreateElement("a");
                cleanLink.SetAttribute("href", $"https://bsky.app/profile/{handle}");
                cleanLink.TextContent = text;
                link.Replace(cleanLink);
            }
            else if (href.StartsWith("/profile/", StringComparison.Ordinal))
            {
                link.SetAttribute("href", $"https://bsky.app{href}");
            }
        }

        // Clean external links: ensure absolute URLs
        foreach (var link in clone.QuerySelectorAll("a[href^=\"http\"]").ToList())
        {
            // Strip obfuscated classes but keep href and text
            var href = link.GetAttribute("href") ?? string.Empty;
            var text = link.TextContent.TrimJs();
            var cleanLink = Document.CreateElement("a");
            cleanLink.SetAttribute("href", href);
            cleanLink.TextContent = text;
            link.Replace(cleanLink);
        }

        // Unwrap all spans and divs (keep content)
        foreach (var el in clone.QuerySelectorAll("span, div").ToList())
        {
            DefuddleDom.ReplaceWithChildren(el);
        }

        // Remove Unicode bidi markers that Bluesky adds around handles
        var html = clone.InnerHtml;
        if (html.Length == 0)
        {
            html = clone.TextContent;
        }

        html = s_bidiMarkers.Replace(html.TrimJs(), string.Empty);

        // Collapse whitespace but preserve newlines for paragraph splitting
        html = s_horizontalWhitespace.Replace(html, " ").TrimJs();
        if (html.Length == 0)
        {
            return string.Empty;
        }

        // Split on newlines for paragraphs
        var paragraphs = s_newlines.Split(html).Select(p => p.TrimJs()).Where(p => p.Length > 0);

        return string.Join("\n", paragraphs.Select(p => $"<p>{p}</p>"));
    }

    private static string ExtractImages(IElement item)
    {
        var images = new List<string>();

        // Content images use feed_thumbnail/feed_fullsize CDN paths.
        // Avatar images use avatar_thumbnail, so skip those.
        foreach (
            var img in item.QuerySelectorAll(
                "img[src*=\"/feed_thumbnail/\"], img[src*=\"/feed_fullsize/\"]"
            )
        )
        {
            var src = img.GetAttribute("src") ?? string.Empty;
            if (src.Length == 0)
            {
                continue;
            }

            var fullSrc = src.Replace("/feed_thumbnail/", "/feed_fullsize/");
            images.Add($"<img src=\"{DefuddleDom.EscapeHtml(fullSrc)}\" alt=\"\" />");
        }

        return string.Join("\n", images);
    }

    private static string ExtractLinkCard(IElement item)
    {
        // Link cards are <a> elements with an aria-label (the title) containing
        // a bordered container with image + title + domain
        foreach (var link in item.QuerySelectorAll("a[aria-label][href^=\"http\"]"))
        {
            // Skip if this is a simple inline link (no bordered container)
            if (link.QuerySelector("div[style*=\"border\"]") == null)
            {
                continue;
            }

            var href = link.GetAttribute("href") ?? string.Empty;
            var title = link.GetAttribute("aria-label") ?? string.Empty;
            var img = link.QuerySelector("img");

            if (title.Length > 0)
            {
                var html = string.Empty;
                if (img != null)
                {
                    var src = img.GetAttribute("src") ?? string.Empty;
                    html +=
                        $"<a href=\"{DefuddleDom.EscapeHtml(href)}\"><img src=\"{DefuddleDom.EscapeHtml(src)}\" alt=\"{DefuddleDom.EscapeHtml(title)}\" /></a>\n";
                }

                html +=
                    $"<p><a href=\"{DefuddleDom.EscapeHtml(href)}\">{DefuddleDom.EscapeHtml(title)}</a></p>";
                return html;
            }
        }

        return string.Empty;
    }

    private string ExtractQuotedPost(IElement item)
    {
        // Quoted posts appear as embedded post cards: look for a nested
        // postThreadItem or a container with profile links and post text
        // that isn't the item's own content
        foreach (var embed in item.QuerySelectorAll("[data-testid^=\"postThreadItem-by-\"]"))
        {
            if (embed == item)
            {
                continue;
            }

            var handle = GetHandle(embed);
            var displayName = GetDisplayName(embed);
            var textDiv = embed.QuerySelector("div[data-word-wrap=\"1\"]");
            var text = textDiv != null ? CleanText(textDiv) : string.Empty;

            return DefuddleComments.BuildQuotedPost(
                new QuotedPostData
                {
                    Author = displayName.Length > 0 ? $"{displayName} @{handle}" : $"@{handle}",
                    Content = text,
                }
            );
        }

        return string.Empty;
    }

    private static string CreateDescription(IElement item)
    {
        var textDiv = item.QuerySelector("div[data-word-wrap=\"1\"]");
        if (textDiv == null)
        {
            return string.Empty;
        }

        var text = s_bidiMarkers.Replace(textDiv.TextContent, string.Empty).TrimJs();
        return s_whitespace.Replace(text.Length > 140 ? text.Substring(0, 140) : text, " ");
    }
}
