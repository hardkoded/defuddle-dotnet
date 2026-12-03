// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

using Defuddle;

internal static class ResponseDocs
{
    public static void MetaTags(string html)
    {
        #region meta-tags
        var result = DefuddleParser.ParseHtml(html);

        foreach (var tag in result.MetaTags ?? [])
        {
            Console.WriteLine($"{tag.Name ?? tag.Property}: {tag.Content}");
        }

        Console.WriteLine(result.SchemaOrgData?.ToJsonString());
        #endregion
    }

    public static async Task ExtractorResult(string html)
    {
        #region extractor-result
        var result = await DefuddleParser.ParseHtmlAsync(
            html,
            new DefuddleOptions { Url = "https://www.youtube.com/watch?v=dQw4w9WgXcQ" }
        );

        Console.WriteLine(result.ExtractorType);

        if (result.Variables?.TryGetValue("transcript", out var transcript) == true)
        {
            Console.WriteLine(transcript);
        }
        #endregion
    }

    public static void Profile(string html)
    {
        #region profile
        var result = DefuddleParser.ParseHtml(html, new DefuddleOptions { Profile = true });

        if (result.Profile is { } profile)
        {
            foreach (var step in profile)
            {
                Console.WriteLine($"{step.Key}: {step.Value} ms");
            }
        }
        #endregion
    }
}
