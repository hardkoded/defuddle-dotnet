// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

using AngleSharp.Dom;
using AngleSharp.Html.Parser;
using Defuddle;

namespace Defuddle.Tests;

/// <summary>
/// Tests of the defuddle GitHub and Gmail extractors (<c>extractors/github</c>, <c>extractors/gmail</c>). Defuddle's own tests are
/// not part of vercel/ai, so these have no upstream <c>it</c> to port.
/// </summary>
public sealed class GitHubGmailExtractorTests
{
    private const string IssueUrl = "https://github.com/acme/widgets/issues/42";
    private const string PullUrl = "https://github.com/acme/widgets/pull/7";

    private const string IssueHtml = """
        <html><head><title>Bug: crash · Issue #42 · acme/widgets</title>
        <meta name="octolytics-url" content="x"></head><body>
        <div data-testid="issue-title">Bug: crash</div>
        <div data-testid="issue-viewer-issue-container">
          <a data-testid="issue-body-header-author" href="/alice">alice</a>
          <relative-time datetime="2024-03-05T10:00:00Z"></relative-time>
          <div data-testid="issue-body-viewer"><div class="markdown-body"><p>It crashes.</p>
            <button>copy</button>
            <div class="highlight highlight-source-ts" data-snippet-clipboard-copy-content="let a = 1;"><pre>let <span>a</span> = 1;</pre></div>
          </div></div>
        </div>
        <div data-wrapper-timeline-id="c1"><div class="react-issue-comment">
          <a class="ActivityHeader-module__AuthorLink--iofTU" href="https://github.com/bob?tab=x">bob</a>
          <relative-time datetime="2024-03-06T23:30:00Z"></relative-time>
          <div class="markdown-body"><p>Same here.</p></div>
        </div></div>
        </body></html>
        """;

    private const string PullHtml = """
        <html><head><title>Fix crash by alice · Pull Request #7 · acme/widgets</title>
        <meta name="github-keyboard-shortcuts" content="x"></head><body>
        <div class="gh-header-title">Fix crash</div>
        <div id="pullrequest-1" class="timeline-comment">
          <a class="author">alice</a><relative-time datetime="2024-03-05T10:00:00Z"></relative-time>
          <div class="comment-body markdown-body"><p>PR body</p></div>
        </div>
        <div class="timeline-comment">
          <a class="author">bob</a><relative-time datetime="2024-03-06T10:00:00Z"></relative-time>
          <div class="comment-body markdown-body"><p>LGTM</p></div>
        </div>
        </body></html>
        """;

    private const string GmailHtml = """
        <html><head><title>Hello there - me@example.com - Gmail</title></head><body>
        <h2 class="hP">Hello there</h2>
        <div class="adn ads"><span class="gD" name="Alice" email="alice@example.com">Alice</span>
          <span class="g3" title="Mar 5, 2024, 10:00 AM">Mar 5</span>
          <div class="a3s"><div>Hi!</div><br>
            <div class="gmail_quote">On Tue Bob wrote: old</div>
            <div>&gt; quoted plain line</div><div>&nbsp;&gt; nbsp quoted line</div><div>Kept</div><br><br></div></div>
        <div class="adn ads"><span class="gD" email="bob@example.com">Bob</span>
          <div class="a3s"><div>Reply</div></div></div>
        </body></html>
        """;

    private static IDocument Parse(string html) => new HtmlParser().ParseDocument(html);

    [Fact]
    public void GitHub_extracts_an_issue_with_its_comments()
    {
        var extractor = new GitHubExtractor(Parse(IssueHtml), IssueUrl, null, null);
        Assert.True(extractor.CanExtract());

        var result = extractor.Extract();
        Assert.Equal("issue", result.ExtractedContent!["type"]);
        Assert.Equal("42", result.ExtractedContent["number"]);
        Assert.Equal("widgets", result.ExtractedContent["repository"]);
        Assert.Equal("acme", result.ExtractedContent["owner"]);
        Assert.Equal("alice", result.Variables!["author"]);
        Assert.Equal("2024-03-05T10:00:00Z", result.Variables["published"]);
        Assert.Equal("GitHub - acme/widgets", result.Variables["site"]);
        Assert.Contains("It crashes.", result.Content);
        Assert.DoesNotContain("<button", result.Content);
        Assert.Contains(
            "<pre><code class=\"language-ts\" data-lang=\"ts\">let a = 1;</code></pre>",
            result.Content
        );
        Assert.Contains("<strong>bob</strong>", result.Content);
        Assert.Contains("2024-03-06", result.Content);
        Assert.Contains("Same here.", result.Content);
    }

