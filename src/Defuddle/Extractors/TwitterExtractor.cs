// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

using System.Globalization;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using AngleSharp.Dom;

namespace Defuddle;

/// <summary>Extracts an X (Twitter) post, its thread and its replies. Maps to <c>TwitterExtractor</c> in <c>defuddle/src/extractors/twitter.ts</c>.</summary>
internal sealed class TwitterExtractor : BaseExtractor
{
    // X routes that are not profiles, so /<name> in these cases is not a handle.
    private static readonly HashSet<string> s_reservedPaths =
    [
        "i",
        "home",
        "explore",
        "search",
        "notifications",
        "messages",
        "settings",
        "compose",
        "hashtag",
        "intent",
    ];

    private const string EmbeddedPost = "[data-slot=\"embedded-tweet-frame\"]";
    private const string LegacyTweet = "article[data-testid=\"tweet\"]";
    private const string UserName = "[data-testid=\"User-Name\"]";

    private static readonly Regex s_statusPath = new(
        @"^(?:https?://(?:www\.)?(?:x|twitter)\.com)?/([A-Za-z0-9_]{1,15})/status/([0-9]+)/?(?:[?#]|\z)",
        RegexOptions.None,
        TimeSpan.FromSeconds(2)
    );
    private static readonly Regex s_handleText = new(
        @"^@[A-Za-z0-9_]{1,15}\z",
        RegexOptions.None,
        TimeSpan.FromSeconds(2)
    );
    private static readonly Regex s_handleHref = new(
        @"^(?:https?://[^/]+)?/([A-Za-z0-9_]{1,15})(?:/|\z)",
        RegexOptions.None,
        TimeSpan.FromSeconds(2)
    );
    private static readonly Regex s_handleAnywhere = new(
        @"@([A-Za-z0-9_]{1,15})",
        RegexOptions.None,
        TimeSpan.FromSeconds(2)
    );
    private static readonly Regex s_nameParam = new(
        @"&name=[A-Za-z0-9_]+\z",
        RegexOptions.None,
        TimeSpan.FromSeconds(2)
    );
    private static readonly Regex s_statusId = new(
        @"status/([0-9]+)",
        RegexOptions.None,
        TimeSpan.FromSeconds(2)
    );

    // The characters of the JavaScript \s class.
    private static readonly Regex s_whitespace = new(
        @"[\s\uFEFF-[\u0085]]+",
        RegexOptions.None,
        TimeSpan.FromSeconds(2)
    );

    private readonly List<IElement> _threadTweets = [];
    private readonly List<IElement> _replyTweets = [];
    private readonly List<int> _replyDepths = [];
    private IElement? _mainTweet;

    public TwitterExtractor(
        IDocument document,
        string url,
        IReadOnlyList<JsonNode?>? schemaOrgData,
        ExtractorOptions? options
    )
        : base(document, url, schemaOrgData, options)
    {
        var legacy = document.QuerySelector(LegacyTweet) != null;
        ClassifyEntries(legacy ? LegacyEntries() : ConversationEntries());

        // A markup change must never yield nothing: a bare post beats falling
        // through to the generic extractor, which produces unusable output.
        _mainTweet ??= legacy
            ? document.QuerySelector(LegacyTweet)
            : TopLevelPosts().FirstOrDefault();
    }

    public override bool CanExtract() => _mainTweet != null;

    public override ExtractorResult Extract()
    {
        // Build post content from main tweet + thread (self-replies)
        var parts = new List<string> { ExtractTweetContent(_mainTweet) };
        foreach (var tweet in _threadTweets)
        {
            parts.Add(ExtractTweetContent(tweet));
        }

        var postContent = string.Join("\n<hr>\n", parts);
        var comments =
            Options.IncludeReplies != IncludeReplies.None ? ExtractComments() : string.Empty;
        var contentHtml = DefuddleComments.BuildContentHtml("twitter", postContent, comments);

        var tweetId = GetTweetId();
        var tweetAuthor = GetTweetAuthor();
        var description = CreateDescription(_mainTweet);
        var title = PostTitle(tweetAuthor, "X");

        return new ExtractorResult
        {
            Content = contentHtml,
            ContentHtml = contentHtml,
            ExtractedContent = new Dictionary<string, string>
            {
                ["tweetId"] = tweetId,
                ["tweetAuthor"] = tweetAuthor,
            },
            Variables = new Dictionary<string, string>
            {
                ["title"] = title,
                ["author"] = tweetAuthor,
                ["site"] = "X (Twitter)",
                ["description"] = description,
            },
        };
    }

