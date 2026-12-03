// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.RegularExpressions;

namespace Defuddle.Cli;

/// <summary>
/// What a fetch takes from its surroundings. Upstream reads `process.env` and the global `fetch`; tests replace them.
/// </summary>
internal sealed class FetchContext
{
    public Func<string, string?> GetEnvironmentVariable { get; init; } =
        Environment.GetEnvironmentVariable;

    /// <summary>Sends the requests that do not go through a proxy. Stands for the global `fetch`.</summary>
    public HttpMessageHandler? Handler { get; init; }

    /// <summary>Opens the connection to a proxy.</summary>
    public Func<string, int, CancellationToken, ValueTask<Stream>> Connect { get; init; } =
        DefuddleFetch.ConnectAsync;
}

/// <summary>Downloads pages. Maps to `fetch.ts`.</summary>
internal static class DefuddleFetch
{
    private const int MaxSize = 5 * 1024 * 1024; // 5MB
    private const int MaxRedirects = 20; // The limit of fetch.
    private const int MaxProxyRedirects = 10;
    private const int MaxConnectResponseSize = 64 * 1024;
    private const int DefaultProxyPort = 8080;

    public static readonly TimeSpan FetchTimeout = TimeSpan.FromSeconds(10);

    public const string DefaultUA = "Mozilla/5.0 (compatible; Defuddle/1.0; +https://defuddle.md)";

    public const string BotUA = DefaultUA + " bot";

    // Domains that serve better content to bot user agents (e.g. SSR vs client-rendered)
    public static IReadOnlyList<string> BotUADomains { get; } = ["github.com"];

    private static readonly Regex s_headerCharset = DefuddleJsRegex.Create(
        @"charset=[""']?([^\s;,""']+)",
        RegexOptions.IgnoreCase
    );

    private static readonly Regex s_metaCharset = DefuddleJsRegex.Create(
        @"<meta[^>]+charset=[""']?([^\s""';>]+)",
        RegexOptions.IgnoreCase
    );

    private static readonly Regex s_metaHttpEquiv = DefuddleJsRegex.Create(
        @"<meta[^>]+content=[""'][^""']*charset=([^\s""';]+)",
        RegexOptions.IgnoreCase
    );

    private static readonly Regex s_body = DefuddleJsRegex.Create(
        @"<body[^>]*>([\s\S]*?)<\/body>",
        RegexOptions.IgnoreCase
    );

    private static readonly Regex s_nonText = DefuddleJsRegex.Create(
        @"<(script|style|noscript)[^>]*>[\s\S]*?<\/\1>",
        RegexOptions.IgnoreCase
    );

    private static readonly Regex s_tag = DefuddleJsRegex.Create(@"<[^>]+>");

    private static readonly Regex[] s_markdownSignals =
    [
        DefuddleJsRegex.Create(@"^#{1,6}\s+\S", RegexOptions.Multiline),
        DefuddleJsRegex.Create(@"\*\*[^*\n]+\*\*", RegexOptions.Multiline),
        DefuddleJsRegex.Create(@"\[[^\]]+\]\([^)]+\)", RegexOptions.Multiline),
        DefuddleJsRegex.Create(@"^\s*[-*+]\s+\S", RegexOptions.Multiline),
        DefuddleJsRegex.Create(@"^\s*\d+\.\s+\S", RegexOptions.Multiline),
        DefuddleJsRegex.Create(@"^>\s+\S", RegexOptions.Multiline),
        DefuddleJsRegex.Create(@"```", RegexOptions.Multiline),
    ];

    private static readonly Regex s_title = DefuddleJsRegex.Create(@"^# [^\r\n]+\n+");

    private static readonly Regex s_blankLines = DefuddleJsRegex.Create(@"\n{3,}");

    public static string GetInitialUA(string targetUrl)
    {
        if (
            Uri.TryCreate(targetUrl, UriKind.Absolute, out var uri)
            && BotUADomains.Any(domain => IsSameOrSubdomain(uri.Host, domain))
        )
        {
            return BotUA;
        }

        return DefaultUA;
    }

