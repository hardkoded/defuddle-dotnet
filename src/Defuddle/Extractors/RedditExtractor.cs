// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

using System.Diagnostics;
using System.Globalization;
using System.Text;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using AngleSharp.Dom;
using AngleSharp.Html.Parser;

namespace Defuddle;

/// <summary>Extracts Reddit posts and comments. Maps to <c>RedditExtractor</c> in <c>defuddle/src/extractors/reddit.ts</c>.</summary>
internal sealed class RedditExtractor : BaseExtractor
{
    private const int RequestCacheTtlMs = 60000;
    private const int RequestErrorTtlMs = 5000;
    private const int RequestTimeoutMs = 10000;

    // One parse touches two URLs, so this holds a handful of concurrent parses. Without a bound the map would grow with
    // traffic, and each entry retains a full response body.
    private const int MaxCacheEntries = 16;

    // Reddit rejects requests with an empty User-Agent outright, and asks scripts to identify themselves.
    private const string UserAgent = "defuddle (+https://defuddle.md)";

    private static readonly TimeSpan s_timeout = TimeSpan.FromSeconds(2);

    private static readonly Dictionary<string, RequestCacheEntry> s_requestCache = [];

    private static readonly Regex s_loginPath = new(@"^/login/?\z", RegexOptions.None, s_timeout);

    private static readonly Regex s_entities = new(
        @"&(?:lt|gt|quot|apos|amp|#(\d+)|#x([0-9a-fA-F]+));",
        RegexOptions.None,
        s_timeout
    );

    private static readonly Regex s_commentsPage = new(
        @"/r/.+/comments/",
        RegexOptions.None,
        s_timeout
    );

    private static readonly Regex s_postId = new(
        @"comments/([a-zA-Z0-9]+)",
        RegexOptions.None,
        s_timeout
    );

    private static readonly Regex s_subreddit = new(@"/r/([^/]+)", RegexOptions.None, s_timeout);

    private static readonly Regex s_whitespace = new(@"\s+", RegexOptions.None, s_timeout);

    private static readonly Regex s_trailingSlashes = new(@"/+\z", RegexOptions.None, s_timeout);

    private readonly IElement? _shredditPost;
    private readonly bool _isOldReddit;

    public RedditExtractor(
        IDocument document,
        string url,
        IReadOnlyList<JsonNode?>? schemaOrgData,
        ExtractorOptions? options
    )
        : base(document, url, schemaOrgData, options)
    {
        _shredditPost = document.QuerySelector("shreddit-post");
        _isOldReddit = document.QuerySelector(".thing.link") != null;
    }

    public override bool CanExtract() => _shredditPost != null || _isOldReddit;

    public override bool CanExtractAsync() => IsCommentsPage() && !_isOldReddit;

    // In server contexts, fetch full content including comments from old.reddit.com, falling back to the Atom feed.
    // Upstream skips this in a browser, where both are CORS-blocked. There is no browser here.
    public override bool PrefersAsync() => IsCommentsPage() && !_isOldReddit;

    private bool IsCommentsPage() => s_commentsPage.IsMatch(Url);

    public override async Task<ExtractorResult> ExtractAsync(
        CancellationToken cancellationToken = default
    )
    {
        // old.reddit.com carries scores and reply nesting that the public feed does not, so it stays the preferred source.
        // Anonymous clients now get a login wall there instead of content, but a caller injecting authenticated cookies
        // through options.fetch still reaches the real page — so try it, and fall through to the feed when it fails.
        var fromOldReddit = await TryOldRedditAsync(cancellationToken).ConfigureAwait(false);
        if (fromOldReddit != null)
        {
            return fromOldReddit;
        }

        return await ExtractFromFeedAsync(cancellationToken).ConfigureAwait(false);
    }

    private async Task<ExtractorResult?> TryOldRedditAsync(CancellationToken cancellationToken)
    {
        var oldUrl = new UriBuilder(Url) { Host = "old.reddit.com" }.Uri.ToString();
        RedditPage response;
        try
        {
            response = await RequestAsync(
                    oldUrl,
                    "text/html,application/xhtml+xml",
                    cancellationToken
                )
                .ConfigureAwait(false);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            return null;
        }

        if (!response.Ok || IsLoginWall(response.Url))
        {
            return null;
        }

        var doc = ParseDocument(response.Text);

        // A login page reached through a redirect still has no post.
        return doc.QuerySelector(".thing.link") != null ? ExtractOldReddit(doc) : null;
    }