    /// <summary>Tweets in timeline order, with null where a cell holds no tweet.</summary>
    private List<IElement?> LegacyEntries() =>
        [.. ConversationCells().Select(cell => cell.QuerySelector(LegacyTweet))];

    /// <summary>
    /// Posts that aren't quoted inside another post, in the X redesign from November 2026, which has no <c>data-testid</c>
    /// attributes.
    /// </summary>
    private List<IElement> TopLevelPosts() =>
        [
            .. Document
                .QuerySelectorAll("article")
                .Where(article =>
                    article.ParentElement?.Closest("article") == null && StatusLink(article) != null
                ),
        ];

    /// <summary>
    /// Posts in the redesigned X, with null between list items. The conversation is one list with an item per entry, and a
    /// reply chain shares an item. Server-rendered pages hold the list in a hidden element until it hydrates, so the list is
    /// found through its posts.
    /// </summary>
    private List<IElement?> ConversationEntries()
    {
        var posts = TopLevelPosts();
        var list = posts
            .Select(post => post.Closest("li")?.ParentElement)
            .FirstOrDefault(parent => parent != null);
        if (list == null)
        {
            return [.. posts.Take(1)];
        }

        var entries = new List<IElement?>();
        foreach (var item in list.Children)
        {
            var itemPosts = posts.Where(post => item.Contains(post)).ToList();
            if (itemPosts.Count == 0 && entries.Count > 0 && item.QuerySelector("h2") != null)
            {
                break;
            }

            entries.AddRange(itemPosts);
            entries.Add(null);
        }

        return entries;
    }

    /// <summary>
    /// Conversation cells, in document order, stopping at X's "Discover more" and similar trailing sections. Anything before the
    /// first cell is a header, not a boundary: X renders a "Post" heading above the timeline and wraps the conversation in a
    /// <c>&lt;section&gt;</c>, and treating either as the boundary drops every tweet.
    /// </summary>
    private List<IElement> ConversationCells()
    {
        var cells = new List<IElement>();
        foreach (var el in Document.QuerySelectorAll("[data-testid=\"cellInnerDiv\"], section, h2"))
        {
            if (el.GetAttribute("data-testid") == "cellInnerDiv")
            {
                cells.Add(el);
            }
            else if (cells.Count > 0 && el.Closest(LegacyTweet) == null)
            {
                // A heading inside a tweet belongs to that tweet, not to a boundary.
                break;
            }
        }

        return cells;
    }

    /// <summary>
    /// Walks entries to classify tweets: the main tweet (first article), thread tweets (consecutive self-replies by the main
    /// author at the top of the timeline, before any reply by a different person) and reply tweets (everything after the
    /// thread ends).
    /// </summary>
    private void ClassifyEntries(List<IElement?> entries)
    {
        var mainHandle = string.Empty;
        var threadEnded = false;
        var lastWasTweet = false;
        var currentDepth = 0;

        foreach (var article in entries)
        {
            if (article == null)
            {
                lastWasTweet = false;
                continue;
            }

            if (_mainTweet == null)
            {
                _mainTweet = article;
                mainHandle = GetHandle(article);
                lastWasTweet = true;
                continue;
            }

            var handle = GetHandle(article);

            // Before the thread has ended, self-replies by the main author are
            // part of the thread (post content)
            if (!threadEnded && handle.Length > 0 && handle == mainHandle)
            {
                _threadTweets.Add(article);
                lastWasTweet = true;
                continue;
            }

            // First tweet by a different person ends the thread
            threadEnded = true;

            // Determine reply depth
            currentDepth = lastWasTweet ? currentDepth + 1 : 0;
            _replyTweets.Add(article);
            _replyDepths.Add(currentDepth);
            lastWasTweet = true;
        }
    }

