// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using AngleSharp.Dom;

namespace Defuddle;

/// <summary>Extracts a Threads post, its thread and its replies. Maps to <c>ThreadsExtractor</c> in <c>defuddle/src/extractors/threads.ts</c>.</summary>
internal sealed class ThreadsExtractor : BaseExtractor
{
    private static readonly Regex s_shortDate = Re(@"^[0-9]{2}/[0-9]{2}/[0-9]{2}\z");
    private static readonly Regex s_postPath = Re(@"^@?[A-Za-z0-9_]+/post/[A-Za-z0-9_]+\z");
    private static readonly Regex s_threadNumberSuffix = Re(@"\s*[0-9]+\s*/\s*[0-9]+\s*\z");
    private static readonly Regex s_threadNumber = Re(@"^[0-9]+/[0-9]+\z");
    private static readonly Regex s_postPermalink = Re(@"/@[A-Za-z0-9_.]+/post/");
    private static readonly Regex s_usernameHref = Re(@"/@([^/]+)");
    private static readonly Regex s_quotedPostHref = Re(@"/@([^/]+)/post/");
    private static readonly Regex s_comment = Re(@"<!--[^\n\r\u2028\u2029]*?-->");
    private static readonly Regex s_whitespace = Re(@"\s+");
    private static readonly Regex s_leadingInteger = Re(@"^\s*[+-]?[0-9]+");
    private static readonly Regex s_malformedEscape = Re(@"%(?![0-9a-fA-F]{2})");

    // JSON.parse has no depth limit, and the hydration data of a page is nested deeper than the default of 64.
    private static readonly JsonDocumentOptions s_jsonOptions = new() { MaxDepth = 1000 };

    private static Regex Re(string pattern) =>
        new(pattern, RegexOptions.None, TimeSpan.FromSeconds(2));

    private readonly List<IElement> _pagelets = [];
    private readonly IElement? _regionContainer;

    public ThreadsExtractor(
        IDocument document,
        string url,
        IReadOnlyList<JsonNode?>? schemaOrgData,
        ExtractorOptions? options
    )
        : base(document, url, schemaOrgData, options)
    {
        _pagelets = document
            .QuerySelectorAll("[data-pagelet^=\"threads_post_page_\"]")
            .Where(p => p.QuerySelector("a[href^=\"/@\"], time[datetime]") != null)
            .ToList();

        // Fallback for server-rendered HTML (no pagelets, but has a region
        // with Threads post content, identified by /@username links)
        if (_pagelets.Count == 0)
        {
            var region = document.QuerySelector("div[role=\"region\"]");
            if (region?.QuerySelector("a[href^=\"/@\"]") != null)
            {
                _regionContainer = region;
            }
        }
    }

    public override bool CanExtract() => _pagelets.Count > 0 || _regionContainer != null;

    public override ExtractorResult Extract()
    {
        // Fallback: server-rendered HTML without pagelets
        if (_pagelets.Count == 0 && _regionContainer != null)
        {
            return ExtractFromRegion(_regionContainer);
        }

        var mainAuthor = GetUsername(_pagelets[0]);

        // Classify pagelets into thread posts (by main author) and replies.
        // Parse each pagelet once and cache the results.
        var threadPosts = new List<ThreadsPost>();
        var replyPosts = new List<List<ThreadsPost>>();
        var threadEnded = false;

        foreach (var pagelet in _pagelets)
        {
            var posts = GetPostsFromPagelet(pagelet);
            if (posts.Count == 0)
            {
                continue;
            }

            if (!threadEnded && posts[0].Username == mainAuthor && posts.Count == 1)
            {
                threadPosts.Add(posts[0]);
            }
            else
            {
                threadEnded = true;
                replyPosts.Add(posts);
            }
        }

        var postContent = string.Join("\n<hr>\n", threadPosts.Select(p => p.Content));
        var comments =
            Options.IncludeReplies != IncludeReplies.None
                ? ExtractComments(replyPosts)
                : string.Empty;
        var contentHtml = DefuddleComments.BuildContentHtml("threads", postContent, comments);

        var author = $"@{mainAuthor}";
        var description = CreateDescription(threadPosts.FirstOrDefault()?.Element);
        var title = PostTitle(author, "Threads");
        var published = threadPosts.FirstOrDefault()?.Date ?? string.Empty;

        return BuildResult(contentHtml, mainAuthor, title, author, description, published);
    }

