// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using AngleSharp.Dom;
using AngleSharp.Html.Parser;
using Defuddle;

namespace Defuddle.Tests;

/// <summary>
/// Tests of the defuddle extractor pipeline (<c>extractors/_base</c>, <c>extractor-registry</c>, <c>utils/comments</c>). Defuddle's own
/// tests are not part of vercel/ai, so these have no upstream <c>it</c> to port.
/// </summary>
public sealed class ExtractorPipelineTests
{
    private const string Html =
        "<html><head><title>Page</title></head><body><p>generic</p></body></html>";

    private sealed class StubExtractor(
        IDocument document,
        string url,
        IReadOnlyList<JsonNode?>? schemaOrgData,
        ExtractorOptions? options,
        Func<ExtractorResult> extract,
        bool canExtract = true,
        bool canExtractAsync = false,
        bool prefersAsync = false
    ) : BaseExtractor(document, url, schemaOrgData, options)
    {
        public ExtractorOptions ReceivedOptions => Options;

        public override bool CanExtract() => canExtract;

        public override ExtractorResult Extract() => extract();

        public override bool CanExtractAsync() => canExtractAsync;

        public override bool PrefersAsync() => prefersAsync;
    }

    private static ExtractorMapping Mapping(
        object pattern,
        Func<ExtractorResult> extract,
        bool canExtract = true,
        bool canExtractAsync = false,
        bool prefersAsync = false
    ) =>
        new()
        {
            Patterns = [pattern],
            Extractor = (document, url, schema, options) =>
                new StubExtractor(
                    document,
                    url,
                    schema,
                    options,
                    extract,
                    canExtract,
                    canExtractAsync,
                    prefersAsync
                ),
        };

    private static ExtractorResult Result(
        string html,
        string? selector = null,
        string? title = null
    ) =>
        new()
        {
            Content = html,
            ContentHtml = html,
            ContentSelector = selector,
            Variables = title == null ? null : new Dictionary<string, string> { ["title"] = title },
        };

    private static T WithMapping<T>(ExtractorMapping mapping, Func<T> action)
    {
        ExtractorRegistry.Register(mapping);
        try
        {
            return action();
        }
        finally
        {
            ExtractorRegistry.Unregister(mapping);
        }
    }

    private static IDocument Parse(string html = Html) => new HtmlParser().ParseDocument(html);

    [Fact]
    public void Registry_matches_a_string_pattern_against_the_host_and_a_regex_against_the_url()
    {
        var host = Mapping("host-pattern.test", () => Result("<p>x</p>"));
        var regex = Mapping(new Regex(@"^https://regex\.test/a/\d+"), () => Result("<p>x</p>"));
        ExtractorRegistry.Register(host);
        ExtractorRegistry.Register(regex);
        try
        {
            var document = Parse();
            Assert.NotNull(
                ExtractorRegistry.FindExtractor(
                    document,
                    "https://www.host-pattern.test/p",
                    null,
                    null
                )
            );
            // A host pattern is not matched against the path.
            Assert.Null(
                ExtractorRegistry.FindExtractor(
                    document,
                    "https://other.test/host-pattern.test",
                    null,
                    null
                )
            );
            Assert.NotNull(
                ExtractorRegistry.FindExtractor(document, "https://regex.test/a/12", null, null)
            );
            Assert.Null(
                ExtractorRegistry.FindExtractor(document, "https://regex.test/b/12", null, null)
            );
            Assert.Null(ExtractorRegistry.FindExtractor(document, "not a url", null, null));
        }
        finally
        {
            ExtractorRegistry.Unregister(host);
            ExtractorRegistry.Unregister(regex);
        }
    }

    [Fact]
    public void Registry_skips_a_mapping_whose_extractor_cannot_extract_and_prefers_the_first_match()
    {
        var first = Mapping("skip.test", () => Result("<p>first</p>"), canExtract: false);
        var second = Mapping("skip.test", () => Result("<p>second</p>"));
        ExtractorRegistry.Register(first);
        ExtractorRegistry.Register(second);
        try
        {
            var found = ExtractorRegistry.FindExtractor(Parse(), "https://skip.test/", null, null);
            Assert.Equal("<p>second</p>", found!.Extract().ContentHtml);
        }
        finally
        {
            ExtractorRegistry.Unregister(first);
            ExtractorRegistry.Unregister(second);
        }
    }