    /// <summary>Downloads an HTML page. Maps to `fetchPage`.</summary>
    public static async Task<string> FetchPageAsync(
        string targetUrl,
        string userAgent,
        string? language = null,
        FetchContext? context = null,
        CancellationToken cancellationToken = default
    )
    {
        context ??= new FetchContext();
        var headers = new List<KeyValuePair<string, string>>
        {
            new("User-Agent", userAgent),
            new("Accept", "text/html,application/xhtml+xml"),
        };
        if (!string.IsNullOrEmpty(language))
        {
            headers.Add(new("Accept-Language", language!));
        }

        var proxy = GetProxyUrl(targetUrl, context);
        if (proxy != null)
        {
            return await FetchPageViaProxyAsync(
                    ParseUrl(targetUrl),
                    proxy,
                    headers,
                    context,
                    cancellationToken
                )
                .ConfigureAwait(false);
        }

        var target = ParseUrl(targetUrl);
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(FetchTimeout);
        using var ownHandler = context.Handler == null ? CreateDirectHandler() : null;
        using var client = new HttpMessageInvoker(context.Handler ?? ownHandler!, false);

        try
        {
            using var response = await SendFollowingRedirectsAsync(
                    client,
                    target,
                    headers,
                    timeout.Token
                )
                .ConfigureAwait(false);

            if (!response.IsSuccessStatusCode)
            {
                throw new CliException(
                    "Failed to fetch: " + (int)response.StatusCode + " " + response.ReasonPhrase
                );
            }

            var contentType = ContentHeader(response, "Content-Type") ?? string.Empty;
            ValidateContentType(contentType);

            // check content-length before downloading to avoid fetching oversized responses
            ValidateContentLength(ContentHeader(response, "Content-Length"));

            var (buffer, size) = await ReadBodyAsync(response, false, timeout.Token)
                .ConfigureAwait(false);
            ValidateSize(size);
            return DecodeHtml(buffer, contentType);
        }
        catch (OperationCanceledException exception)
            when (!cancellationToken.IsCancellationRequested)
        {
            throw TimedOut(exception);
        }
        catch (Exception exception) when (exception is HttpRequestException or IOException)
        {
            throw new CliException("fetch failed", exception);
        }
    }

    /// <summary>
    /// Extracts raw markdown from HTML before DOM parsing. Some sites (e.g. Obsidian Publish) embed raw markdown in a text
    /// node for bot user agents, and DOM parsing destroys whitespace like tab indentation. Maps to `extractRawMarkdown`.
    /// </summary>
    public static string? ExtractRawMarkdown(string html)
    {
        var body = s_body.Match(html);
        if (!body.Success)
        {
            return null;
        }

        var textContent = s_tag
            .Replace(s_nonText.Replace(body.Groups[1].Value, string.Empty), string.Empty)
            .TrimJs();
        return textContent.Length > 0 && IsMarkdownContent(textContent) ? textContent : null;
    }

    /// <summary>Maps to `cleanMarkdownContent`.</summary>
    public static string CleanMarkdownContent(string content)
    {
        var markdown = content
            .Replace("&amp;", "&", StringComparison.Ordinal)
            .Replace("&lt;", "<", StringComparison.Ordinal)
            .Replace("&gt;", ">", StringComparison.Ordinal)
            .Replace("&quot;", "\"", StringComparison.Ordinal)
            .Replace("&#39;", "'", StringComparison.Ordinal)
            .TrimJs();

        var title = s_title.Match(markdown);
        if (title.Success)
        {
            markdown = markdown[title.Length..];
        }

        markdown = DefuddleMarkdown.TransformOutsideCodeFences(markdown, text =>
            s_blankLines.Replace(text, "\n\n")
        );

        return markdown.TrimJs();
    }

    internal static async ValueTask<Stream> ConnectAsync(
        string host,
        int port,
        CancellationToken cancellationToken
    )
    {
        var socket = new Socket(SocketType.Stream, ProtocolType.Tcp) { NoDelay = true };
        try
        {
            await socket.ConnectAsync(host, port, cancellationToken).ConfigureAwait(false);
            return new NetworkStream(socket, true);
        }
        catch
        {
            socket.Dispose();
            throw;
        }
    }

    private static bool IsMarkdownContent(string content) =>
        s_markdownSignals.Count(signal => signal.IsMatch(content)) >= 2;

    private static bool IsSameOrSubdomain(string hostname, string domain) =>
        hostname == domain || hostname.EndsWith("." + domain, StringComparison.Ordinal);

    private static Uri ParseUrl(string url) =>
        Uri.TryCreate(url, UriKind.Absolute, out var uri) && IsHttp(uri)
            ? uri
            : throw new CliException("Failed to parse URL from " + url);

    private static bool IsHttp(Uri uri) =>
        uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps;

