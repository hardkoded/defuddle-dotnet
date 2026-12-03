// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

namespace Defuddle.Cli.Tests.Fetch;

public sealed class CleanMarkdownContentTests
{
    [Fact]
    public void CollapsesBlankLinesOutsideCodeFencesOnly() =>
        Assert.Equal(
            "Intro\n\n```\na\n\n\n\nb\n```",
            DefuddleFetch.CleanMarkdownContent("Intro\n\n\n\n```\na\n\n\n\nb\n```")
        );
}
