// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

namespace Defuddle;

/// <summary>
/// Which replies the extractor includes. Maps to the <c>includeReplies</c> option of defuddle (<c>boolean | 'extractors'</c>).
/// </summary>
public enum IncludeReplies
{
    /// <summary>Include replies from site-specific extractors (such as Reddit, GitHub, Hacker News). This is the default.</summary>
    Extractors,

    /// <summary>Include all replies, including page comment sections. Maps to <c>true</c>.</summary>
    All,

    /// <summary>Exclude all replies. Maps to <c>false</c>.</summary>
    None,
}

/// <summary>Options of <see cref="DefuddleParser"/>. Maps to <c>DefuddleOptions</c>.</summary>
public sealed class DefuddleOptions
{
    /// <summary>Return debug information in the response and skip some cleanup that would hide the page structure. Defaults to <c>false</c>.</summary>
    public bool Debug { get; set; }

    /// <summary>URL of the page being parsed. Defaults to the URL of the document.</summary>
    public string? Url { get; set; }

    /// <summary>Convert <see cref="DefuddleResponse.Content"/> to Markdown. Defaults to <c>false</c>.</summary>
    public bool Markdown { get; set; }

    /// <summary>Include Markdown in <see cref="DefuddleResponse.ContentMarkdown"/>. Defaults to <c>false</c>.</summary>
    public bool SeparateMarkdown { get; set; }

    /// <summary>Remove elements that match the exact clutter selectors (ads, social widgets, ...). Defaults to <c>true</c>.</summary>
    public bool RemoveExactSelectors { get; set; } = true;

    /// <summary>Remove elements whose class, id or test attributes contain a clutter pattern. Defaults to <c>true</c>.</summary>
    public bool RemovePartialSelectors { get; set; } = true;

    /// <summary>Remove images from the result. Defaults to <c>false</c>.</summary>
    public bool RemoveImages { get; set; }

    /// <summary>
    /// Allow async extractors to fetch content from third-party APIs when no content can be extracted from the local HTML.
    /// Only the asynchronous methods fetch. Defaults to <c>true</c>.
    /// </summary>
    public bool UseAsync { get; set; } = true;

    /// <summary>Remove elements that are hidden from view. Defaults to <c>true</c>.</summary>
    public bool RemoveHiddenElements { get; set; } = true;

    /// <summary>Remove non-content blocks by scoring (link density, text ratios, navigation indicators). Defaults to <c>true</c>.</summary>
    public bool RemoveLowScoring { get; set; } = true;

    /// <summary>Remove small images (icons, tracking pixels) and images without a usable source. Defaults to <c>true</c>.</summary>
    public bool RemoveSmallImages { get; set; } = true;

    /// <summary>Standardize the extracted content (footnotes, headings, code blocks, etc.). Defaults to <c>true</c>.</summary>
    public bool Standardize { get; set; } = true;

    /// <summary>Remove elements by content patterns (read time, boilerplate, article cards). Defaults to <c>true</c>.</summary>
    public bool RemoveContentPatterns { get; set; } = true;

    /// <summary>CSS selector of the element that holds the main content, bypassing the auto-detection.</summary>
    public string? ContentSelector { get; set; }

    /// <summary>
    /// Preferred language of the content (a BCP 47 tag such as <c>en</c>, <c>fr</c> or <c>ja</c>). Sent as the
    /// <c>Accept-Language</c> header and used to select transcript tracks in extractors such as YouTube.
    /// </summary>
    public string? Language { get; set; }

    /// <summary>Which replies to include in the extracted content. Defaults to <see cref="IncludeReplies.Extractors"/>.</summary>
    public IncludeReplies IncludeReplies { get; set; } = IncludeReplies.Extractors;

    /// <summary>Collect per-step timings in <see cref="DefuddleResponse.Profile"/>. Defaults to <c>false</c>.</summary>
    public bool Profile { get; set; }

    /// <summary>
    /// The client used for every request extractors make (for example YouTube transcripts or Reddit comments). Stands for the
    /// <c>fetch</c> option. A shared client is used by default.
    /// </summary>
    public System.Net.Http.HttpClient? HttpClient { get; set; }

    internal DefuddleOptions Copy() => (DefuddleOptions)MemberwiseClone();
}
