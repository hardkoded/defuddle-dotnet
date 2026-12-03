// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

using System.Text;
using System.Text.Json.Nodes;
using AngleSharp.Dom;

namespace Defuddle;

/// <summary>The result of a site extractor. Maps to <c>ExtractorResult</c> in <c>defuddle/src/types/extractors.ts</c>.</summary>
internal sealed class ExtractorResult
{
    public string Content { get; init; } = string.Empty;

    public string ContentHtml { get; init; } = string.Empty;

    /// <summary>When set, the generic pipeline runs again with this selector as the content root.</summary>
    public string? ContentSelector { get; init; }

    public Dictionary<string, string>? ExtractedContent { get; init; }

    /// <summary>
    /// Extractor variables. The standard keys (<c>title</c>, <c>author</c>, <c>published</c>, <c>site</c>, <c>description</c>,
    /// <c>image</c>, <c>language</c>) override the page metadata, the others are custom.
    /// </summary>
    public Dictionary<string, string>? Variables { get; init; }
}

/// <summary>Options an extractor receives. Maps to <c>ExtractorOptions</c> in <c>defuddle/src/extractors/_base.ts</c>.</summary>
internal sealed class ExtractorOptions
{
    /// <summary>Which replies to include. Defaults to <see cref="IncludeReplies.Extractors"/>.</summary>
    public IncludeReplies? IncludeReplies { get; init; }

    /// <summary>Preferred language of the content.</summary>
    public string? Language { get; init; }

    /// <summary>Fetch function of async extractors. Falls back to a shared <see cref="System.Net.Http.HttpClient"/>.</summary>
    public DownloadFetch? Fetch { get; init; }

    /// <summary>
    /// Replaces the shared client when <see cref="Fetch"/> is not set, and keeps what depends on the default path, such as
    /// request caches. Tests use it where upstream tests stub the global <c>fetch</c>.
    /// </summary>
    public DownloadFetch? DefaultFetch { get; init; }
}

/// <summary>Base class of the site extractors. Maps to <c>BaseExtractor</c> in <c>defuddle/src/extractors/_base.ts</c>.</summary>
internal abstract class BaseExtractor
{
    protected BaseExtractor(
        IDocument document,
        string url,
        IReadOnlyList<JsonNode?>? schemaOrgData,
        ExtractorOptions? options
    )
    {
        Document = document;
        Url = url;
        SchemaOrgData = schemaOrgData;
        Options = options ?? new ExtractorOptions();
    }

    protected IDocument Document { get; }

    protected string Url { get; }

    protected IReadOnlyList<JsonNode?>? SchemaOrgData { get; }

    protected ExtractorOptions Options { get; }

    /// <summary>The fetch function async extractors use. Maps to the <c>fetch</c> getter.</summary>
    protected DownloadFetch Fetch => Options.Fetch ?? Options.DefaultFetch ?? Http.FetchWith(null);

    public abstract bool CanExtract();

    public abstract ExtractorResult Extract();

    /// <summary>
    /// Changes the pipeline's copy of the page before it reads a returned content selector. DOM changes go here, never on
    /// <see cref="Document"/>, which can be the document of the caller. Maps to <c>prepareDocument</c>.
    /// </summary>
    public virtual void PrepareDocument(IDocument document) { }

    /// <summary>Appends rendered HTML to the copy, inside a wrapper a content selector can find. Maps to <c>appendWrapper</c>.</summary>
    protected static void AppendWrapper(IDocument document, string attribute, string html)
    {
        if (string.IsNullOrEmpty(html) || document.Body == null)
        {
            return;
        }

        var wrapper = document.CreateElement("div");
        wrapper.SetAttribute(attribute, string.Empty);
        wrapper.AppendChild(DefuddleDom.ParseHtml(document, html));
        document.Body.AppendChild(wrapper);
    }

    public virtual bool CanExtractAsync() => false;

    /// <summary>
    /// When true, the async parse prefers <see cref="ExtractAsync"/> over <see cref="Extract"/>, even if sync extraction produces
    /// content. Use this when the async path provides strictly better results (for example YouTube transcripts).
    /// </summary>
    public virtual bool PrefersAsync() => false;

    public virtual Task<ExtractorResult> ExtractAsync(
        CancellationToken cancellationToken = default
    ) => Task.FromResult(Extract());

    /// <summary>
    /// Fetches a URL with a time limit. Stands for <c>this.fetch(url, { signal: AbortSignal.timeout(ms) })</c>. A timeout surfaces as
    /// <see cref="OperationCanceledException"/>, like an abort does upstream, and the caller tells it from a caller cancel by its own token.
    /// </summary>
    protected async Task<DownloadResponse> FetchWithTimeoutAsync(
        string url,
        HeaderCollection headers,
        TimeSpan timeout,
        string method = "GET",
        string? body = null,
        CancellationToken cancellationToken = default
    )
    {
        using var timeoutSource = CancellationTokenSource.CreateLinkedTokenSource(
            cancellationToken
        );
        timeoutSource.CancelAfter(timeout);
        var request = new DownloadRequest(headers, timeoutSource.Token)
        {
            Method = method,
            Body = body == null ? null : Encoding.UTF8.GetBytes(body),
        };
        return await Fetch(url, request).ConfigureAwait(false);
    }

    /// <summary>Reads the body of a response as UTF-8 text. Maps to <c>response.text()</c>.</summary>
    protected static string ReadText(DownloadResponse response) =>
        Encoding.UTF8.GetString(response.Body ?? []);

    /// <summary>Reads the body of a response as JSON. Maps to <c>response.json()</c>.</summary>
    protected static JsonNode? ReadJson(DownloadResponse response) =>
        JsonNode.Parse(ReadText(response));

    /// <summary>Generates a title for a post that has none. Maps to <c>postTitle</c>.</summary>
    protected static string PostTitle(string author, string site) => $"Post by {author} on {site}";
}