    [Fact]
    public void GitHub_omits_comments_when_replies_are_excluded()
    {
        var options = new ExtractorOptions { IncludeReplies = IncludeReplies.None };
        var result = new GitHubExtractor(Parse(IssueHtml), IssueUrl, null, options).Extract();
        Assert.Contains("It crashes.", result.Content);
        Assert.DoesNotContain("Same here.", result.Content);
    }

    [Fact]
    public void GitHub_extracts_a_pull_request_and_skips_the_description_in_the_comments()
    {
        var extractor = new GitHubExtractor(Parse(PullHtml), PullUrl, null, null);
        Assert.True(extractor.CanExtract());

        var result = extractor.Extract();
        Assert.Equal("pull", result.ExtractedContent!["type"]);
        Assert.Equal("7", result.ExtractedContent["number"]);
        Assert.Equal("alice", result.Variables!["author"]);
        Assert.Contains("LGTM", result.Content);
        Assert.Equal(1, CountOf(result.Content, "<div class=\"comment\">"));
    }

    [Fact]
    public void GitHub_cannot_extract_a_page_that_is_not_an_issue_or_pull_request()
    {
        var extractor = new GitHubExtractor(
            Parse(IssueHtml),
            "https://github.com/acme/widgets",
            null,
            null
        );
        Assert.False(extractor.CanExtract());
        Assert.False(
            new GitHubExtractor(
                Parse("<html><body><div data-testid=\"issue-title\"></div></body></html>"),
                IssueUrl,
                null,
                null
            ).CanExtract()
        );
    }

    [Fact]
    public void Gmail_extracts_the_thread_and_strips_quoted_history()
    {
        var extractor = new GmailExtractor(
            Parse(GmailHtml),
            "https://mail.google.com/mail/u/0/#inbox/abc",
            null,
            null
        );
        Assert.True(extractor.CanExtract());

        var result = extractor.Extract();
        Assert.Equal("2", result.ExtractedContent!["messageCount"]);
        Assert.Equal("alice@example.com", result.ExtractedContent["postAuthor"]);
        Assert.Equal("Hello there", result.Variables!["title"]);
        Assert.Equal("Alice", result.Variables["author"]);
        Assert.Equal("Gmail", result.Variables["site"]);
        Assert.Equal("2024-03-05", result.Variables["published"]);
        Assert.Equal("Gmail thread from Alice with 2 messages", result.Variables["description"]);
        Assert.Contains("Hi!", result.Content);
        Assert.Contains("Kept", result.Content);
        Assert.Contains("Reply", result.Content);
        Assert.DoesNotContain("wrote", result.Content);
        Assert.DoesNotContain("quoted plain line", result.Content);
        Assert.DoesNotContain("nbsp quoted line", result.Content);
        Assert.StartsWith("<article data-defuddle><div class=\"gmail comments\">", result.Content);
    }

    [Fact]
    public void Gmail_keeps_only_the_first_message_when_replies_are_excluded()
    {
        var options = new ExtractorOptions { IncludeReplies = IncludeReplies.None };
        var result = new GmailExtractor(
            Parse(GmailHtml),
            "https://mail.google.com/",
            null,
            options
        ).Extract();
        Assert.Contains("Hi!", result.Content);
        Assert.DoesNotContain("Reply", result.Content);
        Assert.Equal("2", result.ExtractedContent!["messageCount"]);
    }

    [Fact]
    public void Gmail_falls_back_to_the_document_title_for_the_subject()
    {
        var html = GmailHtml.Replace("<h2 class=\"hP\">Hello there</h2>", string.Empty);
        var result = new GmailExtractor(
            Parse(html),
            "https://mail.google.com/",
            null,
            null
        ).Extract();
        Assert.Equal("Hello there", result.Variables!["title"]);
    }

    [Fact]
    public void Registry_finds_the_github_and_gmail_extractors()
    {
        Assert.IsType<GitHubExtractor>(
            ExtractorRegistry.FindExtractor(Parse(IssueHtml), IssueUrl, null, null)
        );
        Assert.IsType<GmailExtractor>(
            ExtractorRegistry.FindExtractor(
                Parse(GmailHtml),
                "https://mail.google.com/mail/u/0/",
                null,
                null
            )
        );
    }

    private static int CountOf(string text, string value)
    {
        var count = 0;
        for (
            var i = text.IndexOf(value, StringComparison.Ordinal);
            i >= 0;
            i = text.IndexOf(value, i + value.Length, StringComparison.Ordinal)
        )
        {
            count++;
        }

        return count;
    }
}
