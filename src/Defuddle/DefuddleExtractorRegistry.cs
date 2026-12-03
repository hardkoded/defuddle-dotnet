// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using AngleSharp.Dom;

namespace Defuddle;

/// <summary>Creates an extractor. Stands for the <c>extractor</c> class constructor of an <c>ExtractorMapping</c>.</summary>
internal delegate BaseExtractor ExtractorFactory(
    IDocument document,
    string url,
    IReadOnlyList<JsonNode?>? schemaOrgData,
    ExtractorOptions? options
);

/// <summary>
/// Maps URL patterns to an extractor. A pattern is a string (matched as a substring of the host name) or a
/// <see cref="Regex"/> (matched against the whole URL). Maps to <c>ExtractorMapping</c> in <c>defuddle/src/extractor-registry.ts</c>.
/// </summary>
internal sealed class ExtractorMapping
{
    public IReadOnlyList<object> Patterns { get; init; } = [];

    public ExtractorFactory Extractor { get; init; } = null!;
}

/// <summary>Finds the site extractor of a URL. Maps to <c>ExtractorRegistry</c> in <c>defuddle/src/extractor-registry.ts</c>.</summary>
internal static class ExtractorRegistry
{
    private static readonly TimeSpan s_timeout = TimeSpan.FromSeconds(2);

    private static readonly List<ExtractorMapping> s_mappings = [];

    static ExtractorRegistry()
    {
        Initialize();
    }