    // Reddit's Atom feed is the only unauthenticated source still serving post content. It is flat and score-less, so the
    // output is thinner than the old.reddit DOM, but it is the difference between a post and an error.
    private async Task<ExtractorResult> ExtractFromFeedAsync(CancellationToken cancellationToken)
    {
        var feedUrl = new UriBuilder(Url)
        {
            Host = "www.reddit.com",
            Path = $"{s_trailingSlashes.Replace(new Uri(Url).AbsolutePath, string.Empty)}/.rss",
        };
        var feed = feedUrl.Uri;
        var response = await RequestAsync(
                feed.ToString(),
                "application/atom+xml, application/rss+xml, application/xml",
                cancellationToken
            )
            .ConfigureAwait(false);
        if (!response.Ok)
        {
            // 429 is Reddit throttling the feed, which it does aggressively; 403 is the network-policy block datacenter IPs
            // receive.
            throw new InvalidOperationException(
                $"Failed to fetch {feed.Host}: {response.Status.ToString(CultureInfo.InvariantCulture)}"
            );
        }

        return ExtractFeed(response.Text);
    }

    // Fetch through a short-lived cache.
    //
    // A single user-facing parse reaches this extractor several times: parseAsync() tries a preferred and a general finder.
    // Reddit throttles the feed to roughly one request per half-minute, so without this the retries guarantee the 429 they
    // are retrying against.
    //
    // The cache is keyed by URL alone, so it is bypassed when the caller supplies its own fetch — otherwise an authenticated
    // response and an anonymous one could be served to each other.
    private Task<RedditPage> RequestAsync(
        string url,
        string accept,
        CancellationToken cancellationToken
    )
    {
        if (Options.Fetch != null)
        {
            return SendAsync(url, accept, cancellationToken);
        }

        lock (s_requestCache)
        {
            var now = Stopwatch.GetTimestamp() * 1000 / Stopwatch.Frequency;
            if (s_requestCache.TryGetValue(url, out var cached) && cached.Expires > now)
            {
                return cached.Page;
            }

            s_requestCache.Remove(url);

            // The shared request must not be tied to the first caller's token.
            var page = SendAsync(url, accept, CancellationToken.None);
            var entry = new RequestCacheEntry(now + RequestCacheTtlMs, page);
            s_requestCache[url] = entry;

            // A rejected fetch is cached only long enough to absorb the retry burst, so a transient error does not stick to a
            // long-lived process.
            _ = page.ContinueWith(
                _ =>
                {
                    lock (s_requestCache)
                    {
                        entry.Expires =
                            Stopwatch.GetTimestamp() * 1000 / Stopwatch.Frequency
                            + RequestErrorTtlMs;
                    }
                },
                CancellationToken.None,
                TaskContinuationOptions.OnlyOnFaulted
                    | TaskContinuationOptions.ExecuteSynchronously,
                TaskScheduler.Default
            );

            while (s_requestCache.Count > MaxCacheEntries)
            {
                // Dictionary order is insertion order until a removal, which is the closest to the JS Map.
                s_requestCache.Remove(s_requestCache.Keys.First());
            }

            return page;
        }
    }

    private async Task<RedditPage> SendAsync(
        string url,
        string accept,
        CancellationToken cancellationToken
    )
    {
        var headers = new HeaderCollection();
        headers.Add("User-Agent", UserAgent);
        headers.Add("Accept", accept);

        // Without a deadline a hung connection pins this extractor, and with it the whole source Document, for as long as the
        // socket lives.
        using var cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        cts.CancelAfter(RequestTimeoutMs);

        var response = await Fetch(url, new DownloadRequest(headers, cts.Token))
            .ConfigureAwait(false);

        // The response carries no final URL, so the login wall is told apart by the missing post (see TryOldRedditAsync).
        var wanted = response.Ok;

        return new RedditPage(
            response.Ok,
            response.Status,
            url,
            wanted && response.Body != null ? Encoding.UTF8.GetString(response.Body) : string.Empty
        );
    }