    [Fact]
    public void Registry_finds_async_and_preferred_async_extractors()
    {
        var syncOnly = Mapping("async.test", () => Result("<p>x</p>"));
        var asyncOnly = Mapping("async.test", () => Result("<p>x</p>"), canExtractAsync: true);
        var preferred = Mapping(
            "async.test",
            () => Result("<p>x</p>"),
            canExtractAsync: true,
            prefersAsync: true
        );
        foreach (var mapping in new[] { syncOnly, asyncOnly, preferred })
        {
            ExtractorRegistry.Register(mapping);
        }

        try
        {
            var document = Parse();
            const string url = "https://async.test/";
            Assert.NotNull(ExtractorRegistry.FindExtractor(document, url, null, null));
            var async = ExtractorRegistry.FindAsyncExtractor(document, url, null, null);
            Assert.True(async!.CanExtractAsync());
            Assert.False(async.PrefersAsync());
            var preferredFound = ExtractorRegistry.FindPreferredAsyncExtractor(
                document,
                url,
                null,
                null
            );
            Assert.True(preferredFound!.PrefersAsync());
        }
        finally
        {
            foreach (var mapping in new[] { syncOnly, asyncOnly, preferred })
            {
                ExtractorRegistry.Unregister(mapping);
            }
        }
    }

    [Fact]
    public async Task Base_extractor_extracts_async_by_calling_the_sync_extract()
    {
        var mapping = Mapping("base.test", () => Result("<p>sync</p>"));
        var extractor = WithMapping(mapping, () =>
            ExtractorRegistry.FindExtractor(Parse(), "https://base.test/", null, null)
        );
        Assert.False(extractor!.CanExtractAsync());
        Assert.False(extractor.PrefersAsync());
        Assert.Equal("<p>sync</p>", (await extractor.ExtractAsync()).ContentHtml);
    }

    [Fact]
    public void Build_comment_tree_nests_replies_in_blockquotes()
    {
        CommentData Comment(string author, int depth) =>
            new()
            {
                Author = author,
                Date = "today",
                Content = "<p>" + author + "</p>",
                Depth = depth,
            };

        var html = DefuddleComments.BuildCommentTree([
            Comment("a", 0),
            Comment("b", 1),
            Comment("c", 2),
            Comment("d", 1),
            Comment("e", 0),
        ]);
        var stripped = Regex.Replace(
            html,
            "<div class=\"comment\">.*?</div>\\s*</div>",
            "C",
            RegexOptions.Singleline
        );

        // depth 2 → 1 → 1 reopens a level; a depth 0 comment closes everything.
        Assert.Equal(
            "<blockquote>C<blockquote>C<blockquote>C</blockquote></blockquote><blockquote>C</blockquote></blockquote><blockquote>C</blockquote>",
            Normalize(stripped)
        );
    }

    private static string Normalize(string html) => Regex.Replace(html, "\\s+", string.Empty);

    [Fact]
    public void Build_comment_links_the_date_when_the_url_is_safe_and_shows_the_score()
    {
        var linked = DefuddleComments.BuildComment(
            new CommentData
            {
                Author = "A<b>",
                Date = "d",
                Content = "<p>c</p>",
                Url = "https://example.com/c",
                Score = "5 points",
            }
        );
        Assert.Contains("<strong>A&lt;b&gt;</strong>", linked);
        Assert.Contains("<a href=\"https://example.com/c\" class=\"comment-link\">d</a>", linked);
        Assert.Contains(" · <span class=\"comment-points\">5 points</span>", linked);

        var unsafeUrl = DefuddleComments.BuildComment(
            new CommentData
            {
                Author = "A",
                Date = "d",
                Content = "",
                Url = "javascript:alert(1)",
            }
        );
        Assert.Contains("<span class=\"comment-date\">d</span>", unsafeUrl);
        Assert.DoesNotContain("javascript:", unsafeUrl);
        Assert.DoesNotContain("comment-points", unsafeUrl);
    }