    private static Uri? GetProxyUrl(string targetUrl, FetchContext context)
    {
        string? Variable(string name)
        {
            var value = context.GetEnvironmentVariable(name);
            return string.IsNullOrEmpty(value) ? null : value;
        }

        var isHttps = targetUrl.StartsWith("https:", StringComparison.Ordinal);
        var raw = (isHttps ? Variable("HTTPS_PROXY") ?? Variable("https_proxy") : null)
            ?? Variable("HTTP_PROXY")
            ?? Variable("http_proxy")
            ?? Variable("ALL_PROXY")
            ?? Variable("all_proxy");
        if (raw == null)
        {
            return null;
        }

        // Check NO_PROXY / no_proxy exclusion list
        var noProxy = context.GetEnvironmentVariable("NO_PROXY")
            ?? context.GetEnvironmentVariable("no_proxy")
            ?? string.Empty;
        if (noProxy.Length > 0)
        {
            var hostname = ParseUrl(targetUrl).Host;
            var excluded = noProxy
                .Split(',')
                .Select(pattern => pattern.Trim())
                .Any(pattern =>
                {
                    if (pattern == "*")
                    {
                        return true;
                    }

                    if (pattern.StartsWith('.'))
                    {
                        return hostname.EndsWith(pattern, StringComparison.Ordinal)
                            || hostname == pattern[1..];
                    }

                    return IsSameOrSubdomain(hostname, pattern);
                });
            if (excluded)
            {
                return null;
            }
        }

        return Uri.TryCreate(raw, UriKind.Absolute, out var proxy) && !proxy.IsFile ? proxy : null;
    }

    private static SocketsHttpHandler CreateDirectHandler() =>
        new()
        {
            // The proxy variables are read by GetProxyUrl, and fetch ignores the proxy of the system.
            UseProxy = false,
            UseCookies = false,
            AllowAutoRedirect = false,
            AutomaticDecompression = DecompressionMethods.All,
            // A rejected response may still be streaming. Close it instead of reading the rest.
            MaxResponseDrainSize = 0,
        };

    private static HttpRequestMessage CreateRequest(
        Uri url,
        IEnumerable<KeyValuePair<string, string>> headers
    )
    {
        var request = new HttpRequestMessage(HttpMethod.Get, url);
        foreach (var header in headers)
        {
            request.Headers.TryAddWithoutValidation(header.Key, header.Value);
        }

        return request;
    }

    private static string? RedirectLocation(HttpResponseMessage response) =>
        (int)response.StatusCode is 301 or 302 or 303 or 307 or 308
        && response.Headers.NonValidated.TryGetValues("Location", out var values)
            ? values.First()
            : null;

    private static async Task<HttpResponseMessage> SendFollowingRedirectsAsync(
        HttpMessageInvoker client,
        Uri url,
        IReadOnlyList<KeyValuePair<string, string>> headers,
        CancellationToken cancellationToken
    )
    {
        for (var redirects = 0; ; redirects++)
        {
            using var request = CreateRequest(url, headers);
            var response = await client.SendAsync(request, cancellationToken).ConfigureAwait(false);
            var location = RedirectLocation(response);
            if (string.IsNullOrEmpty(location))
            {
                return response;
            }

            response.Dispose();
            if (
                redirects >= MaxRedirects
                || !Uri.TryCreate(url, location, out var next)
                || !IsHttp(next)
            )
            {
                throw new CliException("fetch failed");
            }

            url = next;
        }
    }

    private static string? ContentHeader(HttpResponseMessage response, string name) =>
        response.Content.Headers.NonValidated.TryGetValues(name, out var values)
            ? string.Join(", ", values)
            : null;

    // Reads the whole body to know its size, but keeps no more than MaxSize bytes. A proxied response stops at the limit.
    private static async Task<(byte[] Buffer, long Size)> ReadBodyAsync(
        HttpResponseMessage response,
        bool stopAtLimit,
        CancellationToken cancellationToken
    )
    {
        using var stream = await response
            .Content.ReadAsStreamAsync(cancellationToken)
            .ConfigureAwait(false);
        using var buffer = new MemoryStream();
        var chunk = new byte[81920];
        long size = 0;
        int read;
        while ((read = await stream.ReadAsync(chunk, cancellationToken).ConfigureAwait(false)) > 0)
        {
            size += read;
            if (size <= MaxSize)
            {
                buffer.Write(chunk, 0, read);
            }
            else if (stopAtLimit)
            {
                throw new CliException("Page too large (>" + (MaxSize / 1024 / 1024) + "MB)");
            }
        }

        return (buffer.ToArray(), size);
    }