    // Anonymous requests to old.reddit.com are redirected to /login/. Fetch follows that redirect, so the login page arrives
    // as a 200 and is only distinguishable by the final URL. That URL is caller-supplied via options.fetch, so it may be
    // absent or unparseable.
    private static bool IsLoginWall(string finalUrl) =>
        Uri.TryCreate(finalUrl, UriKind.Absolute, out var uri)
        && s_loginPath.IsMatch(uri.AbsolutePath);

    // Decode the XML entities Atom uses to escape markup. Single-pass so that an escaped entity in the source (&amp;lt;)
    // decodes to &lt; rather than <. Markup goes on to be parsed as HTML, but plain fields like titles are used as-is, so
    // numeric references are resolved here too.
    private static string DecodeXmlEntities(string value) => s_entities.Replace(value, match =>
        {
            var dec = match.Groups[1];
            var hex = match.Groups[2];
            if (dec.Success || hex.Success)
            {
                var codePoint = dec.Success
                    ? long.Parse(dec.Value, CultureInfo.InvariantCulture)
                    : long.Parse(hex.Value, NumberStyles.HexNumber, CultureInfo.InvariantCulture);

                // String.fromCodePoint throws a RangeError for an invalid code point.
                if (codePoint > 0x10FFFF)
                {
                    throw new ArgumentOutOfRangeException(
                        nameof(value),
                        "Invalid code point " + codePoint
                    );
                }

                return char.ConvertFromUtf32((int)codePoint);
            }

            return match.Value switch
            {
                "&lt;" => "<",
                "&gt;" => ">",
                "&quot;" => "\"",
                "&apos;" => "'",
                "&amp;" => "&",
                _ => match.Value,
            };
        });

    private static IDocument ParseDocument(string html) => new HtmlParser().ParseDocument(html);

    private ExtractorResult ExtractFeed(string xml)
    {
        var includeReplies = Options.IncludeReplies != IncludeReplies.None;

        // Building an entry parses and reserializes its body, so discard the ones this parse does not want before paying for
        // them.
        var entries = xml.Split(["<entry>"], StringSplitOptions.None)
            .Skip(1)
            .Where(entry =>
            {
                var id = Field(entry, @"<id>([\s\S]*?)</id>");
                return id.StartsWith("t3_", StringComparison.Ordinal)
                    || (includeReplies && id.StartsWith("t1_", StringComparison.Ordinal));
            })
            .Select(ParseFeedEntry)
            .ToList();

        var post = entries.Find(entry => entry.Id.StartsWith("t3_", StringComparison.Ordinal));
        var postBody = post?.Content ?? string.Empty;
        var comments = DefuddleComments.BuildCommentTree(
            entries
                .Where(entry => entry.Id.StartsWith("t1_", StringComparison.Ordinal))
                .Select(entry => new CommentData
                {
                    Author = entry.Author,
                    Date = entry.Date,
                    Content = entry.Content,

                    // The feed carries no parent links, so replies cannot be nested the way the old.reddit DOM allows.
                    Depth = 0,
                    Url = entry.Url.Length > 0 ? entry.Url : null,
                })
        );

        return BuildResult(
            postBody,
            comments,
            new RedditMeta(
                post?.Title ?? string.Empty,
                post?.Author ?? string.Empty,
                GetSubreddit()
            )
        );
    }

    private static string Field(string entry, string pattern)
    {
        var match = Regex.Match(entry, pattern, RegexOptions.None, s_timeout);
        return match.Success ? match.Groups[1].Value.Trim() : string.Empty;
    }

    private FeedEntry ParseFeedEntry(string entry)
    {
        var date = Field(entry, @"<updated>([\s\S]*?)</updated>");
        return new FeedEntry(
            Field(entry, @"<id>([\s\S]*?)</id>"),
            s_leadingUserPrefix.Replace(
                DecodeXmlEntities(Field(entry, @"<author>[\s\S]*?<name>([\s\S]*?)</name>")),
                string.Empty
            ),
            DecodeXmlEntities(Field(entry, @"<title>([\s\S]*?)</title>")),
            date.Split('T')[0],
            DecodeXmlEntities(Field(entry, "<link[^>]*href=\"([^\"]*)\"")),
            FeedContentHtml(Field(entry, @"<content[^>]*>([\s\S]*?)</content>"))
        );
    }

    private static readonly Regex s_leadingUserPrefix = new(@"^/u/", RegexOptions.None, s_timeout);

