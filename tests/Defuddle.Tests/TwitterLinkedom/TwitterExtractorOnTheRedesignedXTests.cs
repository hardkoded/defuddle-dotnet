// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

using static Defuddle.Tests.TwitterLinkedom.TwitterPages;

namespace Defuddle.Tests.TwitterLinkedom;

public sealed class TwitterExtractorOnTheRedesignedXTests
{
    private const string RedesignUrl = "https://x.com/examplename/status/2120597035028255136";

    // The X web app released in late 2026: no data-testid attributes, no <time>,
    // and one list item per conversation entry. Snowflake IDs carry the date.
    private static string Post(
        string handle,
        string name,
        string text,
        string id,
        string inner = ""
    ) =>
        $"""
            <article>
                <div data-post-avatar="true"><a href="/{handle}"><img alt="@{handle}" src="https://pbs.twimg.com/profile_images/1/a_normal.jpg"></a></div>
                <div>
                    <span><a href="/{handle}"><div dir="auto">{name}</div></a></span>
                    <span><a href="/{handle}"><span>@{handle}</span></a></span>
                    <span><a href="/{handle}/status/{id}">Nov 11</a></span>
                </div>
                <div dir="auto" lang="en"><span>{text}</span></div>
                {inner}
                <div role="group" aria-label="1 reply, 2 likes, 1000 views">
                    <div data-engagement-action="reply"><a href="/compose/post?in_reply_to={id}"><span>1</span></a></div>
                </div>
            </article>
            """;

    private static string Quoted(string handle, string name, string text, string id) =>
        $"""
            <div role="link" data-href="/{handle}/status/{id}" data-slot="embedded-tweet-frame">
                <a href="/{handle}/status/{id}" tabindex="-1"></a>
                {Post(handle, name, text, id)}
            </div>
            """;

    private static async Task<DefuddleResponse> ParseRedesignAsync(params string[] items)
    {
        var list = string.Concat(items.Select(item => $"<li>{item}</li>"));
        var document = Page(
            $"""
            <main>
                <section aria-labelledby="conversation">
                    <h2 id="conversation">Conversation</h2>
                    <div><ul>{list}</ul></div>
                </section>
            </main>
            """
        );
        using var offline = TestHelpers.OfflineClient();
        var options = new DefuddleOptions
        {
            Url = RedesignUrl,
            Markdown = true,
            HttpClient = offline,
        };
        return await new DefuddleParser(document, options).ParseAsync();
    }

    [Fact]
    public async Task MainPostQuotedPostThreadAndNestedReplies()
    {
        var quoted = Quoted(
            "olderaccount",
            "Older Account",
            "The original quoted post.",
            "1688610782509211648"
        );
        var result = await ParseRedesignAsync(
            $"""<div tabindex="-1">{Post("examplename", "Example Name", "Durable formats outlast the apps that read them.", "2120597035028255136", quoted)}</div>""",
            $"""<div><div role="link">{Post("examplename", "Example Name", "A follow-up in the same thread.", "2120597400000000000")}</div></div>""",
            $"""
            <div><div role="link">{Post(
                "otherperson",
                "Other Person",
                "A reply from someone else.",
                "2120605895327367229"
            )}</div>
            <div><div role="link">{Post(
                "examplename",
                "Example Name",
                "An answer to that reply.",
                "2120607651264647225"
            )}</div></div></div>
            """,
            $"""<div><div role="link">{Post("thirdperson", "Third Person", "A separate reply.", "2120612584806302007")}</div></div>"""
        );

        var md = result.Content;
        Assert.Equal("@examplename", result.Author);
        Assert.Contains("> **Older Account @olderaccount** · 2023-08-07", md);
        Assert.True(
            md.IndexOf("A follow-up in the same thread.", StringComparison.Ordinal)
                < md.IndexOf("## Comments", StringComparison.Ordinal)
        );
        Assert.Contains(
            "> **Other Person @otherperson** · [2026-11-11](https://x.com/otherperson/status/2120605895327367229)",
            md
        );
        Assert.Contains(
            "> > **Example Name @examplename** · [2026-11-11](https://x.com/examplename/status/2120607651264647225)",
            md
        );
        Assert.Contains("> **Third Person @thirdperson**", md);

        // Engagement counts and the reply composer link stay out.
        Assert.DoesNotContain("in_reply_to", md);
        Assert.DoesNotContain("Nov 11", md);
    }

    [Fact]
    public async Task MentionsInTheTextAreNotReadAsTheAuthor()
    {
        var result = await ParseRedesignAsync(
            Post("examplename", "Example Name", "Durable formats.", "2120597035028255136"),
            Post(
                "otherperson",
                "Other Person",
                """<span>Thanks </span><span><a href="/examplename">@examplename</a></span>""",
                "2120605895327367229"
            )
        );

        Assert.Contains("**Other Person @otherperson**", result.Content);
        Assert.Contains("Thanks @examplename", result.Content);
    }
}