    private static CliException TimedOut(Exception exception) =>
        new("Timed out fetching page after " + (int)FetchTimeout.TotalSeconds + "s", exception);

    private static void ValidateContentType(string contentType)
    {
        if (
            !contentType.Contains("text/html", StringComparison.Ordinal)
            && !contentType.Contains("application/xhtml+xml", StringComparison.Ordinal)
        )
        {
            throw new CliException("Not an HTML page (content-type: " + contentType + ")");
        }
    }

    private static void ValidateContentLength(string? contentLength)
    {
        if (long.TryParse(contentLength, out var bytes))
        {
            ValidateSize(bytes);
        }
    }

    private static void ValidateSize(long bytes)
    {
        if (bytes > MaxSize)
        {
            var megabytes = Math.Round(bytes / 1024d / 1024d, MidpointRounding.AwayFromZero);
            throw new CliException("Page too large (" + (long)megabytes + "MB, max 5MB)");
        }
    }

    // A GET through a proxy. HTTPS targets get a CONNECT tunnel, and HTTP targets send the full URL to the proxy.
    private static async Task<string> FetchPageViaProxyAsync(
        Uri target,
        Uri proxy,
        IReadOnlyList<KeyValuePair<string, string>> headers,
        FetchContext context,
        CancellationToken cancellationToken,
        int redirectsLeft = MaxProxyRedirects
    )
    {
        var proxyHost = proxy.Host.Length > 0 ? proxy.DnsSafeHost : "localhost";
        var proxyPort = proxy.IsDefaultPort || proxy.Port < 0 ? DefaultProxyPort : proxy.Port;
        string? authorization = null;
        var user = proxy.UserInfo.Split(':', 2);
        if (user[0].Length > 0)
        {
            var password = user.Length > 1 ? user[1] : string.Empty;
            authorization =
                "Basic "
                + Convert.ToBase64String(
                    Encoding.UTF8.GetBytes(
                        Uri.UnescapeDataString(user[0]) + ":" + Uri.UnescapeDataString(password)
                    )
                );
        }

        var isHttps = target.Scheme == Uri.UriSchemeHttps;
        using var handler = new SocketsHttpHandler
        {
            UseCookies = false,
            AllowAutoRedirect = false,
            MaxResponseDrainSize = 0,
            UseProxy = !isHttps,
            Proxy = isHttps
                ? null
                : new FixedProxy(new UriBuilder("http", proxyHost, proxyPort).Uri),
            ConnectCallback = async (_, token) =>
            {
                var stream = await context
                    .Connect(proxyHost, proxyPort, token)
                    .ConfigureAwait(false);
                if (!isHttps)
                {
                    return stream;
                }

                try
                {
                    await OpenTunnelAsync(stream, target, authorization, token)
                        .ConfigureAwait(false);
                    return stream;
                }
                catch
                {
                    await stream.DisposeAsync().ConfigureAwait(false);
                    throw;
                }
            },
        };
        using var client = new HttpMessageInvoker(handler, false);
        using var request = CreateRequest(target, headers);
        request.Headers.Host = target.Host;
        if (!isHttps && authorization != null)
        {
            request.Headers.TryAddWithoutValidation("Proxy-Authorization", authorization);
        }

        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(FetchTimeout);
        try
        {
            using var response = await client
                .SendAsync(request, timeout.Token)
                .ConfigureAwait(false);
            var (buffer, size) = await ReadBodyAsync(response, true, timeout.Token)
                .ConfigureAwait(false);
            var status = (int)response.StatusCode;
            var location = RedirectLocation(response);
            if (!string.IsNullOrEmpty(location) && redirectsLeft > 0)
            {
                var next =
                    Uri.TryCreate(target, location, out var redirect) && IsHttp(redirect)
                        ? redirect
                        : throw new CliException("Invalid URL");
                return await FetchPageViaProxyAsync(
                        next,
                        proxy,
                        headers,
                        context,
                        cancellationToken,
                        redirectsLeft - 1
                    )
                    .ConfigureAwait(false);
            }

            if (status is < 200 or >= 300)
            {
                throw new CliException("Failed to fetch: " + status);
            }

            var contentType = ContentHeader(response, "Content-Type") ?? string.Empty;
            ValidateContentType(contentType);
            ValidateContentLength(ContentHeader(response, "Content-Length"));
            ValidateSize(size);
            return DecodeHtml(buffer, contentType);
        }
        catch (OperationCanceledException exception)
            when (!cancellationToken.IsCancellationRequested)
        {
            throw TimedOut(exception);
        }
        catch (Exception exception) when (exception is HttpRequestException or IOException)
        {
            // The reason is the innermost error, such as a refused connection or a failed CONNECT.
            throw new CliException(exception.GetBaseException().Message, exception);
        }
    }