    // Feed entry bodies are HTML escaped into the XML and wrap the real content in the same div.md the old.reddit DOM uses,
    // so unwrap to match.
    private string FeedContentHtml(string escaped)
    {
        if (escaped.Length == 0)
        {
            return string.Empty;
        }

        var container = Document.CreateElement("div");
        container.InnerHtml = DecodeXmlEntities(escaped);
        var body = container.QuerySelector(".md");
        return body != null ? body.InnerHtml : container.InnerHtml;
    }

    public override ExtractorResult Extract()
    {
        if (_isOldReddit)
        {
            return ExtractOldReddit(Document);
        }

        var postTitle = Document.QuerySelector("h1")?.TextContent.Trim() ?? string.Empty;
        var subreddit = GetSubreddit();
        var postAuthor = GetPostAuthor();
        var postContent = GetPostContent();
        var description = CreateDescription(postContent);

        // Extract any comments already in the DOM (browser renders these via JS; SSR/Node HTML won't have them, so comments
        // will be empty there).
        var comments =
            Options.IncludeReplies != IncludeReplies.None ? ExtractComments() : string.Empty;

        // If the content is empty (link/image post with no body and no DOM comments), parseAsync() falls through to
        // extractAsync(), which tries old.reddit.com and then the Atom feed.
        return BuildResult(
            postContent,
            comments,
            new RedditMeta(postTitle, postAuthor, subreddit),
            description
        );
    }

    // Every source — the rendered DOM, old.reddit.com and the feed — differs only in where the title, author and body come
    // from, so they share one result shape.
    private ExtractorResult BuildResult(
        string postBody,
        string comments,
        RedditMeta meta,
        string? description = null
    )
    {
        var contentHtml = CreateContentHtml(postBody, comments);
        return new ExtractorResult
        {
            Content = contentHtml,
            ContentHtml = contentHtml,
            ExtractedContent = new Dictionary<string, string>
            {
                ["postId"] = GetPostId(),
                ["subreddit"] = meta.Subreddit,
                ["postAuthor"] = meta.Author,
            },
            Variables = new Dictionary<string, string>
            {
                ["title"] = meta.Title,
                ["author"] = meta.Author,
                ["site"] = $"r/{meta.Subreddit}",
                ["description"] = description ?? CreateDescription(postBody),
            },
        };
    }

    private ExtractorResult ExtractOldReddit(IParentNode root)
    {
        var thingLink = root.QuerySelector(".thing.link");
        var postTitle = thingLink?.QuerySelector("a.title")?.TextContent.Trim() ?? string.Empty;
        var postAuthor = thingLink?.GetAttribute("data-author") ?? string.Empty;
        var subreddit = thingLink?.GetAttribute("data-subreddit") ?? string.Empty;
        var postBodyEl = thingLink?.QuerySelector(".usertext-body .md");
        var postBody = postBodyEl?.InnerHtml ?? string.Empty;

        var comments = string.Empty;
        if (Options.IncludeReplies != IncludeReplies.None)
        {
            var commentArea = root.QuerySelector(".commentarea .sitetable");
            comments = DefuddleComments.BuildCommentTree(
                commentArea != null ? CollectOldRedditComments(commentArea) : []
            );
        }

        return BuildResult(postBody, comments, new RedditMeta(postTitle, postAuthor, subreddit));
    }

    private string GetPostContent()
    {
        var textBodyEl = _shredditPost?.QuerySelector("[slot=\"text-body\"]");
        var textBody = textBodyEl?.InnerHtml ?? string.Empty;
        var mediaBody = _shredditPost?.QuerySelector("#post-image")?.OuterHtml ?? string.Empty;
        return textBody + mediaBody;
    }

    private static string CreateContentHtml(string postContent, string comments) =>
        DefuddleComments.BuildContentHtml("reddit", postContent, comments);

    private string ExtractComments() =>
        ProcessComments(Document.QuerySelectorAll("shreddit-comment"));

    private string GetPostId()
    {
        var match = s_postId.Match(Url);
        return match.Success ? match.Groups[1].Value : string.Empty;
    }

    private string GetSubreddit()
    {
        var match = s_subreddit.Match(Url);
        return match.Success ? match.Groups[1].Value : string.Empty;
    }