    private static ExtractorResult BuildResult(
        string contentHtml,
        string mainAuthor,
        string title,
        string author,
        string description,
        string published
    )
    {
        var variables = new Dictionary<string, string>
        {
            ["title"] = title,
            ["author"] = author,
            ["site"] = "Threads",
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
            ExtractedContent = new Dictionary<string, string> { ["postAuthor"] = mainAuthor },
            Variables = variables,
        };
    }

    /// <summary>Extracts from server-rendered HTML where the post content is inside a <c>div[role="region"]</c> without pagelet wrappers.</summary>
    private ExtractorResult ExtractFromRegion(IElement region)
    {
        var mainAuthor = GetUsername(region);
        if (mainAuthor.Length == 0)
        {
            return new ExtractorResult { Content = string.Empty, ContentHtml = string.Empty };
        }

        var author = $"@{mainAuthor}";
        var postContent = ExtractPostContent(region);

        // Extract replies from embedded JSON data
        var comments =
            Options.IncludeReplies != IncludeReplies.None
                ? ExtractCommentsFromJson(mainAuthor)
                : string.Empty;
        var contentHtml = DefuddleComments.BuildContentHtml("threads", postContent, comments);

        var description = CreateDescription(region);
        var date = GetDate(region);

        return BuildResult(
            contentHtml,
            mainAuthor,
            PostTitle(author, "Threads"),
            author,
            description,
            date
        );
    }

    /// <summary>
    /// Extracts reply data from React hydration JSON scripts. Server-rendered Threads pages embed post data in
    /// <c>script[type="application/json"]</c>.
    /// </summary>
    private string ExtractCommentsFromJson(string mainAuthor)
    {
        var scripts = Document.QuerySelectorAll("script[type=\"application/json\"]");

        // Replies can be spread across multiple JSON scripts.
        // Parse all scripts that contain reply data and merge results.
        var allPosts = new List<(string Username, string Text)>();
        var seen = new HashSet<string>();

        foreach (var script in scripts)
        {
            var raw = script.TextContent;
            if (CountOccurrences(raw, "\"text_fragments\"") < 2)
            {
                continue;
            }

            if (!raw.Contains("\"username\"", StringComparison.Ordinal))
            {
                continue;
            }

            try
            {
                var data = JsonNode.Parse(raw, documentOptions: s_jsonOptions);
                foreach (var post in FindPostsInJson(data, 0, []))
                {
                    // Deduplicate by text content
                    var key =
                        post.Username
                        + ":"
                        + (post.Text.Length > 80 ? post.Text.Substring(0, 80) : post.Text);
                    if (!seen.Add(key))
                    {
                        continue;
                    }

                    allPosts.Add(post);
                }
            }
            // JsonNode rejects a repeated key with an ArgumentException.
            catch (Exception exception) when (exception is JsonException or ArgumentException)
            {
                // skip unparseable scripts
            }
        }

        if (allPosts.Count < 2)
        {
            return string.Empty;
        }

        // First entry by the main author is the post itself, so skip it
        var commentData = new List<CommentData>();
        var isFirstByMainAuthor = true;
        foreach (var post in allPosts)
        {
            if (isFirstByMainAuthor && post.Username == mainAuthor)
            {
                isFirstByMainAuthor = false;
                continue;
            }

            commentData.Add(
                new CommentData
                {
                    Author = $"@{post.Username}",
                    Date = string.Empty,
                    Content = $"<p>{DefuddleDom.EscapeHtml(post.Text)}</p>",
                    Depth = 0,
                }
            );
        }

        return commentData.Count > 0
            ? DefuddleComments.BuildCommentTree(commentData)
            : string.Empty;
    }