    private string ExtractComments()
    {
        if (_replyTweets.Count == 0)
        {
            return string.Empty;
        }

        var commentData = _replyTweets.Select(
            (tweet, i) =>
            {
                var userInfo = ExtractUserInfo(tweet);
                var content = ExtractTweetContent(tweet);
                return new CommentData
                {
                    Author =
                        userInfo.FullName.Length > 0
                            ? $"{userInfo.FullName} {userInfo.Handle}"
                            : userInfo.Handle,
                    Date = userInfo.Date,
                    Content = content,
                    Depth = _replyDepths[i],
                    Url = userInfo.Permalink,
                };
            }
        );

        return DefuddleComments.BuildCommentTree(commentData);
    }

    /// <summary>Matches of <paramref name="selector"/> in <paramref name="root"/> that aren't inside a quoted post.</summary>
    private static List<IElement> Own(IElement root, string selector) =>
        [
            .. root.QuerySelectorAll(selector)
                .Where(el =>
                {
                    var scope = el.ParentElement?.Closest($"article, {EmbeddedPost}");
                    return scope == null || scope == root || !root.Contains(scope);
                }),
        ];

    /// <summary>The post's own permalink, which also gives its author and ID.</summary>
    private static (string Href, string Handle, string Id)? StatusLink(IElement tweet)
    {
        foreach (var link in Own(tweet, "a[href]"))
        {
            var href = link.GetAttribute("href") ?? string.Empty;
            var match = s_statusPath.Match(href);
            if (match.Success)
            {
                return (href, match.Groups[1].Value, match.Groups[2].Value);
            }
        }

        return null;
    }

    private static IElement? TweetTextElement(IElement tweet) =>
        tweet.QuerySelector("[data-testid=\"tweetText\"]")
        ?? Own(tweet, "div[dir=\"auto\"][lang]").FirstOrDefault();

    /// <summary>Post IDs since November 2010 encode the time they were created.</summary>
    private static string SnowflakeDate(string id)
    {
        if (id.Length < 15)
        {
            return string.Empty;
        }

        var time =
            Math.Floor(double.Parse(id, CultureInfo.InvariantCulture) / 4194304) + 1288834974657;
        return DateTimeOffset
            .FromUnixTimeMilliseconds((long)time)
            .UtcDateTime.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
    }

    /// <summary>
    /// The @handle for a tweet. Tried in order: link text starting with "@", the profile path in a link href, then any "@name"
    /// in the name block's text (quoted tweets render the handle as plain text rather than a link). Positional lookups like
    /// <c>links[1]</c> break whenever X reorders the name block.
    /// </summary>
    private static string GetHandle(IElement tweet)
    {
        var nameElement = tweet.QuerySelector(UserName);
        if (nameElement == null)
        {
            var status = StatusLink(tweet);
            return status != null ? $"@{status.Value.Handle}" : string.Empty;
        }

        var links = nameElement.QuerySelectorAll("a").ToList();
        foreach (var link in links)
        {
            var text = link.TextContent.TrimJs();
            if (s_handleText.IsMatch(text))
            {
                return text;
            }
        }

        foreach (var link in links)
        {
            var href = link.GetAttribute("href") ?? string.Empty;
            var match = s_handleHref.Match(href);
            if (
                match.Success && !s_reservedPaths.Contains(match.Groups[1].Value.ToLowerInvariant())
            )
            {
                return $"@{match.Groups[1].Value}";
            }
        }

        var anywhere = s_handleAnywhere.Match(nameElement.TextContent);
        return anywhere.Success ? $"@{anywhere.Groups[1].Value}" : string.Empty;
    }

    private string FormatTweetText(string text)
    {
        if (text.Length == 0)
        {
            return string.Empty;
        }

        // Create a temporary div to parse and clean the HTML
        var tempDiv = Document.CreateElement("div");
        tempDiv.AppendChild(DefuddleDom.ParseHtml(Document, text));

        // Convert links to plain text with @ handles
        foreach (var link in tempDiv.QuerySelectorAll("a").ToList())
        {
            link.Replace(Document.CreateTextNode(link.TextContent.TrimJs()));
        }

        // Remove unnecessary spans and divs but keep their content
        foreach (var element in tempDiv.QuerySelectorAll("span, div").ToList())
        {
            DefuddleDom.ReplaceWithChildren(element);
        }

        // Get cleaned text and split into paragraphs
        var cleanText = DefuddleDom.SerializeHtml(tempDiv);
        var paragraphs = cleanText
            .Split('\n')
            .Select(line => line.TrimJs())
            .Where(line => line.Length > 0);

        // Wrap each paragraph in <p> tags
        return string.Join("\n", paragraphs.Select(p => $"<p>{p}</p>"));
    }

