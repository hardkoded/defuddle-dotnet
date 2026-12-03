// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

namespace Defuddle.Tests.TemplateSanitization;

public sealed class DebugSelectorForANeutralizedRootTests
{
    private const string Para =
        "<p>Lorem ipsum dolor sit amet consectetur adipiscing elit sed do eiusmod tempor incididunt ut labore et dolore magna aliqua ut enim ad minim veniam quis nostrud exercitation ullamco laboris.</p>";

    [Fact]
    public async Task StillIdentifiesTheElementNamedByContentSelector()
    {
        var html =
            "<!DOCTYPE html><html><head><title>Debug root</title></head><body><template id=\"payload\"><p>x</p></template><article>"
            + Para
            + Para
            + "</article></body></html>";

        var result = await TestHelpers.DefuddleAsync(
            html,
            "https://example.com/debug-root",
            new DefuddleOptions { ContentSelector = "#payload", Debug = true }
        );

        Assert.Equal(string.Empty, result.Content);
        Assert.Contains("#payload", result.Debug?.ContentSelector);
    }
}
