// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

using System.Reflection;
using System.Text.Json.Nodes;

namespace Defuddle.Tests.ExtractorOptionsTests;

public sealed class ExtractorConstructorsForwardSchemaOrgDataAndOptionsTests
{
    [Theory]
    [InlineData(typeof(RedditExtractor))]
    [InlineData(typeof(TwitterExtractor))]
    [InlineData(typeof(XArticleExtractor))]
    [InlineData(typeof(HackerNewsExtractor))]
    [InlineData(typeof(GitHubExtractor))]
    [InlineData(typeof(ChatGPTExtractor))]
    [InlineData(typeof(ClaudeExtractor))]
    [InlineData(typeof(GeminiExtractor))]
    [InlineData(typeof(GrokExtractor))]
    public void ForwardsTheArguments(Type extractor)
    {
        var document = TestHelpers.ParseDocument("<html><body></body></html>");
        IReadOnlyList<JsonNode?> schemaOrgData = [new JsonObject { ["@type"] = "Article" }];
        var options = new ExtractorOptions
        {
            IncludeReplies = IncludeReplies.None,
            Language = "fr",
        };

        var instance = Activator.CreateInstance(
            extractor,
            document,
            "https://example.com/",
            schemaOrgData,
            options
        )!;

        object? Read(string name) =>
            typeof(BaseExtractor)
                .GetProperty(name, BindingFlags.Instance | BindingFlags.NonPublic)!
                .GetValue(instance);
        Assert.Same(options, Read("Options"));
        Assert.Same(schemaOrgData, Read("SchemaOrgData"));
    }
}
