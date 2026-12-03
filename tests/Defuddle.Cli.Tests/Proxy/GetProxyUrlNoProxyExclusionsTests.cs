// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

namespace Defuddle.Cli.Tests.Proxy;

public sealed class GetProxyUrlNoProxyExclusionsTests
{
    [Fact]
    public async Task NoProxyWildcardBypassesProxy()
    {
        using var fetch = new StubFetch();
        fetch.Environment["HTTPS_PROXY"] = "http://proxy.example.com:8080";
        fetch.Environment["NO_PROXY"] = "*";

        await Fetch(fetch, "https://example.com");

        Assert.True(fetch.FetchCalled);
    }

    [Fact]
    public async Task NoProxyExactHostnameBypassesProxy()
    {
        using var fetch = new StubFetch();
        fetch.Environment["HTTPS_PROXY"] = "http://proxy.example.com:8080";
        fetch.Environment["NO_PROXY"] = "example.com";

        await Fetch(fetch, "https://example.com");

        Assert.True(fetch.FetchCalled);
    }

    [Fact]
    public async Task NoProxyDoesNotMatchUnrelatedHostname()
    {
        using var fetch = new StubFetch();
        fetch.Environment["HTTPS_PROXY"] = "http://proxy.example.com:8080";
        fetch.Environment["NO_PROXY"] = "other.com";

        // The proxy cannot be reached: only check that the stubbed fetch was not called.
        await Assert.ThrowsAnyAsync<Exception>(() => Fetch(fetch, "https://example.com"));

        Assert.False(fetch.FetchCalled);
    }

    [Fact]
    public async Task NoProxyLeadingDotMatchesSubdomain()
    {
        using var fetch = new StubFetch();
        fetch.Environment["HTTPS_PROXY"] = "http://proxy.example.com:8080";
        fetch.Environment["NO_PROXY"] = ".example.com";

        await Fetch(fetch, "https://sub.example.com");

        Assert.True(fetch.FetchCalled);
    }

    [Fact]
    public async Task NoProxyLeadingDotMatchesBareDomain()
    {
        using var fetch = new StubFetch();
        fetch.Environment["HTTPS_PROXY"] = "http://proxy.example.com:8080";
        fetch.Environment["NO_PROXY"] = ".example.com";

        await Fetch(fetch, "https://example.com");

        Assert.True(fetch.FetchCalled);
    }

    [Fact]
    public async Task NoProxyLeadingDotDoesNotMatchUnrelatedDomain()
    {
        using var fetch = new StubFetch();
        fetch.Environment["HTTPS_PROXY"] = "http://proxy.example.com:8080";
        fetch.Environment["NO_PROXY"] = ".example.com";

        // The proxy cannot be reached: only check that the stubbed fetch was not called.
        await Assert.ThrowsAnyAsync<Exception>(() => Fetch(fetch, "https://notexample.com"));

        Assert.False(fetch.FetchCalled);
    }

    [Fact]
    public async Task NoProxyCommaSeparatedList()
    {
        using var fetch = new StubFetch();
        fetch.Environment["HTTPS_PROXY"] = "http://proxy.example.com:8080";
        fetch.Environment["NO_PROXY"] = "other.com, example.com, another.com";

        await Fetch(fetch, "https://example.com");

        Assert.True(fetch.FetchCalled);
    }

    [Fact]
    public async Task MalformedProxyUrlReturnsNullUsesGlobalFetch()
    {
        using var fetch = new StubFetch();
        fetch.Environment["HTTPS_PROXY"] = "not-a-valid-url";

        await Fetch(fetch, "https://example.com");

        Assert.True(fetch.FetchCalled);
    }

    private static Task<string> Fetch(StubFetch fetch, string url) =>
        DefuddleFetch.FetchPageAsync(url, DefuddleFetch.DefaultUA, context: fetch.Context);
}
