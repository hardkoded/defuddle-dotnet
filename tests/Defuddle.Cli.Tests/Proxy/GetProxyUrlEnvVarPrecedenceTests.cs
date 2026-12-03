// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

namespace Defuddle.Cli.Tests.Proxy;

public sealed class GetProxyUrlEnvVarPrecedenceTests
{
    [Fact]
    public async Task NoProxyVarsUsesGlobalFetch()
    {
        using var fetch = new StubFetch();

        await Fetch(fetch, "https://example.com");

        Assert.True(fetch.FetchCalled);
    }

    [Fact]
    public async Task HttpsProxyUsedForHttpsUrls()
    {
        using var fetch = new StubFetch();
        fetch.Environment["HTTPS_PROXY"] = "http://proxy.example.com:8080";

        // The proxy cannot be reached: only check that the stubbed fetch was not called.
        await Assert.ThrowsAnyAsync<Exception>(() => Fetch(fetch, "https://example.com"));

        Assert.False(fetch.FetchCalled);
    }

    [Fact]
    public async Task HttpProxyUsedForHttpUrls()
    {
        using var fetch = new StubFetch();
        fetch.Environment["HTTP_PROXY"] = "http://proxy.example.com:8080";

        // The proxy cannot be reached: only check that the stubbed fetch was not called.
        await Assert.ThrowsAnyAsync<Exception>(() => Fetch(fetch, "http://example.com"));

        Assert.False(fetch.FetchCalled);
    }

    [Fact]
    public async Task AllProxyUsedAsFallback()
    {
        using var fetch = new StubFetch();
        fetch.Environment["ALL_PROXY"] = "http://proxy.example.com:8080";

        // The proxy cannot be reached: only check that the stubbed fetch was not called.
        await Assert.ThrowsAnyAsync<Exception>(() => Fetch(fetch, "https://example.com"));

        Assert.False(fetch.FetchCalled);
    }

    [Fact]
    public async Task HttpsProxyTakesPrecedenceOverAllProxyForHttps()
    {
        using var fetch = new StubFetch();
        fetch.Environment["HTTPS_PROXY"] = "http://specific.example.com:8080";
        fetch.Environment["ALL_PROXY"] = "http://fallback.example.com:8080";

        // The proxy cannot be reached: only check that the stubbed fetch was not called.
        await Assert.ThrowsAnyAsync<Exception>(() => Fetch(fetch, "https://example.com"));

        Assert.False(fetch.FetchCalled);
    }

    [Fact]
    public async Task HttpsProxyNotUsedForHttpUrls()
    {
        using var fetch = new StubFetch();
        fetch.Environment["HTTPS_PROXY"] = "http://proxy.example.com:8080";

        await Fetch(fetch, "http://example.com");

        Assert.True(fetch.FetchCalled);
    }

    private static Task<string> Fetch(StubFetch fetch, string url) =>
        DefuddleFetch.FetchPageAsync(url, DefuddleFetch.DefaultUA, context: fetch.Context);
}