    private static List<(string Username, string Text)> FindPostsInJson(
        JsonNode? obj,
        int depth,
        List<(string Username, string Text)> results
    )
    {
        if (depth > 35 || obj == null || obj is JsonValue)
        {
            return results;
        }

        if (
            obj is JsonObject
            && obj["user"]?["username"] is JsonValue usernameValue
            && usernameValue.TryGetValue<string>(out var username)
            && username.Length > 0
        )
        {
            var text = ExtractTextFromJson(obj, 0);
            if (!string.IsNullOrEmpty(text))
            {
                results.Add((username, text!));
            }
        }

        foreach (var (key, child) in Children(obj))
        {
            if (key == "quoted_post")
            {
                continue;
            }

            FindPostsInJson(child, depth + 1, results);
        }

        return results;
    }

    private static string? ExtractTextFromJson(JsonNode? obj, int depth)
    {
        if (depth > 10 || obj == null || obj is JsonValue)
        {
            return null;
        }

        if (obj is JsonObject && obj["text_fragments"]?["fragments"] is JsonArray fragments)
        {
            return string.Concat(
                fragments.Select(f =>
                {
                    var plaintext = JsonString(f?["plaintext"]);
                    if (!string.IsNullOrEmpty(plaintext))
                    {
                        return plaintext!;
                    }

                    var mention = JsonString(f?["mention_fragment"]?["username"]);
                    if (!string.IsNullOrEmpty(mention))
                    {
                        return $"@{mention}";
                    }

                    var linkified = JsonString(f?["linkified_web_url"]);
                    return !string.IsNullOrEmpty(linkified) ? linkified! : string.Empty;
                })
            );
        }

        foreach (var (key, child) in Children(obj))
        {
            if (key == "quoted_post")
            {
                continue;
            }

            var result = ExtractTextFromJson(child, depth + 1);
            if (!string.IsNullOrEmpty(result))
            {
                return result;
            }
        }

        return null;
    }

    // Object.keys of an object or an array, in order.
    private static IEnumerable<(string Key, JsonNode? Value)> Children(JsonNode obj) =>
        obj switch
        {
            JsonObject o => o.Select(p => (p.Key, p.Value)),
            JsonArray a => a.Select((v, i) => (i.ToString(CultureInfo.InvariantCulture), v)),
            _ => [],
        };

    private static string? JsonString(JsonNode? node) =>
        node is JsonValue value && value.TryGetValue<string>(out var text) ? text : null;

    private static int CountOccurrences(string text, string value)
    {
        var count = 0;
        var index = 0;
        while ((index = text.IndexOf(value, index, StringComparison.Ordinal)) >= 0)
        {
            count++;
            index += value.Length;
        }

        return count;
    }

    private List<ThreadsPost> GetPostsFromPagelet(IElement pagelet)
    {
        var containers = pagelet.QuerySelectorAll("[data-pressable-container]");
        var posts = new List<ThreadsPost>();

        foreach (var container in containers)
        {
            // Skip nested quoted posts (pressable inside another pressable)
            if (container.ParentElement?.Closest("[data-pressable-container]") != null)
            {
                continue;
            }

            var username = GetUsername(container);
            if (username.Length == 0)
            {
                continue;
            }

            posts.Add(
                new ThreadsPost(
                    username,
                    GetDate(container),
                    GetPermalink(container),
                    ExtractPostContent(container),
                    container
                )
            );
        }

        return posts;
    }

    private static string ExtractComments(List<List<ThreadsPost>> replyPosts)
    {
        var commentData = new List<CommentData>();

        foreach (var posts in replyPosts)
        {
            // Single post = top-level reply (depth 0)
            // Multiple posts = linear reply chain (depth 0, 1, 2, ...)
            for (var i = 0; i < posts.Count; i++)
            {
                commentData.Add(ToCommentData(posts[i], posts.Count == 1 ? 0 : i));
            }
        }

        return commentData.Count > 0
            ? DefuddleComments.BuildCommentTree(commentData)
            : string.Empty;
    }

