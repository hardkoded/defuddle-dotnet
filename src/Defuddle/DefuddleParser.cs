// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

using System.Diagnostics;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using AngleSharp.Dom;
using AngleSharp.Html.Parser;

namespace Defuddle;

/// <summary>
/// Extracts the main content and the metadata of a page. Maps to the <c>Defuddle</c> class of <c>defuddle.ts</c>.
/// </summary>
/// <remarks>Parsing never changes the document it was given. An instance is not thread safe.</remarks>
public sealed partial class DefuddleParser
{
    // Deeper documents get the plain text of the body.
    private const int MaxDomDepth = DefuddleDom.MaxDepth;

    // Keys from extractor variables that map to top-level DefuddleResponse fields.
    private static readonly HashSet<string> s_standardVariableKeys =
    [
        "title",
        "author",
        "published",
        "site",
        "description",
        "image",
        "language",
    ];

    // Reassigned briefly during the schema.org fallback so re-extraction runs against a sanitized clone instead of the
    // caller's document.
    private IDocument _doc;
    private readonly DefuddleOptions _options;
    private readonly bool _debug;
    private readonly List<string> _parseErrors = [];
    private List<JsonNode?>? _schemaOrgData;
    private List<MetaTagItem>? _metaTags;
    private DefuddleMetadata? _metadata;
    private HashSet<string>? _smallImages;
    private BaseExtractor? _pipelineExtractor;

    // Lets tests observe the pipeline steps and make them fail, as upstream tests do by mocking modules.
    internal Action<string>? StepHook { get; set; }

    /// <summary>Creates a parser of a document.</summary>
    /// <param name="document">The document to parse. It is not modified.</param>
    /// <param name="options">Options of the parse.</param>
    public DefuddleParser(IDocument document, DefuddleOptions? options = null)
    {
        _doc = document ?? throw new ArgumentNullException(nameof(document));
        _options = options?.Copy() ?? new DefuddleOptions();
        _debug = _options.Debug;
    }

    /// <summary>Parses an HTML string and extracts its main content, applying the Markdown options.</summary>
    /// <param name="html">The HTML of the page.</param>
    /// <param name="options">Options of the parse.</param>
    /// <returns>The extracted content and metadata.</returns>
    public static DefuddleResponse ParseHtml(string html, DefuddleOptions? options = null)
    {
        var parser = new DefuddleParser(ParseDocument(html), options);
        var pageUrl = parser.PageUrl();
        parser._options.Url = pageUrl;
        var result = parser.Parse();
        MarkdownConverter.ToMarkdown(result, parser._options, pageUrl);
        return result;
    }

    /// <summary>
    /// Parses an HTML string and extracts its main content, running the asynchronous extractors and applying the Markdown
    /// options.
    /// </summary>
    /// <param name="html">The HTML of the page.</param>
    /// <param name="options">Options of the parse.</param>
    /// <param name="cancellationToken">Cancels the requests of the extractors.</param>
    /// <returns>The extracted content and metadata.</returns>
    public static Task<DefuddleResponse> ParseHtmlAsync(
        string html,
        DefuddleOptions? options = null,
        CancellationToken cancellationToken = default
    ) => new DefuddleParser(ParseDocument(html), options).ParseAsync(cancellationToken);

    /// <summary>
    /// Parses the document and extracts its main content. Asynchronous extractors do not run, and the content is not converted
    /// to Markdown.
    /// </summary>
    /// <returns>The extracted content and metadata.</returns>
    public DefuddleResponse Parse()
    {
        var timer = Stopwatch.StartNew();
        return WithDebugErrors(TryParse() ?? FallbackResponse(timer));
    }