    private static async Task OpenTunnelAsync(
        Stream stream,
        Uri target,
        string? authorization,
        CancellationToken cancellationToken
    )
    {
        var authority = target.Host + ":" + target.Port;
        var connect =
            "CONNECT "
            + authority
            + " HTTP/1.1\r\nHost: "
            + authority
            + "\r\n"
            + (
                authorization == null
                    ? string.Empty
                    : "Proxy-Authorization: " + authorization + "\r\n"
            )
            + "\r\n";
        await stream
            .WriteAsync(Encoding.ASCII.GetBytes(connect), cancellationToken)
            .ConfigureAwait(false);

        // One byte at a time, so that nothing of the tunneled connection is consumed.
        var response = new StringBuilder();
        var next = new byte[1];
        while (!response.ToString().EndsWith("\r\n\r\n", StringComparison.Ordinal))
        {
            if (
                response.Length >= MaxConnectResponseSize
                || await stream.ReadAsync(next, cancellationToken).ConfigureAwait(false) == 0
            )
            {
                throw new IOException("The proxy closed the CONNECT request without a response.");
            }

            response.Append((char)next[0]);
        }

        var status = response.ToString().Split(' ', 3);
        var code = status.Length > 1 ? status[1].Trim() : string.Empty;
        if (code != "200")
        {
            throw new IOException("Proxy CONNECT failed: " + code);
        }
    }

    private static string DetectCharset(string contentType, byte[] buffer)
    {
        var header = s_headerCharset.Match(contentType);
        if (header.Success)
        {
            return header.Groups[1].Value.ToLowerInvariant();
        }

        var head = Encoding.Latin1.GetString(buffer, 0, Math.Min(buffer.Length, 1024));
        var meta = s_metaCharset.Match(head);
        if (meta.Success)
        {
            return meta.Groups[1].Value.ToLowerInvariant();
        }

        var httpEquiv = s_metaHttpEquiv.Match(head);
        if (httpEquiv.Success)
        {
            return httpEquiv.Groups[1].Value.ToLowerInvariant();
        }

        var length = Math.Min(buffer.Length, 8192);
        for (var i = 0; i < length; i++)
        {
            int b = buffer[i];
            if (b is >= 0x80 and <= 0x9F)
            {
                return "windows-1252";
            }

            if (b is >= 0xC0 and <= 0xF7)
            {
                var sequenceLength =
                    b < 0xE0 ? 2
                    : b < 0xF0 ? 3
                    : 4;
                var valid = true;
                for (var j = 1; j < sequenceLength && i + j < length; j++)
                {
                    if ((buffer[i + j] & 0xC0) != 0x80)
                    {
                        valid = false;
                        break;
                    }
                }

                if (!valid)
                {
                    return "windows-1252";
                }

                i += sequenceLength - 1;
            }
        }

        return "utf-8";
    }

    private static string DecodeHtml(byte[] buffer, string contentType)
    {
        var charset = DetectCharset(contentType, buffer);
        var encoding = TextEncodings.Get(charset);
        if (encoding == null)
        {
            throw new CliException("The \"" + charset + "\" encoding is not supported");
        }

        if (encoding.CodePage == TextEncodings.Windows1252)
        {
            return TextEncodings.DecodeWindows1252(buffer);
        }

        var preamble = encoding.CodePage is 65001 or 1200 or 1201 ? encoding.GetPreamble() : [];
        var start =
            preamble.Length > 0 && buffer.AsSpan().StartsWith(preamble) ? preamble.Length : 0;
        return encoding.GetString(buffer, start, buffer.Length - start);
    }

    // Sends every request to one proxy. WebProxy would skip it for local addresses.
    private sealed class FixedProxy(Uri proxy) : IWebProxy
    {
        public ICredentials? Credentials { get; set; }

        public Uri GetProxy(Uri destination) => proxy;

        public bool IsBypassed(Uri host) => false;
    }
}
