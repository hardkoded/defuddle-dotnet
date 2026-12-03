// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

using System.Globalization;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using AngleSharp.Dom;

namespace Defuddle;

/// <summary>Extracts Mastodon posts, threads and replies. Maps to <c>MastodonExtractor</c> in <c>defuddle/src/extractors/mastodon.ts</c>.</summary>
internal sealed class MastodonExtractor : BaseExtractor
{
    private static readonly Regex s_whitespace = new(
        @"\s+",
        RegexOptions.None,
        TimeSpan.FromSeconds(2)
    );

    private readonly IElement? _mainPost;
    private readonly List<IElement> _replyStatuses;

    public MastodonExtractor(
        IDocument document,
        string url,
        IReadOnlyList<JsonNode?>? schemaOrgData,
        ExtractorOptions? options
    )
        : base(document, url, schemaOrgData, options)
    {
        _mainPost = document.QuerySelector(".detailed-status__wrapper");
        _replyStatuses = document
            .QuerySelectorAll(".status__wrapper")
            .Where(w => w.QuerySelector(".status[data-id]") != null)
            .ToList();
    }

    public override bool CanExtract()
    {
        if (_mainPost == null)
        {
            return false;
        }

        if (Document.GetElementById("mastodon") != null)
        {
            return true;
        }

        var initialState = Document.QuerySelector("script#initial-state");
        if (initialState != null)
        {
            var text = initialState.TextContent;
            if (
                text.Contains("mastodon/mastodon", StringComparison.Ordinal)
                || text.Contains("\"mastodon\"", StringComparison.Ordinal)
            )
            {
                return true;
            }
        }

        return Document
            .QuerySelectorAll("link[rel=\"stylesheet\"]")
            .Any(link =>
                (link.GetAttribute("href") ?? string.Empty).Contains(
                    "mastodon",
                    StringComparison.Ordinal
                )
            );
    }

    public override ExtractorResult Extract()
    {
        var mainFullHandle = GetFullHandle(_mainPost!);
        var mainHandle = mainFullHandle.Split('@')[0];
        var displayName = GetDisplayName(_mainPost!);

        // Classify replies: consecutive self-replies at the start form the thread
        var threadItems = new List<IElement>();
        var replyItems = new List<IElement>();
        var threadEnded = false;
        foreach (var status in _replyStatuses)
        {
            var handle = GetFullHandle(status).Split('@')[0];
            if (!threadEnded && mainHandle.Length > 0 && handle == mainHandle)
            {
                threadItems.Add(status);
            }
            else
            {
                threadEnded = true;
                replyItems.Add(status);
            }
        }

        var mainContent = ExtractPostContent(_mainPost!);
        var threadParts = threadItems.Select(ExtractPostContent);
        var allParts = new[] { mainContent }.Concat(threadParts).Where(p => p.Length > 0);
        var postContent = string.Join("\n<hr>\n", allParts);

        var comments =
            Options.IncludeReplies != IncludeReplies.None
                ? ExtractComments(replyItems)
                : string.Empty;

        var contentHtml = DefuddleComments.BuildContentHtml("mastodon", postContent, comments);
        var author = displayName.Length > 0 ? displayName : $"@{mainFullHandle}";
        var description = GetDescription();
        var published = GetPublishedDate();
        var siteName = Document
            .QuerySelector("meta[property=\"og:site_name\"]")
            ?.GetAttribute("content")
            ?? string.Empty;
        var site = siteName.Length > 0 ? siteName : "Mastodon";
        var title = PostTitle(author, site);

        var variables = new Dictionary<string, string>
        {
            ["title"] = title,
            ["author"] = author,
            ["site"] = site,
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
            ExtractedContent = new Dictionary<string, string> { ["postAuthor"] = mainFullHandle },
            Variables = variables,
        };
    }

    private static string GetFullHandle(IElement container)
    {
        var text = container.QuerySelector(".display-name__account")?.TextContent.TrimJs()
            ?? string.Empty;
        return text.StartsWith("@", StringComparison.Ordinal) ? text.Substring(1) : text;
    }

    private static string GetDisplayName(IElement container)
    {
        var name = container.QuerySelector(".display-name__html");
        if (name == null)
        {
            return string.Empty;
        }

        var clone = (IElement)name.Clone(true);
        ReplaceEmojiImages(clone);
        return clone.TextContent.TrimJs();
    }

    private static string ToIsoDate(string value) =>
        DateTimeOffset.TryParse(
            value,
            CultureInfo.InvariantCulture,
            DateTimeStyles.AssumeUniversal,
            out var date
        )
            ? date.UtcDateTime.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
            : string.Empty;

    private static string GetReplyDate(IElement wrapper)
    {
        var time = wrapper.QuerySelector("time[datetime]");
        return time == null
            ? string.Empty
            : ToIsoDate(time.GetAttribute("datetime") ?? string.Empty);
    }

    private string GetReplyPermalink(IElement wrapper)
    {
        var link = wrapper.QuerySelector("a.status__relative-time[href]");
        if (link == null)
        {
            return string.Empty;
        }

        var href = link.GetAttribute("href") ?? string.Empty;
        if (href.Length == 0)
        {
            return string.Empty;
        }

        if (!Uri.TryCreate(Url, UriKind.Absolute, out var baseUri))
        {
            return href;
        }

        return href.StartsWith("http", StringComparison.Ordinal)
            ? href
            : $"{baseUri.GetLeftPart(UriPartial.Authority)}{href}";
    }

    private string GetPublishedDate()
    {
        var meta = Document.QuerySelector("meta[property=\"og:published_time\"]");
        if (meta != null)
        {
            var date = ToIsoDate(meta.GetAttribute("content") ?? string.Empty);
            if (date.Length > 0)
            {
                return date;
            }
        }

        var time = _mainPost?.QuerySelector("time[datetime]");
        return time != null
            ? ToIsoDate(time.GetAttribute("datetime") ?? string.Empty)
            : string.Empty;
    }

