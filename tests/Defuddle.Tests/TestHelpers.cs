// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

using System.Net.Http;
using System.Text;
using System.Text.RegularExpressions;
using AngleSharp;
using AngleSharp.Dom;
using AngleSharp.Html.Parser;

namespace Defuddle.Tests;

/// <summary>Maps to <c>tests/helpers.ts</c>.</summary>
internal static class TestHelpers
{
    public static string TestsDirectory { get; } = AppContext.BaseDirectory;

    public static string ReadFixture(string name) =>
        File.ReadAllText(Path.Combine(TestsDirectory, "Fixtures", name + ".html"));

    public static IDocument ParseDocument(string html) => new HtmlParser().ParseDocument(html);

    /// <summary>A document that reports <paramref name="url"/> as its URL.</summary>
    public static async Task<IDocument> ParseDocumentAsync(string html, string url) =>
        await BrowsingContext
            .New(AngleSharp.Configuration.Default)
            .OpenAsync(request => request.Content(html).Address(url));

    /// <summary>The <c>Defuddle(document, url, options)</c> function of the Node entry point.</summary>
    public static Task<DefuddleResponse> DefuddleAsync(
        string html,
        string url,
        DefuddleOptions? options = null
    ) => DefuddleAsync(ParseDocument(html), url, options);

    public static Task<DefuddleResponse> DefuddleAsync(
        AngleSharp.Dom.IDocument document,
        string url,
        DefuddleOptions? options = null
    )
    {
        options ??= new DefuddleOptions();
        options.Url = url;
        return new DefuddleParser(document, options).ParseAsync();
    }

    /// <summary>Registers an asynchronous extractor for one host, for the life of the returned object.</summary>
    internal static IDisposable RegisterExtractor(
        string host,
        Func<ExtractorResult> result,
        bool preferred = false,
        Action? onCanExtractAsync = null
    )
    {
        var mapping = new ExtractorMapping
        {
            Patterns = [host],
            Extractor = (document, url, schema, options) =>
                new AsyncStubExtractor(
                    document,
                    url,
                    schema,
                    options,
                    result,
                    preferred,
                    onCanExtractAsync
                ),
        };
        ExtractorRegistry.Register(mapping);
        return new Registration(mapping);
    }

    private sealed class Registration(ExtractorMapping mapping) : IDisposable
    {
        public void Dispose() => ExtractorRegistry.Unregister(mapping);
    }

    private sealed class AsyncStubExtractor(
        AngleSharp.Dom.IDocument document,
        string url,
        IReadOnlyList<System.Text.Json.Nodes.JsonNode?>? schemaOrgData,
        ExtractorOptions? options,
        Func<ExtractorResult> result,
        bool preferred,
        Action? onCanExtractAsync
    ) : BaseExtractor(document, url, schemaOrgData, options)
    {
        public override bool CanExtract() => false;

        public override ExtractorResult Extract() => result();

        public override bool CanExtractAsync()
        {
            onCanExtractAsync?.Invoke();
            return true;
        }

        public override bool PrefersAsync() => preferred;
    }

    /// <summary>The title and the Markdown content of a page, without the asynchronous extractors.</summary>
    public static (string? Title, string Content) ToMarkdown(
        string html,
        string url,
        DefuddleOptions? options
    )
    {
        options ??= new DefuddleOptions();
        options.Url = url;
        options.Markdown = true;
        var response = DefuddleParser.ParseHtml(html, options);
        return (response.Title.Length == 0 ? null : response.Title, response.Content);
    }

    /// <summary>A client whose every request fails, which keeps tests off the network.</summary>
    public static HttpClient OfflineClient() => new(new OfflineHandler());

    // Attribute order varies across DOM implementations. Parse both sides with the same DOM and sort the attributes.
    public static string NormalizeHtmlAttributes(string html)
    {
        var document = new HtmlParser().ParseDocument("<html><body></body></html>");
        var container = document.CreateElement("div");
        container.AppendChild(DefuddleDom.ParseHtml(document, html));
        foreach (var element in container.QuerySelectorAll("*"))
        {
            var attributes = element
                .Attributes.Select(a => (a.NamespaceUri, a.Name, a.LocalName, a.Value))
                .ToList();
            foreach (var attribute in attributes)
            {
                element.RemoveAttribute(attribute.NamespaceUri, attribute.LocalName);
            }

            foreach (var attribute in attributes.OrderBy(a => a.Name, StringComparer.Ordinal))
            {
                if (attribute.NamespaceUri == null)
                {
                    element.SetAttribute(attribute.Name, attribute.Value);
                }
                else
                {
                    element.SetAttribute(attribute.NamespaceUri, attribute.Name, attribute.Value);
                }
            }
        }

        return container.InnerHtml;
    }

    public static string NormalizeMarkdownHtml(string markdown)
    {
        // Keep code examples byte-for-byte, including examples containing SVG.
        var fence = string.Empty;
        var prose = new StringBuilder();
        var result = new StringBuilder();
        void Flush()
        {
            result.Append(
                Regex.Replace(
                    prose.ToString(),
                    @"<svg\b[\s\S]*?</svg>",
                    match => NormalizeHtmlAttributes(match.Value),
                    RegexOptions.IgnoreCase
                )
            );
            prose.Clear();
        }

        foreach (Match line in Regex.Matches(markdown, @"[^\n]*\n|[^\n]+\z"))
        {
            var marker = Regex.Match(line.Value, @"^ {0,3}(`{3,}|~{3,})(.*)");
            if (fence.Length > 0)
            {
                result.Append(line.Value);
                var value = marker.Groups[1].Value;
                if (
                    marker.Success
                    && value[0] == fence[0]
                    && value.Length >= fence.Length
                    && marker.Groups[2].Value.Trim().Length == 0
                )
                {
                    fence = string.Empty;
                }
            }
            else if (marker.Success)
            {
                Flush();
                fence = marker.Groups[1].Value;
                result.Append(line.Value);
            }
            else
            {
                prose.Append(line.Value);
            }
        }

        Flush();
        return result.ToString();
    }

    private sealed class OfflineHandler : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken
        ) => throw new HttpRequestException("network disabled in fixture tests");
    }
}
