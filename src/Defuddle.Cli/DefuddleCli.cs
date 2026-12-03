// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

using System.Text;
using System.Text.Json.Nodes;
using AngleSharp.Html.Parser;

namespace Defuddle.Cli;

/// <summary>Options of the `parse` command. Maps to `ParseOptions` in `cli.ts`.</summary>
internal sealed class ParseOptions
{
    public string? Output { get; set; }

    public bool Markdown { get; set; }

    public bool Md { get; set; }

    public bool Json { get; set; }

    public bool Debug { get; set; }

    public string? Property { get; set; }

    public string? Lang { get; set; }

    public string? UserAgent { get; set; }

    public bool Frontmatter { get; set; }
}

/// <summary>Maps to `ParseResult` in `cli.ts`.</summary>
internal sealed record ParseResult(string Output);

/// <summary>The standard input of the process. Stands for `process.stdin`.</summary>
internal sealed record CliInput(TextReader Reader, bool IsTty);

/// <summary>The output streams of the process.</summary>
internal sealed record CliConsole(TextWriter Out, TextWriter Error, bool UseColor);

/// <summary>An error whose message the command prints. Stands for `Error`.</summary>
internal sealed class CliException(string message, Exception? innerException = null)
    : Exception(message, innerException);

/// <summary>The `parse` command. Maps to `cli.ts`.</summary>
internal static class DefuddleCli
{
    public static Task<string> ReadStdinAsync(
        CliInput input,
        CancellationToken cancellationToken = default
    ) => input.Reader.ReadToEndAsync(cancellationToken);

    public static async Task<ParseResult> ParseSourceAsync(
        string? source,
        ParseOptions options,
        CliInput input,
        FetchContext? fetch = null,
        CancellationToken cancellationToken = default
    )
    {
        // Handle --md alias
        var markdown = options.Markdown || options.Md;

        string html;
        string? url = null;

        var usesStdin = string.IsNullOrEmpty(source) || source == "-";
        var isUrl =
            !usesStdin
            && (
                source!.StartsWith("http://", StringComparison.Ordinal)
                || source.StartsWith("https://", StringComparison.Ordinal)
            );

        if (usesStdin)
        {
            if (input.IsTty)
            {
                throw new CliException(
                    "No input source provided. Pass a file path or URL, or pipe HTML to stdin."
                );
            }

            html = await ReadStdinAsync(input, cancellationToken).ConfigureAwait(false);
        }
        else if (isUrl)
        {
            url = source;
            var initialUserAgent = string.IsNullOrEmpty(options.UserAgent)
                ? DefuddleFetch.GetInitialUA(source!)
                : options.UserAgent!;
            html = await DefuddleFetch
                .FetchPageAsync(source!, initialUserAgent, options.Lang, fetch, cancellationToken)
                .ConfigureAwait(false);
        }
        else
        {
            html = await ReadFileAsync(source!, cancellationToken).ConfigureAwait(false);
        }

        Task<DefuddleResponse> Parse(string page) =>
            DefuddleParser.ParseHtmlAsync(
                page,
                new DefuddleOptions
                {
                    Url = url,
                    Debug = options.Debug,
                    Markdown = markdown,
                    SeparateMarkdown = markdown || options.Json,
                    Language = options.Lang,
                },
                cancellationToken
            );

        var result = await Parse(html).ConfigureAwait(false);

        // If no content was extracted from a URL, retry with bot UA.
        // Some sites (e.g. Obsidian Publish) serve pre-rendered content to bots.
        // Skipped when the user set a UA explicitly — respect their choice.
        if (isUrl && result.WordCount == 0 && string.IsNullOrEmpty(options.UserAgent))
        {
            try
            {
                var botHtml = await DefuddleFetch
                    .FetchPageAsync(
                        source!,
                        DefuddleFetch.BotUA,
                        options.Lang,
                        fetch,
                        cancellationToken
                    )
                    .ConfigureAwait(false);

                // Check for raw markdown before DOM parsing destroys whitespace
                var rawMarkdown = DefuddleFetch.ExtractRawMarkdown(botHtml);
                var botResult = await Parse(botHtml).ConfigureAwait(false);
                if (rawMarkdown != null)
                {
                    botResult.Content = DefuddleFetch.CleanMarkdownContent(rawMarkdown);
                    botResult.WordCount = ContentScorer.CountWords(botResult.Content);
                    result = botResult;
                }
                else if (botResult.WordCount > 0)
                {
                    result = botResult;
                }
            }
            catch (Exception exception)
                when (exception is not OutOfMemoryException
                    && !cancellationToken.IsCancellationRequested
                )
            {
                // Bot UA may be blocked — use original result
            }
        }

        // Check if parsing produced meaningful content
        var textContent = new HtmlParser()
            .ParseDocument("<!DOCTYPE html><html><body>" + result.Content + "</body></html>")
            .Body?.TextContent.TrimJs();
        if (string.IsNullOrEmpty(textContent))
        {
            throw new CliException(
                "No content could be extracted from " + (usesStdin ? "stdin" : source)
            );
        }

        // Format output
        string output;

        if (!string.IsNullOrEmpty(options.Property))
        {
            output = GetProperty(result, options.Property!);
        }
        else if (options.Json)
        {
            output = JsJson.Stringify(ToJson(result));
        }
        else
        {
            output = options.Frontmatter
                ? DefuddleFrontmatter.BuildFrontmatter(result, url) + result.Content
                : result.Content;
        }

        return new ParseResult(output);
    }

