// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

namespace Defuddle.Cli.Tests.Fetch;

public sealed class FetchPageCharsetHandlingTests
{
    [Fact]
    public async Task HandlesTrailingCommaInCharset()
    {
        using var fetch = new StubFetch("text/html; charset=utf-8,");

        var html = await DefuddleFetch.FetchPageAsync(
            "https://example.com",
            DefuddleFetch.DefaultUA,
            context: fetch.Context
        );

        Assert.Contains("hello", html);
    }

    [Fact]
    public async Task HandlesQuotedCharset()
    {
        using var fetch = new StubFetch("text/html; charset=\"utf-8\"");

        var html = await DefuddleFetch.FetchPageAsync(
            "https://example.com",
            DefuddleFetch.DefaultUA,
            context: fetch.Context
        );

        Assert.Contains("hello", html);
    }
}