    [Fact]
    public void Build_content_html_wraps_the_post_and_adds_the_comments_section_only_with_comments()
    {
        var without = DefuddleComments.BuildContentHtml("reddit", "<p>post</p>", null);
        Assert.StartsWith("<article data-defuddle>", without);
        Assert.Contains("<div class=\"reddit post\">", without);
        Assert.DoesNotContain("comments", without);

        var with = DefuddleComments.BuildContentHtml(
            "reddit",
            "<p>post</p>",
            "<blockquote></blockquote>"
        );
        Assert.Contains("<div class=\"reddit comments\">", with);
        Assert.Contains("<h2>Comments</h2>", with);
    }

    [Fact]
    public void Build_quoted_post_skips_an_unsafe_url()
    {
        var html = DefuddleComments.BuildQuotedPost(
            new QuotedPostData
            {
                Author = "A",
                Date = "d",
                Content = "<p>q</p>",
                Url = "javascript:alert(1)",
            }
        );
        Assert.Equal(
            "<blockquote class=\"quoted-post\"><p><strong>A</strong> · d</p><p>q</p></blockquote>",
            html
        );
    }

    [Theory]
    [InlineData("reddit", true)]
    [InlineData("comments", true)]
    [InlineData("comment-author", true)]
    [InlineData("post-content", true)]
    [InlineData("quoted-post", true)]
    [InlineData("x-article-body", true)]
    [InlineData("postal", false)]
    [InlineData("sidebar", false)]
    public void Is_extractor_class_keeps_the_extractor_vocabulary(string token, bool expected) =>
        Assert.Equal(expected, DefuddleComments.IsExtractorClass(token));

    [Fact]
    public void Site_extractor_output_is_sanitized_standardized_and_converted_to_markdown()
    {
        var mapping = Mapping("sanitize.test", () =>
            Result(
                "<div class=\"page-class reddit\" onclick=\"x()\" data-x=\"1\"><p>Hello <a href=\"javascript:alert(1)\">link</a> <a href=\"/rel\">rel</a></p><script>bad()</script><div></div><p>a<br><br><br><br>b</p></div>",
                title: "From extractor"
            )
        );
        var (title, content) = WithMapping(mapping, () =>
            DefuddlePipeline.ToMarkdown(Html, "https://sanitize.test/dir/page", null)
        );

        Assert.Equal("From extractor", title);
        Assert.Contains("Hello link [rel](https://sanitize.test/rel)", content);
        Assert.DoesNotContain("javascript", content);
        Assert.DoesNotContain("bad()", content);
        Assert.DoesNotContain("generic", content);
    }

    [Fact]
    public void Site_extractor_with_a_content_selector_runs_the_pipeline_on_that_element()
    {
        var mapping = Mapping("selector.test", () => Result("", "#chosen"));
        var html =
            "<html><head><title>Page</title></head><body><article><p>main article text that is long enough to win</p></article><div id=\"chosen\"><p>chosen element</p></div></body></html>";
        var (title, content) = WithMapping(mapping, () =>
            DefuddlePipeline.ToMarkdown(html, "https://selector.test/", null)
        );

        Assert.Equal("Page", title);
        Assert.Contains("chosen element", content);
        Assert.DoesNotContain("main article", content);
    }

    [Fact]
    public void Extractors_that_cannot_extract_leave_the_generic_pipeline_in_charge()
    {
        var mapping = Mapping("generic.test", () => Result("<p>extractor</p>"), canExtract: false);
        var (_, content) = WithMapping(mapping, () =>
            DefuddlePipeline.ToMarkdown(Html, "https://generic.test/", null)
        );

        Assert.Contains("generic", content);
    }

    [Fact]
    public void Extractor_receives_the_include_replies_and_language_options()
    {
        StubExtractor? captured = null;
        var mapping = new ExtractorMapping
        {
            Patterns = ["options.test"],
            Extractor = (document, url, schema, options) =>
                captured = new StubExtractor(document, url, schema, options, () =>
                    Result("<p>x</p>")
                ),
        };
        WithMapping(mapping, () =>
            DefuddlePipeline.ToMarkdown(
                Html,
                "https://options.test/",
                new DefuddleOptions { Language = "fr", IncludeReplies = IncludeReplies.All }
            )
        );

        Assert.Equal("fr", captured!.ReceivedOptions.Language);
        Assert.Equal(IncludeReplies.All, captured.ReceivedOptions.IncludeReplies);
    }
}