    /// <summary>Registers all extractors with their URL patterns. Maps to <c>initialize</c>.</summary>
    public static void Initialize()
    {
        // The site extractors are registered here, in upstream order, as they are ported (see the Web fetch issues of #1832).
        // An extractor registered earlier takes priority. The BBCode data extractor matches every URL, so it stays last:
        // register an extractor ported later before it.

        // X Article extractor must be registered BEFORE Twitter to take priority.
        // DOM-based CanExtract() determines if page has article content.
        Register(
            new ExtractorMapping
            {
                Patterns = ["x.com", "twitter.com"],
                Extractor = (document, url, schemaOrgData, options) =>
                    new XArticleExtractor(document, url, schemaOrgData, options),
            }
        );
        Register(
            new ExtractorMapping
            {
                Patterns = ["twitter.com", new Regex(@"/x\.com/.*", RegexOptions.None, s_timeout)],
                Extractor = (document, url, schemaOrgData, options) =>
                    new TwitterExtractor(document, url, schemaOrgData, options),
            }
        );
        Register(
            new ExtractorMapping
            {
                Patterns = ["x.com", "twitter.com"],
                Extractor = (document, url, schemaOrgData, options) =>
                    new XOembedExtractor(document, url, schemaOrgData, options),
            }
        );
        Register(
            new ExtractorMapping
            {
                Patterns = ["mail.google.com"],
                Extractor = (document, url, schemaOrgData, options) =>
                    new GmailExtractor(document, url, schemaOrgData, options),
            }
        );
        Register(
            new ExtractorMapping
            {
                Patterns =
                [
                    "reddit.com",
                    "old.reddit.com",
                    "new.reddit.com",
                    new Regex(@"^https://[^/]+\.reddit\.com", RegexOptions.None, s_timeout),
                ],
                Extractor = (document, url, schemaOrgData, options) =>
                    new RedditExtractor(document, url, schemaOrgData, options),
            }
        );
        Register(
            new ExtractorMapping
            {
                Patterns =
                [
                    "youtube.com",
                    "youtu.be",
                    new Regex(@"youtube\.com/watch\?v=.*", RegexOptions.None, s_timeout),
                    new Regex(@"youtu\.be/.*", RegexOptions.None, s_timeout),
                ],
                Extractor = (document, url, schemaOrgData, options) =>
                    new YoutubeExtractor(document, url, schemaOrgData, options),
            }
        );
        Register(
            new ExtractorMapping
            {
                Patterns =
                [
                    "bilibili.com",
                    new Regex(
                        @"www\.bilibili\.com/video/BV[0-9A-Za-z]+",
                        RegexOptions.None,
                        s_timeout
                    ),
                ],
                Extractor = (document, url, schemaOrgData, options) =>
                    new BilibiliExtractor(document, url, schemaOrgData, options),
            }
        );
        Register(
            new ExtractorMapping
            {
                Patterns = ["news.ycombinator.com"],
                Extractor = (document, url, schemaOrgData, options) =>
                    new HackerNewsExtractor(document, url, schemaOrgData, options),
            }
        );
        Register(
            new ExtractorMapping
            {
                Patterns =
                [
                    new Regex(@"^https?://chatgpt\.com/(c|share)/.*", RegexOptions.None, s_timeout),
                ],
                Extractor = (document, url, schemaOrgData, options) =>
                    new ChatGPTExtractor(document, url, schemaOrgData, options),
            }
        );
        Register(
            new ExtractorMapping
            {
                Patterns =
                [
                    "claude.ai",
                    new Regex(
                        @"^https?://claude\.ai/(chat|share)/.*",
                        RegexOptions.None,
                        s_timeout
                    ),
                ],
                Extractor = (document, url, schemaOrgData, options) =>
                    new ClaudeExtractor(document, url, schemaOrgData, options),
            }
        );
        Register(
            new ExtractorMapping
            {
                Patterns =
                [
                    new Regex(
                        @"^https?://grok\.com/(chat|share)(/.*)?\z",
                        RegexOptions.None,
                        s_timeout
                    ),
                ],
                Extractor = (document, url, schemaOrgData, options) =>
                    new GrokExtractor(document, url, schemaOrgData, options),
            }
        );
        Register(
            new ExtractorMapping
            {
                Patterns =
                [
                    new Regex(
                        @"^https?://gemini\.google\.com/app/.*",
                        RegexOptions.None,
                        s_timeout
                    ),
                ],
                Extractor = (document, url, schemaOrgData, options) =>
                    new GeminiExtractor(document, url, schemaOrgData, options),
            }
        );
        Register(
            new ExtractorMapping
            {
                Patterns =
                [
                    "github.com",
                    new Regex(@"^https?://github\.com/.*", RegexOptions.None, s_timeout),
                ],
                Extractor = (document, url, schemaOrgData, options) =>
                    new GitHubExtractor(document, url, schemaOrgData, options),
            }
        );
        Register(
            new ExtractorMapping
            {
                Patterns =
                [
                    "medium.com",
                    new Regex(@"\.medium\.com", RegexOptions.None, s_timeout),
                ],
                Extractor = (document, url, schemaOrgData, options) =>
                    new MediumExtractor(document, url, schemaOrgData, options),
            }
        );
        Register(
            new ExtractorMapping
            {
                Patterns = ["wiki.c2.com"],
                Extractor = (document, url, schemaOrgData, options) =>
                    new C2WikiExtractor(document, url, schemaOrgData, options),
            }
        );
        Register(
            new ExtractorMapping
            {
                Patterns =
                [
                    new Regex(
                        @"^https?://substack\.com/@[^/]+/note/.+",
                        RegexOptions.None,
                        s_timeout
                    ),
                    new Regex(
                        @"^https?://substack\.com/home/post/p-\d+",
                        RegexOptions.None,
                        s_timeout
                    ),
                    "substack.com",
                ],
                Extractor = (document, url, schemaOrgData, options) =>
                    new SubstackExtractor(document, url, schemaOrgData, options),
            }
        );
        Register(
            new ExtractorMapping
            {
                Patterns = ["nytimes.com"],
                Extractor = (document, url, schemaOrgData, options) =>
                    new NytimesExtractor(document, url, schemaOrgData, options),
            }
        );
        Register(
            new ExtractorMapping
            {
                Patterns = ["wikipedia.org"],
                Extractor = (document, url, schemaOrgData, options) =>
                    new WikipediaExtractor(document, url, schemaOrgData, options),
            }
        );
        Register(
            new ExtractorMapping
            {
                Patterns = ["linkedin.com"],
                Extractor = (document, url, schemaOrgData, options) =>
                    new LinkedInExtractor(document, url, schemaOrgData, options),
            }
        );
        Register(
            new ExtractorMapping
            {
                Patterns = [new Regex(@"/@[^/]+/\d+", RegexOptions.None, s_timeout)],
                Extractor = (document, url, schemaOrgData, options) =>
                    new MastodonExtractor(document, url, schemaOrgData, options),
            }
        );
        Register(
            new ExtractorMapping
            {
                Patterns = ["threads.net", "www.threads.com", "threads.com"],
                Extractor = (document, url, schemaOrgData, options) =>
                    new ThreadsExtractor(document, url, schemaOrgData, options),
            }
        );
        Register(
            new ExtractorMapping
            {
                Patterns = ["bsky.app"],
                Extractor = (document, url, schemaOrgData, options) =>
                    new BlueskyExtractor(document, url, schemaOrgData, options),
            }
        );
        Register(
            new ExtractorMapping
            {
                Patterns = [new Regex(@"/t/[^/]+/\d+", RegexOptions.None, s_timeout)],
                Extractor = (document, url, schemaOrgData, options) =>
                    new DiscourseExtractor(document, url, schemaOrgData, options),
            }
        );
        Register(
            new ExtractorMapping
            {
                Patterns = ["leetcode.com"],
                Extractor = (document, url, schemaOrgData, options) =>
                    new LeetCodeExtractor(document, url, schemaOrgData, options),
            }
        );
        Register(
            new ExtractorMapping
            {
                Patterns = ["lwn.net"],
                Extractor = (document, url, schemaOrgData, options) =>
                    new LwnExtractor(document, url, schemaOrgData, options),
            }
        );
        Register(
            new ExtractorMapping
            {
                Patterns = [new Regex(".*", RegexOptions.None, s_timeout)],
                Extractor = (document, url, schemaOrgData, options) =>
                    new BbcodeDataExtractor(document, url, schemaOrgData, options),
            }
        );
    }