    private void ReplaceEmojiImages(IElement container)
    {
        foreach (var img in container.QuerySelectorAll("img[src*=\"/emoji/\"]").ToList())
        {
            var altText = img.GetAttribute("alt");
            if (!string.IsNullOrEmpty(altText))
            {
                img.Replace(Document.CreateTextNode(altText!));
            }
        }
    }

    private static IElement? FindQuotedTweet(IElement tweet) =>
        Own(tweet, EmbeddedPost).FirstOrDefault()
        ?? tweet
            .QuerySelector("[aria-labelledby*=\"id__\"]")
            ?.QuerySelector(UserName)
            ?.Closest("[aria-labelledby*=\"id__\"]");

    private string ExtractTweetContent(IElement? tweet)
    {
        if (tweet == null)
        {
            return string.Empty;
        }

        var tweetClone = (IElement)tweet.Clone(true);
        ReplaceEmojiImages(tweetClone);

        var tweetTextEl = TweetTextElement(tweetClone);
        var tweetText = tweetTextEl != null ? DefuddleDom.SerializeHtml(tweetTextEl) : string.Empty;
        var formattedText = FormatTweetText(tweetText);

        var quotedTweet = FindQuotedTweet(tweet);
        var images = ExtractImages(tweet, quotedTweet);
        var quotedHtml = quotedTweet != null ? ExtractQuotedTweet(quotedTweet) : string.Empty;
        var cardLink = ExtractCard(tweet);

        var html = string.Empty;
        if (formattedText.Length > 0)
        {
            html += formattedText;
        }

        if (images.Count > 0)
        {
            html += $"\n{string.Join("\n", images)}";
        }

        if (cardLink.Length > 0)
        {
            html += $"\n{cardLink}";
        }

        if (quotedHtml.Length > 0)
        {
            html += $"\n{quotedHtml}";
        }

        return html;
    }

    private string ExtractQuotedTweet(IElement quotedTweet)
    {
        if (quotedTweet.Matches(EmbeddedPost))
        {
            quotedTweet = quotedTweet.QuerySelector("article") ?? quotedTweet;
        }

        var tweetClone = (IElement)quotedTweet.Clone(true);
        ReplaceEmojiImages(tweetClone);

        var tweetTextEl = TweetTextElement(tweetClone);
        var tweetText = tweetTextEl != null ? DefuddleDom.SerializeHtml(tweetTextEl) : string.Empty;
        var formattedText = FormatTweetText(tweetText);

        var userInfo = ExtractUserInfo(quotedTweet);
        var images = ExtractImages(quotedTweet, null);

        var content = string.Empty;
        if (formattedText.Length > 0)
        {
            content += formattedText;
        }

        if (images.Count > 0)
        {
            content += $"\n{string.Join("\n", images)}";
        }

        var author =
            userInfo.FullName.Length > 0
                ? $"{userInfo.FullName} {userInfo.Handle}"
                : userInfo.Handle;

        return DefuddleComments.BuildQuotedPost(
            new QuotedPostData
            {
                Author = author.Length > 0 ? author : null,
                Date = userInfo.Date.Length > 0 ? userInfo.Date : null,
                Content = content,
            }
        );
    }

    private (string FullName, string Handle, string Date, string Permalink) ExtractUserInfo(
        IElement tweet
    )
    {
        var nameElement = tweet.QuerySelector(UserName);
        if (nameElement == null)
        {
            return ExtractRedesignUserInfo(tweet);
        }

        var handle = GetHandle(tweet);

        // Display name: the first link that is neither the handle nor the
        // timestamp. Quoted tweets render no links, so fall back to the first
        // child ([0] = display name, [1] = "@handle·date").
        var fullName = nameElement
            .QuerySelectorAll("a")
            .Select(link =>
                link.QuerySelector("time") != null ? string.Empty : link.TextContent.TrimJs()
            )
            .FirstOrDefault(text =>
                text.Length > 0 && text != handle && !text.StartsWith("@", StringComparison.Ordinal)
            )
            ?? string.Empty;

        if (fullName.Length == 0)
        {
            var first = nameElement.Children.FirstOrDefault()?.TextContent.TrimJs() ?? string.Empty;
            if (first.Length > 0 && !first.StartsWith("@", StringComparison.Ordinal))
            {
                fullName = first;
            }
        }

        var timestamp = tweet.QuerySelector("time");
        var datetime = timestamp?.GetAttribute("datetime") ?? string.Empty;
        var date = datetime.Length > 0 ? DefuddleDom.ToIsoDateString(datetime) : string.Empty;
        var permalink = timestamp?.Closest("a")?.GetAttribute("href") ?? string.Empty;

        return (fullName, handle, date, permalink);
    }