    private static CommentData ToCommentData(ThreadsPost post, int depth) =>
        new()
        {
            Author = $"@{post.Username}",
            Date = post.Date,
            Content = post.Content,
            Depth = depth,
            Url = post.Permalink.Length > 0 ? post.Permalink : null,
        };

    private static string GetUsername(IElement container)
    {
        foreach (var link in container.QuerySelectorAll("a[href^=\"/@\"][role=\"link\"]"))
        {
            var text = link.TextContent.TrimJs();
            if (text.Length > 0 && !text.Contains("profile picture", StringComparison.Ordinal))
            {
                return text;
            }
        }

        // Fallback: extract from href
        var firstLink = container.QuerySelector("a[href^=\"/@\"]");
        if (firstLink != null)
        {
            var match = s_usernameHref.Match(firstLink.GetAttribute("href") ?? string.Empty);
            return match.Success ? match.Groups[1].Value : string.Empty;
        }

        return string.Empty;
    }

    private static string GetDate(IElement container)
    {
        var timeEl = container.QuerySelector("time[datetime]");
        if (timeEl == null)
        {
            return string.Empty;
        }

        try
        {
            return DefuddleDom.ToIsoDateString(timeEl.GetAttribute("datetime") ?? string.Empty);
        }
        catch (FormatException)
        {
            return string.Empty;
        }
    }

    private static string GetPermalink(IElement container)
    {
        var timeLink = container.QuerySelector("a[href*=\"/post/\"]");
        if (timeLink == null)
        {
            return string.Empty;
        }

        var href = timeLink.GetAttribute("href") ?? string.Empty;
        return href.StartsWith("http", StringComparison.Ordinal)
            ? href
            : $"https://www.threads.com{href}";
    }

