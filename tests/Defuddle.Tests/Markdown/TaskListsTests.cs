// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

namespace Defuddle.Tests.Markdown;

/// <summary>Port of <c>describe('task lists')</c> in <c>tests/markdown.test.ts</c>.</summary>
public sealed class TaskListsTests
{
    [Fact]
    public async Task KeepsCheckboxesAfterTheAttributeStrip()
    {
        var result = await MarkdownTestHelpers.ParseAsync(
            """
            <html><head><title>Release checklist</title></head><body><article>
                        <h1>Release checklist</h1>
                        <p>Before we ship the next version of the app, we go through every step below and tick them off one at a time so nothing gets missed.</p>
                        <ul class="contains-task-list">
                            <li class="task-list-item"><input type="checkbox" class="task-list-item-checkbox" checked disabled> Bump the version in the manifest and the package file, then tag the commit</li>
                            <li class="task-list-item"><input type="checkbox" class="task-list-item-checkbox" disabled> Write the changelog entries for every fix that went in since the last release</li>
                        </ul>
                        <p>After the checklist is done, the release goes out to the store and we watch the crash reports for a day before announcing it anywhere.</p>
                    </article></body></html>
            """,
            "https://example.com"
        );
        Assert.Contains("- [x] Bump the version", result.ContentMarkdown);
        Assert.Contains("- [ ] Write the changelog", result.ContentMarkdown);
    }

    [Fact]
    public void ConvertsTaskListMarkupDirectly()
    {
        var markdown = MarkdownConverter.CreateMarkdownContent(
            "<ul><li class=\"task-list-item\"><input type=\"checkbox\" checked> Ship it</li><li><input type=\"checkbox\"> Announce it</li></ul>",
            "https://example.com"
        );
        Assert.Equal("- [x] Ship it\n- [ ] Announce it", markdown);
    }

    [Fact]
    public void FindsTheCheckboxInALooseItemParagraph()
    {
        var markdown = MarkdownConverter.CreateMarkdownContent(
            "<ul><li><p><input type=\"checkbox\" checked> Ship it</p></li></ul>",
            "https://example.com"
        );
        Assert.Equal("- [x] Ship it", markdown);
    }

    [Fact]
    public void LeavesACheckboxLaterInTheItemAlone()
    {
        var markdown = MarkdownConverter.CreateMarkdownContent(
            "<ul><li>Remember me <input type=\"checkbox\"></li></ul>",
            "https://example.com"
        );
        Assert.DoesNotContain("[ ]", markdown);
    }
}