    /// <summary>The display name is the profile link that isn't the avatar or the @handle.</summary>
    private (string FullName, string Handle, string Date, string Permalink) ExtractRedesignUserInfo(
        IElement tweet
    )
    {
        if (StatusLink(tweet) is not { } status)
        {
            return (string.Empty, string.Empty, string.Empty, string.Empty);
        }

        var profilePath = $"/{status.Handle}".ToLowerInvariant();
        var fullName = Own(tweet, "a[href]")
            .Where(link =>
                (link.GetAttribute("href") ?? string.Empty).ToLowerInvariant() == profilePath
            )
            .Select(link => link.TextContent.TrimJs())
            .FirstOrDefault(text =>
                text.Length > 0 && !text.StartsWith("@", StringComparison.Ordinal)
            )
            ?? string.Empty;

        return (
            fullName,
            $"@{status.Handle}",
            SnowflakeDate(status.Id),
            new Uri(new Uri(Url), status.Href).AbsoluteUri
        );
    }

    private static List<string> ExtractImages(IElement tweet, IElement? quotedTweet)
    {
        string[] imageContainers =
        [
            "[data-testid=\"tweetPhoto\"]",
            "[data-testid=\"tweet-image\"]",
            "img[src*=\"media\"]",
        ];

        var images = new List<string>();
        foreach (var selector in imageContainers)
        {
            foreach (var img in tweet.QuerySelectorAll(selector))
            {
                if (quotedTweet?.Contains(img) == true)
                {
                    continue;
                }

                var alt = img.GetAttribute("alt");
                if (img.LocalName == "img" && !string.IsNullOrEmpty(alt))
                {
                    var highQualitySrc = s_nameParam.Replace(
                        img.GetAttribute("src") ?? string.Empty,
                        "&name=large"
                    );
                    var cleanAlt = s_whitespace.Replace(alt!, " ").TrimJs();
                    images.Add(
                        $"<img src=\"{DefuddleDom.EscapeHtml(highQualitySrc)}\" alt=\"{DefuddleDom.EscapeHtml(cleanAlt)}\" />"
                    );
                }
            }
        }

        return images;
    }

    private static string ExtractCard(IElement tweet)
    {
        var card = tweet.QuerySelector("[data-testid=\"card.wrapper\"]");
        if (card == null)
        {
            return string.Empty;
        }

        var cardLink = card.QuerySelector("a[href]");
        if (cardLink == null)
        {
            return string.Empty;
        }

        var href = cardLink.GetAttribute("href") ?? string.Empty;
        var label = cardLink.GetAttribute("aria-label") ?? string.Empty;
        var firstLine = label.Split('\n')[0].TrimJs();
        var title = firstLine.Length > 0 ? firstLine : href;
        return $"<p><a href=\"{DefuddleDom.EscapeHtml(href)}\">{DefuddleDom.EscapeHtml(title)}</a></p>";
    }

    private string GetTweetId()
    {
        var match = s_statusId.Match(Url);
        return match.Success ? match.Groups[1].Value : string.Empty;
    }

    private string GetTweetAuthor()
    {
        var handle = GetHandle(_mainTweet!);
        return handle.StartsWith("@", StringComparison.Ordinal) ? handle : $"@{handle}";
    }

    private static string CreateDescription(IElement? tweet)
    {
        if (tweet == null)
        {
            return string.Empty;
        }

        var tweetText = TweetTextElement(tweet)?.TextContent ?? string.Empty;
        var trimmed = tweetText.TrimJs();
        return s_whitespace.Replace(
            trimmed.Length > 140 ? trimmed.Substring(0, 140) : trimmed,
            " "
        );
    }
}
