// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

using System.Net.Http;
using System.Text;

namespace Defuddle;

/// <summary>Headers of a request an extractor makes.</summary>
internal sealed class HeaderCollection
{
    private readonly List<KeyValuePair<string, string>> _items = [];

    public IReadOnlyList<KeyValuePair<string, string>> Items => _items;

    public void Add(string name, string value) =>
        _items.Add(new KeyValuePair<string, string>(name, value));

    public string? Get(string name)
    {
        foreach (var item in _items)
        {
            if (string.Equals(item.Key, name, StringComparison.OrdinalIgnoreCase))
            {
                return item.Value;
            }
        }

        return null;
    }
}

/// <summary>The request of one <see cref="DownloadFetch"/> call.</summary>
internal sealed class DownloadRequest(HeaderCollection? headers, CancellationToken abortSignal)
{
    public HeaderCollection Headers { get; } = headers ?? new HeaderCollection();

    public CancellationToken AbortSignal { get; } = abortSignal;

    public string Method { get; set; } = "GET";

    public byte[]? Body { get; set; }

    /// <summary>Largest body the fetch may read. Extractor responses are small documents.</summary>
    public long MaxBytes { get; set; } = 10L * 1024L * 1024L;
}

/// <summary>One buffered HTTP response.</summary>
internal sealed class DownloadResponse(int status, byte[]? body)
{
    public int Status { get; } = status;

    public byte[]? Body { get; } = body;

    public bool Ok => Status is >= 200 and <= 299;

    /// <summary>The URL of the response, after any redirects. Null when the fetch does not report it. Maps to <c>url</c>.</summary>
    public string? Url { get; init; }

    /// <summary>A successful UTF-8 response. The media type documents the stubbed response.</summary>
    public static DownloadResponse Text(string? text, string? mediaType = null) =>
        new(200, Encoding.UTF8.GetBytes(text ?? string.Empty));
}

/// <summary>Fetches one URL. Stands for the <c>fetch</c> option of defuddle.</summary>
internal delegate Task<DownloadResponse> DownloadFetch(string url, DownloadRequest request);

/// <summary>The <see cref="DownloadFetch"/> over an <see cref="HttpClient"/>.</summary>
internal static class Http
{
    // The shared client serves unrelated callers, so it keeps no cookies from one request to the next.
    private static readonly Lazy<HttpClient> s_shared = new(() => new HttpClient(SharedHandler()));

    private static HttpMessageHandler SharedHandler() =>
#if NET
        // A long-lived client has to reconnect now and then to notice DNS changes.
        new SocketsHttpHandler
        {
            UseCookies = false,
            PooledConnectionLifetime = TimeSpan.FromMinutes(5),
        };
#else
        new HttpClientHandler { UseCookies = false };
#endif

    public static DownloadFetch FetchWith(HttpClient? client) =>
        (url, request) => SendAsync(client ?? s_shared.Value, url, request);

    private static async Task<DownloadResponse> SendAsync(
        HttpClient client,
        string url,
        DownloadRequest request
    )
    {
        using var message = new HttpRequestMessage(new HttpMethod(request.Method), url);
        if (request.Body != null)
        {
            message.Content = new ByteArrayContent(request.Body);
        }

        foreach (var header in request.Headers.Items)
        {
            if (!message.Headers.TryAddWithoutValidation(header.Key, header.Value))
            {
                message.Content?.Headers.Remove(header.Key);
                message.Content?.Headers.TryAddWithoutValidation(header.Key, header.Value);
            }
        }

        using var response = await client
            .SendAsync(message, HttpCompletionOption.ResponseHeadersRead, request.AbortSignal)
            .ConfigureAwait(false);
        var status = (int)response.StatusCode;
        if (!response.IsSuccessStatusCode)
        {
            return new DownloadResponse(status, null);
        }

#if NET
        using var stream = await response
            .Content.ReadAsStreamAsync(request.AbortSignal)
            .ConfigureAwait(false);
#else
        // .NET Framework streams don't all watch the token of a read. Disposing the response ends a stalled one.
        using var abort = request.AbortSignal.Register(response.Dispose);
        using var stream = await response.Content.ReadAsStreamAsync().ConfigureAwait(false);
#endif
        using var buffer = new MemoryStream();
        var chunk = new byte[81920];
        int read;
        try
        {
            while (
                (
                    read = await stream
                        .ReadAsync(chunk, 0, chunk.Length, request.AbortSignal)
                        .ConfigureAwait(false)
                ) > 0
            )
            {
                if (buffer.Length + read > request.MaxBytes)
                {
                    throw new HttpRequestException("The response of " + url + " is too large.");
                }

                buffer.Write(chunk, 0, read);
            }
        }
        catch (Exception exception)
            when (exception is not OperationCanceledException
                && request.AbortSignal.IsCancellationRequested
            )
        {
            throw new OperationCanceledException(request.AbortSignal);
        }

        return new DownloadResponse(status, buffer.ToArray())
        {
            Url = response.RequestMessage?.RequestUri?.AbsoluteUri,
        };
    }
}
