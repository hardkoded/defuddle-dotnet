// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Defuddle.Tests;

/// <summary>
/// Port of <c>tests/fixtures.test.ts</c>: every page in <c>Fixtures</c> is compared with its Markdown (and, where present, HTML)
/// result in <c>Expected</c>. Fixtures listed in <c>tests/parity/known-failures.txt</c> must still fail.
/// </summary>
public sealed class FixturesTests
{
    private static readonly Dictionary<string, string> s_knownFailures = ReadKnownFailures();

    public static TheoryData<string> Fixtures()
    {
        var data = new TheoryData<string>();
        foreach (
            var path in Directory
                .GetFiles(Path.Combine(TestHelpers.TestsDirectory, "Fixtures"), "*.html")
                .OrderBy(p => p, StringComparer.Ordinal)
        )
        {
            data.Add(Path.GetFileNameWithoutExtension(path));
        }

        return data;
    }

    [Fact]
    public void ShouldHaveFixturesToTest() => Assert.NotEmpty(Fixtures());

    [Fact]
    public void KnownFailuresNameExistingFixtures() =>
        Assert.All(s_knownFailures.Keys, name =>
            Assert.True(
                File.Exists(Path.Combine(TestHelpers.TestsDirectory, "Fixtures", name + ".html")),
                name
            )
        );

    [Theory]
    [MemberData(nameof(Fixtures))]
    public async Task ShouldProcessFixture(string name)
    {
        if (!s_knownFailures.ContainsKey(name))
        {
            await CompareFixtureAsync(name);
            return;
        }

        var failure = await Record.ExceptionAsync(() => CompareFixtureAsync(name));
        Assert.True(
            failure != null,
            name + " passes now: remove it from tests/parity/known-failures.txt"
        );
    }

    private static async Task CompareFixtureAsync(string name)
    {
        var html = TestHelpers.ReadFixture(name);

        // The test URL comes from a JSON frontmatter comment, and falls back to the file name.
        var frontmatter = Regex.Match(html, @"<!--\s*(\{""url"":.*?\})\s*-->");
        string? url = null;
        if (frontmatter.Success)
        {
            using var json = JsonDocument.Parse(frontmatter.Groups[1].Value);
            url = json.RootElement.GetProperty("url").GetString();
        }

        if (string.IsNullOrEmpty(url))
        {
            url = "https://" + Regex.Replace(name, "^[a-z]+--", string.Empty);
        }

        // Keep fixtures hermetic: failing the requests forces the DOM extraction path the fixtures are written for.
        using var client = TestHelpers.OfflineClient();
        var response = await new DefuddleParser(
            TestHelpers.ParseDocument(html),
            new DefuddleOptions
            {
                Url = url,
                SeparateMarkdown = true,
                HttpClient = client,
            }
        ).ParseAsync();

        Assert.True(response.Content.Length > 0, "empty content");
        Assert.True(response.ContentMarkdown?.Length > 0, "empty markdown");

        var expectedDirectory = Path.Combine(TestHelpers.TestsDirectory, "Expected");
        var expectedMarkdown = Path.Combine(expectedDirectory, name + ".md");
        Assert.True(File.Exists(expectedMarkdown), "no expected result");
        AssertSame(
            TestHelpers.NormalizeMarkdownHtml(ReadExpected(expectedMarkdown)),
            TestHelpers.NormalizeMarkdownHtml(CreateComparableResult(response).Trim())
        );

        var expectedHtml = Path.Combine(expectedDirectory, name + ".html");
        if (File.Exists(expectedHtml))
        {
            AssertSame(
                TestHelpers.NormalizeHtmlAttributes(ReadExpected(expectedHtml)),
                TestHelpers.NormalizeHtmlAttributes(response.Content.Trim())
            );
        }
    }

    // A Windows checkout may convert the line endings.
    private static string ReadExpected(string path) =>
        File.ReadAllText(path).Replace("\r\n", "\n").Trim();

    private static void AssertSame(string expected, string actual)
    {
        var directory = Environment.GetEnvironmentVariable("DEFUDDLE_ACTUAL_DIR");
        if (expected != actual && !string.IsNullOrEmpty(directory))
        {
            var id = Guid.NewGuid().ToString("N");
            var title = expected.Length > 0 && expected[0] == '<' ? "html" : "md";
            File.WriteAllText(Path.Combine(directory, id + "." + title + ".expected"), expected);
            File.WriteAllText(Path.Combine(directory, id + "." + title + ".actual"), actual);
        }

        Assert.Equal(expected, actual);
    }

    private static string CreateComparableResult(DefuddleResponse response)
    {
        var options = new JsonSerializerOptions
        {
            WriteIndented = true,
            // As JSON.stringify: only quotes, backslashes and control characters are escaped.
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        };
        var metadata = new Dictionary<string, string>
        {
            ["title"] = response.Title,
            ["author"] = response.Author,
            ["site"] = response.Site,
            ["published"] = response.Published,
        };
        var json = string.Join(
            ",\n",
            metadata.Select(pair =>
                "  \"" + pair.Key + "\": " + JsonSerializer.Serialize(pair.Value, options)
            )
        );
        return "```json\n{\n" + json + "\n}\n```\n\n" + response.ContentMarkdown;
    }

    private static Dictionary<string, string> ReadKnownFailures()
    {
        var path = Path.Combine(TestHelpers.TestsDirectory, "parity", "known-failures.txt");
        return File.Exists(path)
            ? File.ReadAllLines(path)
                .Where(line =>
                    line.Trim().Length > 0 && !line.StartsWith("#", StringComparison.Ordinal)
                )
                .Select(line => line.Split([':'], 2))
                .ToDictionary(
                    parts => parts[0].Trim(),
                    parts => parts.Length > 1 ? parts[1].Trim() : ""
                )
            : [];
    }
}
