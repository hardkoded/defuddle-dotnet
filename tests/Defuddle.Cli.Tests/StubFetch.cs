// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

using System.Net;
using System.Text;

namespace Defuddle.Cli.Tests;

/// <summary>
/// A <see cref="FetchContext"/> that needs no network. Stands for the stubbed `fetch` and environment variables of the
/// upstream tests. A connection to a proxy always fails, as a proxy host that does not exist does.
/// </summary>
internal sealed class StubFetch(string contentType = "text/html") : HttpMessageHandler
{
    private const string Html = "<html><head></head><body>hello</body></html>";

    public Dictionary<string, string> Environment { get; } = new(StringComparer.Ordinal);

    public bool FetchCalled { get; private set; }

    public FetchContext Context =>
        new()
        {
            Handler = this,
            GetEnvironmentVariable = name => Environment.GetValueOrDefault(name),
            Connect = (host, _, _) => throw new IOException("getaddrinfo ENOTFOUND " + host),
        };

    protected override Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken
    )
    {
        FetchCalled = true;
        var content = new ByteArrayContent(Encoding.UTF8.GetBytes(Html));
        content.Headers.TryAddWithoutValidation("Content-Type", contentType);
        return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = content });
    }
}