    private string GetDescription()
    {
        var textEl = _mainPost?.QuerySelector(".status__content__text");
        if (textEl == null)
        {
            return string.Empty;
        }

        var text = textEl.TextContent.TrimJs();
        return s_whitespace.Replace(text.Length > 140 ? text.Substring(0, 140) : text, " ");
    }

    private static string ExtractPostContent(IElement container)
    {
        var parts = new List<string>();

        var text = ExtractTextContent(container.QuerySelector(".status__content"));
        if (text.Length > 0)
        {
            parts.Add(text);
        }

        var images = ExtractImages(container);
        if (images.Length > 0)
        {
            parts.Add(images);
        }

        var card = ExtractLinkCard(container);
        if (card.Length > 0)
        {
            parts.Add(card);
        }

        return string.Join("\n", parts);
    }

    private static string ExtractTextContent(IElement? contentEl)
    {
        var textEl = contentEl?.QuerySelector(".status__content__text");
        if (textEl == null)
        {
            return string.Empty;
        }

        var clone = (IElement)textEl.Clone(true);
        ReplaceEmojiImages(clone);

        // Mastodon uses invisible spans to hide parts of displayed URLs
        foreach (var el in clone.QuerySelectorAll("span.invisible").ToArray())
        {
            el.Remove();
        }

        // Unwrap remaining spans (ellipsis, mention wrappers, etc.)
        foreach (var el in clone.QuerySelectorAll("span").ToArray())
        {
            el.Replace(el.ChildNodes.ToArray());
        }

        var html = clone.InnerHtml;
        return (html.Length > 0 ? html : clone.TextContent).TrimJs();
    }

    /// <summary>Replace emoji <c>&lt;img&gt;</c> tags with their alt text (Unicode emoji or :shortcode:).</summary>
    private static void ReplaceEmojiImages(IElement container)
    {
        foreach (var img in container.QuerySelectorAll("img.emojione").ToArray())
        {
            var alt = img.GetAttribute("alt") ?? string.Empty;
            if (alt.Length > 0)
            {
                img.Replace(img.Owner!.CreateTextNode(alt));
            }
            else
            {
                img.Remove();
            }
        }
    }

    private static string ExtractImages(IElement container)
    {
        var gallery = container.QuerySelector(".media-gallery");
        if (gallery == null)
        {
            return string.Empty;
        }

        var images = new List<string>();
        foreach (var link in gallery.QuerySelectorAll(".media-gallery__item-thumbnail"))
        {
            var href = link.GetAttribute("href") ?? string.Empty;
            var alt = link.QuerySelector("img")?.GetAttribute("alt") ?? string.Empty;
            if (href.Length > 0)
            {
                images.Add(
                    $"<img src=\"{DefuddleDom.EscapeHtml(href)}\" alt=\"{DefuddleDom.EscapeHtml(alt)}\" />"
                );
            }
        }

        return string.Join("\n", images);
    }

    private static string ExtractLinkCard(IElement container)
    {
        var card = container.QuerySelector("a.status-card[href]");
        if (card == null)
        {
            return string.Empty;
        }

        var href = card.GetAttribute("href") ?? string.Empty;
        var title = card.QuerySelector(".status-card__title")?.TextContent.TrimJs() ?? string.Empty;
        var description = card.QuerySelector(".status-card__description")?.TextContent.TrimJs()
            ?? string.Empty;
        var img = card.QuerySelector(".status-card__image-image");

        if (title.Length == 0 && href.Length == 0)
        {
            return string.Empty;
        }

        var html = string.Empty;
        if (img != null)
        {
            var src = img.GetAttribute("src") ?? string.Empty;
            if (src.Length > 0)
            {
                html +=
                    $"<a href=\"{DefuddleDom.EscapeHtml(href)}\"><img src=\"{DefuddleDom.EscapeHtml(src)}\" alt=\"{DefuddleDom.EscapeHtml(title)}\" /></a>\n";
            }
        }

        html +=
            $"<p><a href=\"{DefuddleDom.EscapeHtml(href)}\">{DefuddleDom.EscapeHtml(title.Length > 0 ? title : href)}</a></p>";
        if (description.Length > 0)
        {
            html += $"\n<p>{DefuddleDom.EscapeHtml(description)}</p>";
        }

        return html;
    }

    private string ExtractComments(List<IElement> replyItems)
    {
        if (replyItems.Count == 0)
        {
            return string.Empty;
        }

        var currentDepth = 0;
        var commentData = new List<CommentData>();
        for (var index = 0; index < replyItems.Count; index++)
        {
            var wrapper = replyItems[index];
            var handle = GetFullHandle(wrapper);
            var displayName = GetDisplayName(wrapper);
            var content = ExtractPostContent(wrapper);
            var date = GetReplyDate(wrapper);
            var permalink = GetReplyPermalink(wrapper);

            // status--first-in-thread = new top-level reply (depth 0)
            // otherwise = sub-reply (increment depth)
            if (wrapper.QuerySelector(".status--first-in-thread") != null || index == 0)
            {
                currentDepth = 0;
            }
            else
            {
                currentDepth++;
            }

            commentData.Add(
                new CommentData
                {
                    Author = displayName.Length > 0 ? $"{displayName} @{handle}" : $"@{handle}",
                    Date = date,
                    Content = content,
                    Depth = currentDepth,
                    Url = permalink.Length > 0 ? permalink : null,
                }
            );
        }

        return DefuddleComments.BuildCommentTree(commentData);
    }
}
