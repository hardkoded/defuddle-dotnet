// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

namespace Defuddle.Tests.ThreadHandles;

/// <summary>Maps to <c>describe('Thread classification')</c> in <c>tests/thread-handles.test.ts</c>.</summary>
public sealed class ThreadClassificationTests
{
    [Fact]
    public void KeepsMastodonRepliesAsCommentsWhenHandlesAreMissing()
    {
        const string url = "https://mastodon.social/@user/12345678";
        var document = TestHelpers.ParseDocument(
            TestHelpers.ReadFixture("comments--mastodon.social-@user-12345678")
        );
        foreach (var element in document.QuerySelectorAll(".display-name__account").ToList())
        {
            element.Remove();
        }

        var result = new DefuddleParser(document, new DefuddleOptions { Url = url }).Parse();

        Assert.Equal("mastodon", result.ExtractorType);
        Assert.Contains("class=\"mastodon comments\"", result.Content);
    }
}