    /// <summary>Turns a file system exception into the message Node gives for it.</summary>
    internal static CliException FileError(Exception exception, string path, bool reading = false)
    {
        var message = exception switch
        {
            _ when Directory.Exists(path) => "EISDIR: illegal operation on a directory, "
                + (reading ? "read" : "open '" + path + "'"),
            FileNotFoundException or DirectoryNotFoundException =>
                "ENOENT: no such file or directory, open '" + path + "'",
            UnauthorizedAccessException => "EACCES: permission denied, open '" + path + "'",
            _ => exception.Message,
        };
        return new CliException(message, exception);
    }

    private static async Task<string> ReadFileAsync(
        string source,
        CancellationToken cancellationToken
    )
    {
        var filePath = Path.GetFullPath(source);
        try
        {
            return await File.ReadAllTextAsync(filePath, Encoding.UTF8, cancellationToken)
                .ConfigureAwait(false);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            throw FileError(exception, filePath, true);
        }
    }

    // Looks a member up in the response object of upstream. A member upstream leaves unset is missing.
    private static string GetProperty(DefuddleResponse result, string property)
    {
        var response = ToJson(result);
        response.Remove("metaTags");
        response["metaTags"] = MetaTags(result);
        if (result.ExtractorType != null)
        {
            response["extractorType"] = result.ExtractorType;
        }

        if (result.Debug != null)
        {
            response["debug"] = new JsonObject();
        }

        if (!response.TryGetPropertyValue(property, out var value))
        {
            throw new CliException("Property \"" + property + "\" not found in response");
        }

        return JsJson.ToJsString(value);
    }

    // The object `parse --json` prints. The order of the members is the order of upstream.
    private static JsonObject ToJson(DefuddleResponse result)
    {
        var json = new JsonObject
        {
            ["content"] = result.Content,
            ["title"] = result.Title,
            ["description"] = result.Description,
            ["domain"] = result.Domain,
            ["favicon"] = result.Favicon,
            ["image"] = result.Image,
            ["language"] = result.Language,
        };
        if (result.MetaTags != null)
        {
            json["metaTags"] = MetaTags(result);
        }

        json["parseTime"] = result.ParseTime;
        json["published"] = result.Published;
        json["author"] = result.Author;
        json["site"] = result.Site;
        json["schemaOrgData"] = result.SchemaOrgData?.DeepClone();
        json["wordCount"] = result.WordCount;
        if (!string.IsNullOrEmpty(result.ContentMarkdown))
        {
            json["contentMarkdown"] = result.ContentMarkdown;
        }

        if (result.Variables != null)
        {
            var variables = new JsonObject();
            foreach (var variable in result.Variables)
            {
                variables[variable.Key] = variable.Value;
            }

            json["variables"] = variables;
        }

        return json;
    }

    private static JsonArray? MetaTags(DefuddleResponse result)
    {
        if (result.MetaTags == null)
        {
            return null;
        }

        var tags = new JsonArray();
        foreach (var tag in result.MetaTags)
        {
            tags.Add(
                (JsonNode)
                    new JsonObject
                    {
                        ["name"] = tag.Name,
                        ["property"] = tag.Property,
                        ["content"] = tag.Content,
                    }
            );
        }

        return tags;
    }
}