    private string GetPostAuthor() => _shredditPost?.GetAttribute("author") ?? string.Empty;

    private string CreateDescription(string postContent)
    {
        if (postContent.Length == 0)
        {
            return string.Empty;
        }

        var tempDiv = Document.CreateElement("div");
        tempDiv.InnerHtml = postContent;
        var text = tempDiv.TextContent.Trim();
        return s_whitespace.Replace(text.Length > 140 ? text.Substring(0, 140) : text, " ");
    }

    // Maps to the toISOString().split('T')[0] of a parsed date. An unparseable date is a RangeError upstream.
    private static string ToIsoDate(string value)
    {
        if (
            !DateTimeOffset.TryParse(
                value,
                CultureInfo.InvariantCulture,
                DateTimeStyles.AssumeUniversal,
                out var date
            )
        )
        {
            throw new FormatException($"Invalid time value: {value}");
        }

        return date.UtcDateTime.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
    }

    private static List<CommentData> CollectOldRedditComments(IElement container, int depth = 0)
    {
        var result = new List<CommentData>();
        var comments = container.QuerySelectorAll(":scope > .thing.comment");

        foreach (var comment in comments)
        {
            var author = comment.GetAttribute("data-author") ?? string.Empty;
            var permalink = comment.GetAttribute("data-permalink") ?? string.Empty;
            var score = comment.QuerySelector(".entry .tagline .score.unvoted")?.TextContent.Trim()
                ?? string.Empty;
            var timeEl = comment.QuerySelector(".entry .tagline time[datetime]");
            var datetime = timeEl?.GetAttribute("datetime") ?? string.Empty;
            var date = datetime.Length > 0 ? ToIsoDate(datetime) : string.Empty;
            var bodyEl = comment.QuerySelector(".entry .usertext-body .md");
            var body = bodyEl?.InnerHtml ?? string.Empty;

            result.Add(
                new CommentData
                {
                    Author = author,
                    Date = date,
                    Content = body,
                    Depth = depth,
                    Score = score.Length > 0 ? score : null,
                    Url = permalink.Length > 0 ? $"https://reddit.com{permalink}" : null,
                }
            );

            var childContainer = comment.QuerySelector(".child > .sitetable");
            if (childContainer != null)
            {
                result.AddRange(CollectOldRedditComments(childContainer, depth + 1));
            }
        }

        return result;
    }

    private static string ProcessComments(IEnumerable<IElement> comments)
    {
        var commentData = new List<CommentData>();

        foreach (var comment in comments)
        {
            var depth = int.TryParse(
                comment.GetAttribute("depth"),
                NumberStyles.Integer,
                CultureInfo.InvariantCulture,
                out var parsedDepth
            )
                ? parsedDepth
                : 0;
            var author = comment.GetAttribute("author") ?? string.Empty;
            var scoreAttribute = comment.GetAttribute("score");
            var score = string.IsNullOrEmpty(scoreAttribute) ? "0" : scoreAttribute;
            var permalink = comment.GetAttribute("permalink") ?? string.Empty;
            var commentEl = comment.QuerySelector("[slot=\"comment\"]");
            var content = commentEl?.InnerHtml ?? string.Empty;
            var created = comment.GetAttribute("created");
            var timestamp = !string.IsNullOrEmpty(created)
                ? created
                : comment.QuerySelector("time")?.GetAttribute("datetime") ?? string.Empty;
            var date = !string.IsNullOrEmpty(timestamp) ? ToIsoDate(timestamp!) : string.Empty;

            commentData.Add(
                new CommentData
                {
                    Author = author,
                    Date = date,
                    Content = content,
                    Depth = depth,
                    Score = $"{score} points",
                    Url = permalink.Length > 0 ? $"https://reddit.com{permalink}" : null,
                }
            );
        }

        return DefuddleComments.BuildCommentTree(commentData);
    }

    private sealed record RedditPage(bool Ok, int Status, string Url, string Text);

    private sealed record RedditMeta(string Title, string Author, string Subreddit);

    private sealed record FeedEntry(
        string Id,
        string Author,
        string Title,
        string Date,
        string Url,
        string Content
    );

    private sealed class RequestCacheEntry(long expires, Task<RedditPage> page)
    {
        public long Expires { get; set; } = expires;

        public Task<RedditPage> Page { get; } = page;
    }
}
