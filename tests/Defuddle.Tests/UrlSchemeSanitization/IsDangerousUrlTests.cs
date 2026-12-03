// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

namespace Defuddle.Tests.UrlSchemeSanitization;

public sealed class IsDangerousUrlTests
{
    [Fact]
    public void BlocksScriptSmugglingSchemes()
    {
        Assert.True(DefuddleDom.IsDangerousUrl("javascript:alert(1)"));
        Assert.True(DefuddleDom.IsDangerousUrl("data:text/html,<script>alert(1)</script>"));
        Assert.True(DefuddleDom.IsDangerousUrl("blob:https://evil.example/uuid"));
    }

    [Fact]
    public void AllowsInlineImagesAndOrdinaryUrls()
    {
        Assert.False(DefuddleDom.IsDangerousUrl("data:image/png;base64,iVBORw0KGgo="));
        Assert.False(DefuddleDom.IsDangerousUrl("https://example.com/a"));
        Assert.False(DefuddleDom.IsDangerousUrl("mailto:a@example.com"));
    }

    [Fact]
    public void AllowsRelativeUrlsWhichBbcodeAndCommentBuildersPass()
    {
        Assert.False(DefuddleDom.IsDangerousUrl("/relative/path"));
        Assert.False(DefuddleDom.IsDangerousUrl("#anchor"));
        Assert.False(DefuddleDom.IsDangerousUrl("page.html"));
    }

    [Fact]
    public void RejectsEveryDataUriWhenInlineImagesAreNotAllowed()
    {
        // iframe src: an SVG document in a frame can execute script, unlike <img>.
        Assert.True(DefuddleDom.IsDangerousUrl("data:image/svg+xml,<svg/>", false));
        Assert.True(DefuddleDom.IsDangerousUrl("data:image/png;base64,iVBORw0KGgo=", false));
        Assert.False(DefuddleDom.IsDangerousUrl("https://example.com/a", false));
    }

    [Fact]
    public void IgnoresWhitespaceAndControlCharactersUsedToEvadeMatching()
    {
        Assert.True(DefuddleDom.IsDangerousUrl("java\tscript:alert(1)"));
        Assert.True(DefuddleDom.IsDangerousUrl("  JavaScript:alert(1)"));
        Assert.True(DefuddleDom.IsDangerousUrl("data:\ntext/html,x"));
    }
}
