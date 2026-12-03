// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

using System.Text.Json;
using System.Text.RegularExpressions;
using AngleSharp.Html.Parser;

namespace Defuddle.Cli.Tests.Cli;

public sealed class CliParseSourceTests
{
    private static readonly string s_fixtureHtml = File.ReadAllText(
        Path.Combine(AppContext.BaseDirectory, "Fixtures", "general--appendix-heading.html")
    );

    [Fact]
    public async Task ReadsHtmlFromStdinWhenNoSourceIsProvided()
    {
        var expected = await GetExpectedContent(s_fixtureHtml);

        var result = await DefuddleCli.ParseSourceAsync(null, new(), MockStdin(s_fixtureHtml));

        Assert.Equal(
            StripHtmlAndNormalizeWhitespace(expected),
            StripHtmlAndNormalizeWhitespace(result.Output)
        );
    }

    [Fact]
    public async Task ReadsHtmlFromStdinWhenSourceIsDash()
    {
        var result = await DefuddleCli.ParseSourceAsync(
            "-",
            new() { Json = true },
            MockStdin(s_fixtureHtml)
        );
        using var parsed = JsonDocument.Parse(result.Output);

        Assert.Equal("Article with Appendix", parsed.RootElement.GetProperty("title").GetString());
        Assert.Contains("Appendix I", parsed.RootElement.GetProperty("content").GetString());
    }

    [Fact]
    public async Task ContinuesToReadLocalHtmlFiles()
    {
        var tempDir = Directory.CreateTempSubdirectory("defuddle-cli-");
        var filePath = Path.Combine(tempDir.FullName, "page.html");
        try
        {
            await File.WriteAllTextAsync(filePath, s_fixtureHtml);

            var expected = await GetExpectedContent(s_fixtureHtml);
            var result = await DefuddleCli.ParseSourceAsync(filePath, new(), MockStdin("", true));

            Assert.Equal(
                StripHtmlAndNormalizeWhitespace(expected),
                StripHtmlAndNormalizeWhitespace(result.Output)
            );
        }
        finally
        {
            tempDir.Delete(true);
        }
    }

    [Fact]
    public async Task ThrowsAHelpfulErrorWhenNoSourceIsProvidedAndStdinIsATty()
    {
        var stdin = MockStdin("", true);

        var error = await Assert.ThrowsAnyAsync<Exception>(() =>
            DefuddleCli.ParseSourceAsync(null, new(), stdin)
        );

        Assert.Contains(
            "No input source provided. Pass a file path or URL, or pipe HTML to stdin.",
            error.Message
        );
    }

    [Fact]
    public async Task PrependsYamlFrontmatterWhenFrontmatterIsSet()
    {
        var body = await GetExpectedContent(s_fixtureHtml);

        var result = await DefuddleCli.ParseSourceAsync(
            null,
            new() { Frontmatter = true },
            MockStdin(s_fixtureHtml)
        );

        Assert.StartsWith("---\n", result.Output, StringComparison.Ordinal);
        Assert.Contains("title: \"Article with Appendix\"", result.Output);
        // frontmatter block closes with --- followed by a blank line, then the body
        Assert.Contains("---\n\n" + body, result.Output);
        // stdin input has no URL, so no source: line is emitted
        Assert.DoesNotContain("source:", result.Output);
    }

    [Fact]
    public async Task OmitsFrontmatterByDefault()
    {
        var result = await DefuddleCli.ParseSourceAsync(null, new(), MockStdin(s_fixtureHtml));

        Assert.False(result.Output.StartsWith("---", StringComparison.Ordinal));
    }

    [Fact]
    public void RegistersTheFrontmatterFlagWithAFAlias()
    {
        var option = CliProgram.ParseCommandOptions.SingleOrDefault(o => o.Long == "--frontmatter");

        Assert.NotNull(option);
        Assert.Equal('f', option.Short);
        var options = new ParseOptions();
        option.Apply(options, "");
        Assert.True(options.Frontmatter);
    }

    [Fact]
    public void RegistersTheUserAgentFlagWithAUAlias()
    {
        var option = CliProgram.ParseCommandOptions.SingleOrDefault(o => o.Long == "--user-agent");

        Assert.NotNull(option);
        Assert.Equal('u', option.Short);
        // The option sets ParseOptions.UserAgent, which ParseSourceAsync reads.
        var options = new ParseOptions();
        option.Apply(options, "agent");
        Assert.Equal("agent", options.UserAgent);
    }

    private static CliInput MockStdin(string html, bool isTty = false) =>
        new(new StringReader(html), isTty);

    private static async Task<string> GetExpectedContent(string html)
    {
        var result = await new DefuddleParser(new HtmlParser().ParseDocument(html)).ParseAsync();
        return result.Content;
    }

    private static string StripHtmlAndNormalizeWhitespace(string html) =>
        Regex.Replace(Regex.Replace(html, "<[^>]*>", " "), "\\s+", " ").Trim();
}