    /// <summary>
    /// Parses the document, running the asynchronous extractors: those that are preferred over the page content (such as
    /// YouTube transcripts) first, and the others when the page has no content. Applies the Markdown options. Maps to the
    /// Node entry point and <c>parseAsync</c>.
    /// </summary>
    /// <param name="cancellationToken">Cancels the requests of the extractors.</param>
    /// <returns>The extracted content and metadata.</returns>
    public async Task<DefuddleResponse> ParseAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var pageUrl = PageUrl();
        var originalUrl = _options.Url;
        _options.Url = pageUrl;
        try
        {
            var result = await ParseAsyncCore(cancellationToken).ConfigureAwait(false);
            MarkdownConverter.ToMarkdown(result, _options, pageUrl);
            return result;
        }
        finally
        {
            _options.Url = originalUrl;
        }
    }

    /// <summary>
    /// Fetches only the variables of the preferred asynchronous extractor (such as a transcript) without parsing again.
    /// Maps to <c>fetchAsyncVariables</c>.
    /// </summary>
    internal async Task<IReadOnlyDictionary<string, string>?> FetchAsyncVariablesAsync(
        CancellationToken cancellationToken = default
    )
    {
        if (!_options.UseAsync || IsTooDeep())
        {
            return null;
        }

        try
        {
            var extractor = ExtractorRegistry.FindPreferredAsyncExtractor(
                _doc,
                ExtractorUrl(_options),
                GetSchemaOrgData(),
                CreateExtractorOptions(_options)
            );
            if (extractor != null)
            {
                var extracted = await extractor
                    .ExtractAsync(cancellationToken)
                    .ConfigureAwait(false);
                return GetExtractorVariables(extracted.Variables);
            }
        }
        catch (Exception exception) when (IsRecoverable(exception, cancellationToken))
        {
            Log("Error fetching async variables: " + exception.Message);
        }

        return null;
    }

    private static IDocument ParseDocument(string html) =>
        new HtmlParser().ParseDocument(html ?? throw new ArgumentNullException(nameof(html)));

    private string PageUrl() => FirstNonEmpty(_options.Url, _doc.Url, "about:blank");

    private string ExtractorUrl(DefuddleOptions options) => FirstNonEmpty(options.Url, _doc.Url);

    private static string FirstNonEmpty(params string?[] values) =>
        values.FirstOrDefault(value => !string.IsNullOrEmpty(value)) ?? string.Empty;

    private static bool IsRecoverable(Exception exception, CancellationToken cancellationToken) =>
        exception is not OutOfMemoryException
        && !(exception is OperationCanceledException && cancellationToken.IsCancellationRequested);

    private static ExtractorOptions CreateExtractorOptions(DefuddleOptions options) =>
        new()
        {
            IncludeReplies = options.IncludeReplies,
            Language = options.Language,
            Fetch = options.HttpClient == null ? null : Http.FetchWith(options.HttpClient),
        };

    private async Task<DefuddleResponse> ParseAsyncCore(CancellationToken cancellationToken)
    {
        var deep = IsTooDeep();
        if (_options.UseAsync && !deep)
        {
            var preferred = await TryAsyncExtractor(true, cancellationToken).ConfigureAwait(false);
            if (preferred != null && preferred.Content.TrimJs().Length > 0)
            {
                return preferred;
            }
        }

        cancellationToken.ThrowIfCancellationRequested();
        var timer = Stopwatch.StartNew();
        var result = TryParse();

        if ((result != null && result.WordCount > 0) || !_options.UseAsync || deep)
        {
            return WithDebugErrors(result ?? FallbackResponse(timer));
        }

        var asyncResult = await TryAsyncExtractor(false, cancellationToken).ConfigureAwait(false);

        // Images and embeds can be valid content with no words.
        if (asyncResult != null && asyncResult.Content.TrimJs().Length > 0)
        {
            return WithDebugErrors(asyncResult);
        }

        return WithDebugErrors(result ?? FallbackResponse(timer));
    }

    private async Task<DefuddleResponse?> TryAsyncExtractor(
        bool preferred,
        CancellationToken cancellationToken
    )
    {
        try
        {
            var url = ExtractorUrl(_options);
            var schemaOrgData = GetSchemaOrgData();
            var extractorOptions = CreateExtractorOptions(_options);
            var extractor = preferred
                ? ExtractorRegistry.FindPreferredAsyncExtractor(
                    _doc,
                    url,
                    schemaOrgData,
                    extractorOptions
                )
                : ExtractorRegistry.FindAsyncExtractor(_doc, url, schemaOrgData, extractorOptions);

            if (extractor != null)
            {
                var timer = Stopwatch.StartNew();
                var extracted = await extractor
                    .ExtractAsync(cancellationToken)
                    .ConfigureAwait(false);
                var pageMetaTags = CollectMetaTags();
                var metadata = MetadataExtractor.Extract(_doc, schemaOrgData, pageMetaTags, url);
                return BuildExtractorResponse(extracted, metadata, timer, extractor, pageMetaTags);
            }
        }
        catch (Exception exception) when (IsRecoverable(exception, cancellationToken))
        {
            Log("Error in async extraction: " + exception.Message);
        }

        // An extractor may swallow the cancellation of its own request.
        cancellationToken.ThrowIfCancellationRequested();
        return null;
    }

    // Lazily extracts and caches the schema.org data.
    private List<JsonNode?> GetSchemaOrgData() =>
        _schemaOrgData ??= MetadataExtractor.ExtractSchemaOrgData(_doc);

    private DefuddleResponse? TryParse()
    {
        _parseErrors.Clear();
        try
        {
            if (IsTooDeep())
            {
                RecordError(
                    new InvalidOperationException(
                        "The element tree is deeper than " + MaxDomDepth + " levels"
                    )
                );
                return null;
            }

            return ParseWithRetries();
        }
        catch (Exception exception) when (exception is not OutOfMemoryException)
        {
            RecordError(exception);
            return null;
        }
    }

    private DefuddleResponse? ParseWithRetries()
    {
        var timer = Stopwatch.StartNew();

        // Try first with default settings
        var result = ParseInternal(_options);

        // Retry options don't reach site extractors, so their output can't change.
        var fromExtractor = !string.IsNullOrEmpty(result?.ExtractorType);

        // If result has very little content, try again without clutter removal
        if (!fromExtractor && (result?.WordCount ?? 0) < 200)
        {
            Log("Initial parse returned very little content, trying again");
            var retry = ParseInternal(With(o => o.RemovePartialSelectors = false));

            // Only use the retry if it produces significantly more content. A small increase likely means partial selectors
            // correctly removed clutter from a short article.
            if (retry != null && (result == null || retry.WordCount > result.WordCount * 2))
            {
                Log("Retry produced more content");
                result = retry;
            }
        }

        // If still very little content, the page may be an index/listing page or a page that reveals content at runtime from a
        // hidden wrapper. Retry once with hidden-element removal disabled.
        if (!fromExtractor && (result?.WordCount ?? 0) < 50)
        {
            Log("Still very little content, retrying without hidden-element removal");
            var hiddenRetry = ParseInternal(With(o => o.RemoveHiddenElements = false));
            if (
                hiddenRetry != null
                && (result == null || hiddenRetry.WordCount > result.WordCount * 2)
            )
            {
                Log("Hidden-element retry produced more content");
                result = hiddenRetry;
            }

            // Try targeting the largest hidden subtree directly to avoid body-level leftovers (e.g. FPS counters) when hidden
            // content is the real article.
            string? hiddenSelector = null;
            try
            {
                hiddenSelector = FindLargestHiddenContentSelector();
            }
            catch (Exception exception) when (exception is not OutOfMemoryException)
            {
                RecordError(exception);
            }

            if (!string.IsNullOrEmpty(hiddenSelector))
            {
                Log("Retrying with hidden content selector: " + hiddenSelector);
                var selectorRetry = ParseInternal(
                    With(o =>
                    {
                        o.RemoveHiddenElements = false;
                        o.RemovePartialSelectors = false;
                        o.ContentSelector = hiddenSelector;
                    })
                );
                if (
                    selectorRetry != null
                    && (
                        result == null
                        || selectorRetry.WordCount > result.WordCount
                        || (
                            selectorRetry.WordCount > Math.Max(20, result.WordCount * 0.7)
                            && selectorRetry.Content.Length < result.Content.Length
                        )
                    )
                )
                {
                    Log("Hidden-selector retry produced better focused content");
                    result = selectorRetry;
                }
            }
        }

        // If still very little content, the page may be an index/listing page where card elements were scored as non-content or
        // removed by partial selectors (e.g. "post-preview"). Retry with both disabled.
        if (!fromExtractor && (result?.WordCount ?? 0) < 50)
        {
            Log(
                "Still very little content, retrying without scoring/partial selectors (possible index page)"
            );
            var indexRetry = ParseInternal(
                With(o =>
                {
                    o.RemoveLowScoring = false;
                    o.RemovePartialSelectors = false;
                    o.RemoveContentPatterns = false;
                })
            );
            if (indexRetry != null && (result == null || indexRetry.WordCount > result.WordCount))
            {
                Log("Index page retry produced more content");
                result = indexRetry;
            }
        }

        // If schema.org has text content that is significantly longer than what we extracted, the scorer likely picked the
        // wrong element from a feed page. The 1.5x threshold avoids triggering when the difference is small.
        var schemaText = GetSchemaText(
            result?.SchemaOrgData ?? ToJsonArray(_metadata?.SchemaOrgData)
        );
        if (schemaText.Length > 0 && CountHtmlWords(schemaText) > (result?.WordCount ?? 0) * 1.5)
        {
            // Re-extract from a sanitized clone so dangerous elements and URI attributes in the matched element are stripped,
            // without mutating the caller's document.
            var liveDoc = _doc;
            try
            {
                var safeDoc = CloneDocument(liveDoc);
                StripUnsafeElements(safeDoc.Body);
                // So the selector below matches the DOM ParseInternal prepares.
                PrepareImages(safeDoc.Body);
                _doc = safeDoc;
                var bestMatch =
                    safeDoc.Body == null ? null : FindElementBySchemaText(safeDoc.Body, schemaText);
                if (bestMatch != null)
                {
                    // Re-run the full pipeline with the schema-identified element as the content root.
                    var selector = GetElementSelector(bestMatch);
                    Log(
                        "Schema.org suggests a better content element, retrying with selector: "
                            + selector
                    );
                    var schemaRetry = ParseInternal(With(o => o.ContentSelector = selector));
                    if (
                        schemaRetry != null
                        && (result == null || schemaRetry.WordCount > result.WordCount)
                    )
                    {
                        result = schemaRetry;
                    }
                }
                else
                {
                    Log("Using schema.org text as content (DOM element not found)");
                    var safeSchemaHtml = SanitizeExtractorHtml(schemaText);
                    if (result != null)
                    {
                        result.Content = safeSchemaHtml;
                        result.WordCount = CountHtmlWords(safeSchemaHtml);
                    }
                    else
                    {
                        result = MetadataResponse(safeSchemaHtml, timer);
                    }
                }
            }
            catch (Exception exception) when (exception is not OutOfMemoryException)
            {
                RecordError(exception);
            }
            finally
            {
                _doc = liveDoc;
            }
        }

        return result;
    }

    private DefuddleOptions With(Action<DefuddleOptions> change)
    {
        var options = _options.Copy();
        change(options);
        return options;
    }

    // Extracts text content from schema.org data (e.g. SocialMediaPosting, Article).
    private static string GetSchemaText(JsonNode? schemaOrgData, int depth = 0)
    {
        if (schemaOrgData == null || depth > 10)
        {
            return string.Empty;
        }

        IEnumerable<JsonNode?> items = schemaOrgData is JsonArray array ? array : [schemaOrgData];
        foreach (var item in items)
        {
            // Recurse into nested arrays
            if (item is JsonArray)
            {
                var nested = GetSchemaText(item, depth + 1);
                if (nested.Length > 0)
                {
                    return nested;
                }

                continue;
            }

            if (item is not JsonObject obj)
            {
                continue;
            }

            foreach (var key in new[] { "text", "articleBody" })
            {
                if (
                    obj[key] is JsonValue value
                    && value.TryGetValue<string>(out var text)
                    && text.Length > 0
                )
                {
                    return text;
                }
            }

            // Traverse @graph arrays (common in JSON-LD with multiple entities)
            if (obj["@graph"] is JsonArray graph)
            {
                var found = GetSchemaText(graph, depth + 1);
                if (found.Length > 0)
                {
                    return found;
                }
            }
        }

        return string.Empty;
    }

    // A node has one parent only, so every response gets its own copy.
    private static JsonArray? ToJsonArray(IReadOnlyList<JsonNode?>? items) =>
        items == null
            ? null
            : new JsonArray(
                items
                    .Select(item => item == null ? null : JsonNode.Parse(item.ToJsonString()))
                    .ToArray()
            );

    private List<MetaTagItem> CollectMetaTags() =>
        MetadataExtractor
            .CollectMetaTags(_doc)
            .Select(tag => tag with { Content = DecodeHtmlEntities(tag.Content ?? string.Empty) })
            .ToList();

    private string DecodeHtmlEntities(string text)
    {
        if (text.IndexOf('&') < 0)
        {
            return text;
        }

        var textarea = _doc.CreateElement("textarea");
        textarea.InnerHtml = text;
        return textarea.TextContent;
    }

    private void EnsureMetadata()
    {
        _metaTags ??= CollectMetaTags();
        if (_metadata == null)
        {
            StepHook?.Invoke("extractMetadata");
            _metadata = MetadataExtractor.Extract(
                _doc,
                GetSchemaOrgData(),
                _metaTags,
                _options.Url
            );
        }
    }

    private DefuddleMetadata EmptyMetadata()
    {
        var domain = Uri.TryCreate(_options.Url, UriKind.Absolute, out var uri)
            ? uri.Host
            : string.Empty;
        return new DefuddleMetadata(
            string.Empty,
            string.Empty,
            domain,
            string.Empty,
            string.Empty,
            string.Empty,
            string.Empty,
            string.Empty,
            string.Empty,
            []
        );
    }

    private static DefuddleResponse CreateResponse(
        string content,
        DefuddleMetadata metadata,
        JsonNode? schemaOrgData,
        int wordCount,
        Stopwatch timer,
        IReadOnlyList<MetaTagItem>? metaTags
    ) =>
        new()
        {
            Content = content,
            Title = metadata.Title,
            Description = metadata.Description,
            Domain = metadata.Domain,
            Favicon = metadata.Favicon,
            Image = metadata.Image,
            Language = metadata.Language,
            Published = metadata.Published,
            Author = metadata.Author,
            Site = metadata.Site,
            SchemaOrgData = schemaOrgData,
            WordCount = wordCount,
            ParseTime = timer.ElapsedMilliseconds,
            MetaTags = metaTags,
        };

    private DefuddleResponse MetadataResponse(string content, Stopwatch timer)
    {
        // Preprocessing may have failed before metadata was initialized.
        try
        {
            EnsureMetadata();
        }
        catch (Exception exception) when (exception is not OutOfMemoryException)
        {
            RecordError(exception);
        }

        return CreateResponse(
            content,
            _metadata ?? EmptyMetadata(),
            ToJsonArray(_metadata?.SchemaOrgData),
            CountHtmlWords(content),
            timer,
            _metaTags
        );
    }

    private void RecordError(Exception exception)
    {
        var message = exception.GetType().Name + ": " + exception.Message;
        Log("Error processing document: " + message);
        if (!_parseErrors.Contains(message))
        {
            _parseErrors.Add(message);
        }
    }

    private DefuddleResponse WithDebugErrors(DefuddleResponse result)
    {
        if (_debug && _parseErrors.Count > 0)
        {
            result.Debug ??= new DebugInfo();
            result.Debug.Errors = _parseErrors.ToList();
        }

        return result;
    }

    // Defer the body fallback so it cannot outscore extracted content.
    private DefuddleResponse FallbackResponse(Stopwatch timer)
    {
        var content = string.Empty;
        try
        {
            content = SerializeFallbackBody();
        }
        catch (Exception exception) when (exception is not OutOfMemoryException)
        {
            RecordError(exception);
        }

        return MetadataResponse(content, timer);
    }

    /// <summary>
    /// Serializes the body for the fallback/error paths, where extraction found no content and the whole body is returned.
    /// Sanitizes a copy, so the caller's document is never changed.
    /// </summary>
    private string SerializeFallbackBody()
    {
        if (_doc.Body == null)
        {
            return string.Empty;
        }

        if (IsTooDeep())
        {
            return DefuddleDom.EscapeHtml(DefuddleDom.GetPlainText(_doc.Body));
        }

        var safeBody = (IElement)CloneDocument(_doc).Body!;
        if (_options.RemoveImages)
        {
            RemoveImages(safeBody);
        }
        else
        {
            try
            {
                PrepareImages(safeBody);
            }
            catch (Exception exception) when (exception is not OutOfMemoryException)
            {
                RecordError(exception);
            }
        }

        StripUnsafeElements(safeBody);
        return ResolveContentUrls(safeBody.InnerHtml);
    }

    private static bool StripUnsafeElements(IElement? body) =>
        body != null && DefuddleDom.StripUnsafeElements(body);

    /// <summary>Parses the document once. Returns <c>null</c> when content selection or extraction fails.</summary>
    private DefuddleResponse? ParseInternal(DefuddleOptions options)
    {
        var timer = Stopwatch.StartNew();
        var profile = _options.Profile ? new Dictionary<string, double>() : null;

        T Step<T>(string name, Func<T> action)
        {
            StepHook?.Invoke(name);
            if (profile == null)
            {
                return action();
            }

            var watch = Stopwatch.StartNew();
            var value = action();
            profile[name] = Math.Round(watch.Elapsed.TotalMilliseconds);
            return value;
        }

        void Run(string name, Action action) => Step(name, () =>
            {
                action();
                return true;
            });

        // Guard against empty/broken documents (e.g. empty HTML, bot-blocked pages)
        if (_doc.DocumentElement == null)
        {
            return CreateResponse(string.Empty, EmptyMetadata(), null, 0, timer, null);
        }

        var debugRemovals = new List<DebugRemoval>();
        var removals = _debug ? debugRemovals : null;

        // Extract schema.org data (cached, before the scripts are removed)
        var schemaOrgData = GetSchemaOrgData();

        EnsureMetadata();
        var pageMetaTags = _metaTags!;
        // A record, so an attempt's cover image upgrade doesn't leak into later attempts.
        var metadata = _metadata!;

        try
        {
            // Use site-specific extractor first, if there is one
            var url = ExtractorUrl(options);
            if (_pipelineExtractor == null)
            {
                StepHook?.Invoke("findExtractor");
                var extractor = ExtractorRegistry.FindExtractor(
                    _doc,
                    url,
                    schemaOrgData,
                    CreateExtractorOptions(options)
                );
                if (extractor != null && extractor.CanExtract())
                {
                    var extracted = extractor.Extract();
                    if (!string.IsNullOrEmpty(extracted.ContentSelector))
                    {
                        _pipelineExtractor = extractor;
                        try
                        {
                            // As upstream, the options of an outer retry do not carry over.
                            var pipelineResult = ParseInternal(
                                With(o =>
                                {
                                    o.ContentSelector = extracted.ContentSelector;
                                    o.RemoveLowScoring = false;
                                    o.RemoveHiddenElements = false;
                                })
                            );
                            if (pipelineResult == null)
                            {
                                return null;
                            }

                            ApplyStandardVariables(pipelineResult, extracted.Variables);
                            pipelineResult.ExtractorType = ExtractorType(extractor);
                            var custom = GetExtractorVariables(extracted.Variables);
                            if (custom != null)
                            {
                                pipelineResult.Variables = custom;
                            }

                            return pipelineResult;
                        }
                        finally
                        {
                            _pipelineExtractor = null;
                        }
                    }

                    return BuildExtractorResponse(
                        extracted,
                        metadata,
                        timer,
                        extractor,
                        pageMetaTags
                    );
                }
            }

            // Continue if there is no extractor...

            // Upstream applies the max-width media rules of the style sheets here. It needs a CSS object model with layout
            // information, which neither its Node DOM nor AngleSharp has, so there is nothing to apply.

            // Find small images in original document (cached across retries)
            _smallImages ??= DefuddleSmallImages.FindSmallImages(_doc);
            var smallImages = _smallImages;

            // Clone document
            var clone = Step("cloneDocument", () =>
            {
                var copy = CloneDocument(_doc);
                if (copy.Body != null)
                {
                    DefuddleDom.Normalize(copy.Body);
                }

                return copy;
            });

            // Flatten shadow DOM content into the clone
            Run("flattenShadowRoots", () => FlattenShadowRoots(_doc, clone));

            _pipelineExtractor?.PrepareDocument(clone);

            // Normalize attribute casing (e.g. React SSR "srcSet") and promote <noscript> images before any image processing.
            Run("prepareImages", () => PrepareImages(clone.Body));

            // Resolve React streaming SSR suspense boundaries
            Run("resolveStreamedContent", () => ResolveStreamedContent(clone));

            if (options.RemoveImages)
            {
                RemoveImages(clone.DocumentElement);
            }

            // Find main content
            var mainContent = Step("findMainContent", () =>
                SelectMainContent(clone, options, schemaOrgData)
            );
            if (mainContent == null)
            {
                return null;
            }

            // Generate before removals and unsafe-root neutralization, so sibling positions, id, and classes match the DOM a
            // contentSelector retry queries.
            var debugSelector = _debug ? GetElementSelector(mainContent) : string.Empty;

            // Remove h1-adjacent date/author metadata blocks from the content.
            Run("removeMetadataBlock", () =>
            {
                if (metadata.Published.Length > 0 || metadata.Author.Length > 0)
                {
                    DefuddleMetadataBlock.RemoveMetadataBlock(mainContent);
                }

                // <wbr> elements carry no content but cause unwanted whitespace during standardization.
                foreach (var wbr in mainContent.QuerySelectorAll("wbr").ToList())
                {
                    wbr.Remove();
                }
            });

            // Pull in footnote sections that live outside the main content element
            Run("adoptExternalFootnotes", () =>
            {
                if (options.Standardize)
                {
                    AdoptExternalFootnotes(mainContent, clone);
                }
            });

            // Standardize footnotes before cleanup (CSS sidenotes use display:none)
            Run("standardizeFootnotesCallouts", () =>
            {
                if (options.Standardize)
                {
                    DefuddleFootnotes.StandardizeFootnotes(mainContent);
                    DefuddleCallouts.StandardizeCallouts(mainContent);
                }
            });

            Run("removeSmallImages", () =>
            {
                if (options.RemoveSmallImages)
                {
                    DefuddleSmallImages.RemoveSmallImages(clone, smallImages);
                }
            });

            Run("removeHiddenElements", () =>
            {
                if (options.RemoveHiddenElements)
                {
                    DefuddleHidden.RemoveHiddenElements(clone, removals);
                }
            });

            // Remove "eyebrow" category labels before selector removal: they are anchored on the first <h1>, which some sites
            // strip via class in the selector phase.
            Run("removeEyebrowLabel", () =>
            {
                if (options.RemoveContentPatterns)
                {
                    DefuddleContentPatterns.RemoveEyebrowLabel(mainContent, removals);
                }
            });

            // Remove clutter using selectors, before scoring so the heuristic scorer sees a cleaner DOM.
            Run("removeBySelector", () =>
            {
                if (options.RemoveExactSelectors || options.RemovePartialSelectors)
                {
                    DefuddleSelectors.RemoveBySelector(
                        clone,
                        options.RemoveExactSelectors,
                        options.RemovePartialSelectors,
                        mainContent,
                        !options.RemoveHiddenElements,
                        removals
                    );
                }
            });

            // Remove non-content blocks by scoring
            Run("removeLowScoring", () =>
            {
                if (options.RemoveLowScoring)
                {
                    ContentScorer.ScoreAndRemove(clone, mainContent, removals);
                }
            });

            // Remove elements by content patterns (read time, boilerplate, article cards)
            Run("removeByContentPattern", () =>
            {
                if (options.RemoveContentPatterns)
                {
                    DefuddleContentPatterns.RemoveByContentPattern(
                        mainContent,
                        ExtractorUrl(_options),
                        metadata.Title,
                        metadata.Description,
                        removals
                    );
                }
            });

            // Normalize the main content
            Run("standardizeContent", () =>
            {
                if (options.Standardize)
                {
                    DefuddleStandardize.StandardizeContent(
                        mainContent,
                        metadata.Title,
                        metadata.Language,
                        _doc,
                        _debug,
                        profile
                    );
                }
            });

            // Resolve relative URLs to absolute
            Run("resolveRelativeUrls", () => ResolveRelativeUrls(mainContent));

            // Remove duplicate images (same alt, different resolution) after all image processing and URL resolution
            DeduplicateImages(mainContent);

            // Remove the cover image that duplicates the metadata image, and upgrade the metadata image to the largest one.
            var bestCoverUrl = RemoveCoverImage(mainContent, metadata.Image);
            if (!string.IsNullOrEmpty(bestCoverUrl))
            {
                metadata = metadata with { Image = bestCoverUrl! };
            }

            // Strip dangerous elements and URI attributes from the final output. Runs unconditionally: the steps above are all
            // optional, so this is the only guaranteed sanitization boundary on this path.
            var unsafeContentRoot = StripUnsafeElements(mainContent);

            // Never serialize an unsafe root, even after neutralization.
            var content = unsafeContentRoot ? string.Empty : mainContent.OuterHtml;

            var result = CreateResponse(
                content,
                metadata,
                ToJsonArray(metadata.SchemaOrgData),
                CountHtmlWords(content),
                timer,
                pageMetaTags
            );

            if (_debug)
            {
                result.Debug = new DebugInfo
                {
                    ContentSelector = debugSelector,
                    Removals = debugRemovals,
                };
            }

            result.Profile = profile;
            return result;
        }
        catch (Exception exception) when (exception is not OutOfMemoryException)
        {
            RecordError(exception);
            return null;
        }
    }

    private static readonly Regex s_tags = new(
        "<[^>]*>",
        RegexOptions.None,
        TimeSpan.FromSeconds(5)
    );

    private static readonly Regex s_entities = new(
        @"&(nbsp|amp|lt|gt|quot);",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant,
        TimeSpan.FromSeconds(5)
    );

    private static readonly Regex s_otherEntities = new(
        @"&(?:#[0-9]+|[A-Za-z0-9_]+);",
        RegexOptions.None,
        TimeSpan.FromSeconds(5)
    );

    // Strips HTML tags and decodes common entities without DOM parsing.
    private static int CountHtmlWords(string content)
    {
        var text = s_tags.Replace(content, " ");
        // One pass per entity, in the order of upstream.
        foreach (
            var (entity, value) in new[]
            {
                ("&nbsp;", " "),
                ("&amp;", "&"),
                ("&lt;", "<"),
                ("&gt;", ">"),
                ("&quot;", "\""),
            }
        )
        {
            text = s_entities.Replace(text, match =>
                string.Equals(match.Value, entity, StringComparison.OrdinalIgnoreCase)
                    ? value
                    : match.Value
            );
        }

        text = s_otherEntities.Replace(text, " ");
        return ContentScorer.CountWords(text);
    }

    private void Log(string message)
    {
        if (_debug)
        {
            Trace.WriteLine("Defuddle: " + message);
        }
    }

    // Maps to buildExtractorResponse.
    private DefuddleResponse BuildExtractorResponse(
        ExtractorResult extracted,
        DefuddleMetadata metadata,
        Stopwatch timer,
        BaseExtractor extractor,
        IReadOnlyList<MetaTagItem> pageMetaTags
    )
    {
        var contentHtml = SanitizeExtractorHtml(extracted.ContentHtml);
        var result = CreateResponse(
            contentHtml,
            metadata,
            ToJsonArray(metadata.SchemaOrgData),
            CountHtmlWords(contentHtml),
            timer,
            pageMetaTags
        );
        ApplyStandardVariables(result, extracted.Variables);
        result.ExtractorType = ExtractorType(extractor);
        result.Variables = GetExtractorVariables(extracted.Variables);
        return result;
    }

    private static string ExtractorType(BaseExtractor extractor) =>
        extractor.GetType().Name.Replace("Extractor", string.Empty).ToLowerInvariant();

    private static void ApplyStandardVariables(
        DefuddleResponse result,
        Dictionary<string, string>? variables
    )
    {
        string Pick(string key, string current) =>
            variables != null
            && variables.TryGetValue(key, out var value)
            && !string.IsNullOrEmpty(value)
                ? value
                : current;

        result.Title = Pick("title", result.Title);
        result.Description = Pick("description", result.Description);
        result.Author = Pick("author", result.Author);
        result.Published = Pick("published", result.Published);
        result.Site = Pick("site", result.Site);
        result.Language = Pick("language", result.Language);
    }

    /// <summary>
    /// Sanitizes and finalizes HTML produced by site extractors. Extractors build their output from strings, so it never passes
    /// through the DOM-based attribute sanitizer: parsing it into a DOM and running the same unsafe-element pass neutralizes
    /// injected event handlers or <c>javascript:</c> URLs, whichever extractor produced it. Maps to
    /// <c>_sanitizeExtractorHtml</c>.
    /// </summary>
    private string SanitizeExtractorHtml(string html)
    {
        if (string.IsNullOrEmpty(html))
        {
            return html;
        }

        var container = _doc.CreateElement("div");
        container.AppendChild(DefuddleDom.ParseHtml(_doc, html));
        if (DefuddleDom.IsDeeperThan(container, MaxDomDepth))
        {
            return DefuddleDom.EscapeHtml(DefuddleDom.GetPlainText(container));
        }

        if (_options.RemoveImages)
        {
            RemoveImages(container);
        }

        StripUnsafeElements(container);
        ResolveRelativeUrls(container);
        DefuddleStandardize.StandardizeExtractorOutput(container, _debug);
        return container.InnerHtml;
    }

    // The extractor variables that are not standard response fields.
    private static Dictionary<string, string>? GetExtractorVariables(
        Dictionary<string, string>? variables
    )
    {
        var custom = variables
            ?.Where(pair => !s_standardVariableKeys.Contains(pair.Key))
            .ToDictionary(pair => pair.Key, pair => pair.Value);
        return custom is { Count: > 0 } ? custom : null;
    }
}