    public static void Register(ExtractorMapping mapping)
    {
        lock (s_mappings)
        {
            s_mappings.Add(mapping);
        }
    }

    /// <summary>Removes a mapping, so a test can leave the registry as it found it.</summary>
    internal static bool Unregister(ExtractorMapping mapping)
    {
        lock (s_mappings)
        {
            return s_mappings.Remove(mapping);
        }
    }

    public static BaseExtractor? FindExtractor(
        IDocument document,
        string url,
        IReadOnlyList<JsonNode?>? schemaOrgData,
        ExtractorOptions? options
    ) => FindByPredicate(document, url, schemaOrgData, e => e.CanExtract(), options);

    public static BaseExtractor? FindAsyncExtractor(
        IDocument document,
        string url,
        IReadOnlyList<JsonNode?>? schemaOrgData,
        ExtractorOptions? options
    ) => FindByPredicate(document, url, schemaOrgData, e => e.CanExtractAsync(), options);

    public static BaseExtractor? FindPreferredAsyncExtractor(
        IDocument document,
        string url,
        IReadOnlyList<JsonNode?>? schemaOrgData,
        ExtractorOptions? options
    ) =>
        FindByPredicate(
            document,
            url,
            schemaOrgData,
            e => e.CanExtractAsync() && e.PrefersAsync(),
            options
        );

    private static BaseExtractor? FindByPredicate(
        IDocument document,
        string url,
        IReadOnlyList<JsonNode?>? schemaOrgData,
        Func<BaseExtractor, bool> predicate,
        ExtractorOptions? options
    )
    {
        // An invalid URL (new URL throws upstream) finds no extractor.
        if (!Uri.TryCreate(url, UriKind.Absolute, out var parsed))
        {
            return null;
        }

        try
        {
            var domain = parsed.IdnHost;
            ExtractorMapping[] mappings;
            lock (s_mappings)
            {
                mappings = [.. s_mappings];
            }

            foreach (var mapping in mappings)
            {
                var matches = mapping.Patterns.Any(pattern =>
                    pattern is Regex regex
                        ? regex.IsMatch(url)
                        : domain.Contains((string)pattern, StringComparison.Ordinal)
                );

                if (!matches)
                {
                    continue;
                }

                var instance = mapping.Extractor(document, url, schemaOrgData, options);
                if (predicate(instance))
                {
                    return instance;
                }
            }
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            // Upstream logs the error and finds no extractor.
            return null;
        }

        return null;
    }
}
