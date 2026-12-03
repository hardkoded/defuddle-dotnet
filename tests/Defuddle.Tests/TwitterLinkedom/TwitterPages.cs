// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

using AngleSharp.Dom;

namespace Defuddle.Tests.TwitterLinkedom;

/// <summary>The helpers of <c>tests/twitter-linkedom.test.ts</c>.</summary>
internal static class TwitterPages
{
    public static string Tweet(string handle, string name, string text, string id) =>
        $"""
            <article data-testid="tweet">
                <div data-testid="User-Name">
                    <a href="/{handle}"><span>{name}</span></a>
                    <a href="/{handle}"><span>@{handle}</span></a>
                    <a href="/{handle}/status/{id}"><time datetime="2026-01-02T03:04:05.000Z">Jan 2</time></a>
                </div>
                <div data-testid="tweetText">{text}</div>
            </article>
            """;

    public static string Cell(string handle, string name, string text, string id) =>
        $"""<div data-testid="cellInnerDiv">{Tweet(handle, name, text, id)}</div>""";

    public static string Main { get; } =
        Cell(
            "examplename",
            "Example Name",
            "Durable formats outlast the apps that read them.",
            "1001"
        );

    public static string SelfReply { get; } =
        Cell("examplename", "Example Name", "A follow-up in the same thread.", "1002");

    public static string Reply { get; } =
        Cell("otherperson", "Other Person", "A reply from someone else.", "1003");

    public static string Discover { get; } =
        Cell("unrelated", "Unrelated Account", "Promoted content past the boundary.", "1004");

    public static IDocument Page(string body) =>
        TestHelpers.ParseDocument($"<!doctype html><html><body>{body}</body></html>");
}