    private string ExtractPostContent(IElement container)
    {
        var parts = new List<string>();

        foreach (var span in container.QuerySelectorAll("span[dir=\"auto\"]"))
        {
            if (
                span.Closest(
                    "a[href^=\"/@\"], a[href*=\"/post/\"], a[href*=\"l.threads.com\"], time"
                ) != null
            )
            {
                continue;
            }

            if (span.Closest("[role=\"button\"]") != null)
            {
                continue;
            }

            var text = span.TextContent.TrimJs();
            if (text.Length == 0 || text is "Author" or "·" or "Top" or "View activity")
            {
                continue;
            }

            if (s_shortDate.IsMatch(text) || s_postPath.IsMatch(text))
            {
                continue;
            }

            var cleaned = StripThreadNumber(text);
            if (cleaned.Length == 0)
            {
                continue;
            }

            var cleanedHtml = CleanText(span);
            if (cleanedHtml.Length > 0)
            {
                parts.Add($"<p>{cleanedHtml}</p>");
            }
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

        var quoted = ExtractQuotedPost(container);
        if (quoted.Length > 0)
        {
            parts.Add(quoted);
        }

        return string.Join("\n", parts);
    }

    private string CleanText(IElement span)
    {
        var clone = (IElement)span.Clone(true);
        RemoveThreadNumbers(clone);

        foreach (var link in clone.QuerySelectorAll("a").ToList())
        {
            var href = link.GetAttribute("href") ?? string.Empty;
            var text = link.TextContent.TrimJs();

            // Remove post permalink links entirely
            if (s_postPermalink.IsMatch(href))
            {
                link.Remove();
                continue;
            }

            var cleanLink = Document.CreateElement("a");
            if (href.Contains("l.threads.com", StringComparison.Ordinal))
            {
                cleanLink.SetAttribute("href", UnwrapRedirectUrl(href));
            }
            else if (href.StartsWith("/@", StringComparison.Ordinal))
            {
                var username = href.Substring(2);
                cleanLink.SetAttribute("href", $"https://www.threads.com/@{username}");
                cleanLink.TextContent = $"@{username}";
                link.Replace(cleanLink);
                continue;
            }
            else
            {
                cleanLink.SetAttribute(
                    "href",
                    href.StartsWith("http", StringComparison.Ordinal)
                        ? href
                        : $"https://www.threads.com{href}"
                );
            }

            cleanLink.TextContent = text;
            link.Replace(cleanLink);
        }

        foreach (var el in clone.QuerySelectorAll("span, div").ToList())
        {
            DefuddleDom.ReplaceWithChildren(el);
        }

        var html = clone.InnerHtml;
        if (html.Length == 0)
        {
            html = clone.TextContent;
        }

        html = html.TrimJs();
        html = s_comment.Replace(html, string.Empty);
        return s_whitespace.Replace(html, " ").TrimJs();
    }

    private static string StripThreadNumber(string text) =>
        s_threadNumberSuffix.Replace(text, string.Empty).TrimJs();

    private static void RemoveThreadNumbers(IElement container)
    {
        // Thread numbers are structured as separate spans in a div (e.g. "1" "/" "2").
        // Match divs whose full text is a fraction like "1/2".
        foreach (var div in container.QuerySelectorAll("div").ToList())
        {
            var text = div.TextContent.TrimJs();
            if (s_threadNumber.IsMatch(text) && div.QuerySelectorAll("span").Length >= 2)
            {
                div.Remove();
            }
        }
    }

    private static string UnwrapRedirectUrl(string href)
    {
        if (!Uri.TryCreate(href, UriKind.Absolute, out var url))
        {
            return href;
        }

        // url.searchParams.get('u'), then decodeURIComponent
        foreach (var pair in url.Query.TrimStart('?').Split('&'))
        {
            var separator = pair.IndexOf('=');
            var name = separator < 0 ? pair : pair.Substring(0, separator);
            if (Uri.UnescapeDataString(name.Replace('+', ' ')) != "u")
            {
                continue;
            }

            var value = separator < 0 ? string.Empty : pair.Substring(separator + 1);
            var decoded = Uri.UnescapeDataString(value.Replace('+', ' '));

            // decodeURIComponent throws on a malformed escape, and the href stays as it is.
            if (s_malformedEscape.IsMatch(decoded))
            {
                return href;
            }

            var actual = Uri.UnescapeDataString(decoded);
            return actual.Length > 0 ? actual : href;
        }

        return href;
    }

    private static string ExtractImages(IElement container)
    {
        var images = new List<string>();

        foreach (var img in container.QuerySelectorAll("img"))
        {
            var alt = img.GetAttribute("alt") ?? string.Empty;
            var src = img.GetAttribute("src") ?? string.Empty;
            if (alt.Contains("profile picture", StringComparison.Ordinal) || src.Length == 0)
            {
                continue;
            }

            if (img.Closest("a[href*=\"l.threads.com\"]") != null)
            {
                continue;
            }

            var width = ParseInt(img.GetAttribute("width"));
            if (width > 0 && width <= 48)
            {
                continue;
            }

            images.Add(
                $"<img src=\"{DefuddleDom.EscapeHtml(src)}\" alt=\"{DefuddleDom.EscapeHtml(alt)}\" />"
            );
        }

        return string.Join("\n", images);
    }

    // JS parseInt: the leading integer, or 0 when there is none.
    private static int ParseInt(string? value)
    {
        var match = s_leadingInteger.Match(value ?? string.Empty);
        return
            match.Success
            && int.TryParse(
                match.Value,
                NumberStyles.Integer,
                CultureInfo.InvariantCulture,
                out var n
            )
            ? n
            : 0;
    }

    private static string ExtractLinkCard(IElement container)
    {
        foreach (var cardLink in container.QuerySelectorAll("a[href*=\"l.threads.com\"]"))
        {
            var img = cardLink.QuerySelector("img");
            if (img == null)
            {
                continue;
            }

            var href = cardLink.GetAttribute("href") ?? string.Empty;
            var actualUrl = UnwrapRedirectUrl(href);
            var imgSrc = img.GetAttribute("src") ?? string.Empty;
            var imgAlt = img.GetAttribute("alt") ?? string.Empty;

            if (imgSrc.Length > 0)
            {
                return $"<a href=\"{DefuddleDom.EscapeHtml(actualUrl)}\"><img src=\"{DefuddleDom.EscapeHtml(imgSrc)}\" alt=\"{DefuddleDom.EscapeHtml(imgAlt)}\" /></a>";
            }
        }

        return string.Empty;
    }

    private static string ExtractQuotedPost(IElement container)
    {
        // Browser DOM: quoted posts are nested [data-pressable-container] elements
        var nestedPressable = container.QuerySelector("[data-pressable-container]");
        if (nestedPressable != null)
        {
            return ExtractQuotedPostFrom(nestedPressable);
        }

        // Server HTML fallback: look for a second /@user/post/ link that
        // contains text content (the main post's permalink only has a date)
        foreach (var link in container.QuerySelectorAll("a[href*=\"/post/\"]"))
        {
            var text = link.TextContent.TrimJs();

            // Skip timestamp-only links (just a date like "04/04/26")
            if (s_shortDate.IsMatch(text))
            {
                continue;
            }

            // This link has real text content, so it's a quoted post
            var href = link.GetAttribute("href") ?? string.Empty;
            var match = s_quotedPostHref.Match(href);
            if (!match.Success)
            {
                continue;
            }

            var username = match.Groups[1].Value;
            var content = $"<p>{DefuddleDom.EscapeHtml(text)}</p>";
            var permalink = href.StartsWith("http", StringComparison.Ordinal)
                ? href
                : $"https://www.threads.com{href}";

            return DefuddleComments.BuildQuotedPost(
                new QuotedPostData
                {
                    Author = $"@{username}",
                    Content = content,
                    Url = permalink,
                }
            );
        }

        return string.Empty;
    }

    private static string ExtractQuotedPostFrom(IElement quotedContainer)
    {
        var username = GetUsername(quotedContainer);
        var date = GetDate(quotedContainer);

        // Quoted post text is often inside the post permalink link,
        // so only skip username-only @-links, not post links.
        var content = string.Empty;
        foreach (var span in quotedContainer.QuerySelectorAll("span[dir=\"auto\"]"))
        {
            if (span.Closest("[role=\"button\"], time") != null)
            {
                continue;
            }

            var link = span.Closest("a[href^=\"/@\"]");
            if (
                link != null
                && link.GetAttribute("href")?.Contains("/post/", StringComparison.Ordinal) != true
            )
            {
                continue;
            }

            var text = span.TextContent.TrimJs();
            if (text.Length == 0 || text is "·" or "Author")
            {
                continue;
            }

            if (s_shortDate.IsMatch(text))
            {
                continue;
            }

            var cleaned = StripThreadNumber(text);
            if (cleaned.Length > 0)
            {
                content += $"<p>{DefuddleDom.EscapeHtml(cleaned)}</p>\n";
            }
        }

        return DefuddleComments.BuildQuotedPost(
            new QuotedPostData
            {
                Author = username.Length > 0 ? $"@{username}" : null,
                Date = date.Length > 0 ? date : null,
                Content = content.TrimJs(),
            }
        );
    }

    private static string CreateDescription(IElement? container)
    {
        if (container == null)
        {
            return string.Empty;
        }

        foreach (var span in container.QuerySelectorAll("span[dir=\"auto\"]"))
        {
            if (
                span.Closest("a[href^=\"/@\"], [role=\"button\"], a[href*=\"/post/\"], time")
                != null
            )
            {
                continue;
            }

            var text = span.TextContent.TrimJs();
            if (text.Length == 0 || text is "Author" or "·" or "Top" or "View activity")
            {
                continue;
            }

            if (s_shortDate.IsMatch(text))
            {
                continue;
            }

            var cleaned = StripThreadNumber(text);
            if (cleaned.Length > 0)
            {
                return s_whitespace.Replace(
                    cleaned.Length > 140 ? cleaned.Substring(0, 140) : cleaned,
                    " "
                );
            }
        }

        return string.Empty;
    }

    private sealed record ThreadsPost(
        string Username,
        string Date,
        string Permalink,
        string Content,
        IElement Element
    );
}
