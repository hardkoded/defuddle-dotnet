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

/// <summary>
/// Options for the HTML content extractor. Options that control the output format, logging, or network access are set by the tool.
/// Maps to <c>DefuddleOptions</c>.
/// </summary>
public sealed class DefuddleOptions
{
    /// <summary>CSS selector of the element that holds the main content. By default the extractor picks it.</summary>
    public string? ContentSelector { get; set; }

    /// <summary>
    /// Preferred language of the content (a BCP 47 tag such as <c>en</c>, <c>fr</c> or <c>ja</c>). Defuddle uses it to pick the
    /// language of site-specific extractors, which are not ported, so it has no effect on the extracted content yet.
    /// </summary>
    public string? Language { get; set; }

    /// <summary>
    /// Which replies to include in the extracted content. Defaults to <see cref="IncludeReplies.Extractors"/>. Replies come from
    /// site-specific extractors, which are not ported, so it has no effect on the extracted content yet.
    /// </summary>
    public IncludeReplies? IncludeReplies { get; set; }

    /// <summary>
    /// Standardize the extracted content: heading, link, list, table and attribute normalization before the markdown conversion.
    /// Defaults to <c>true</c>.
    /// </summary>
    public bool Standardize { get; set; } = true;

    /// <summary>Remove images from the result. Defaults to <c>false</c>.</summary>
    public bool RemoveImages { get; set; }

    /// <summary>Remove elements that are hidden from view. Defaults to <c>true</c>.</summary>
    public bool RemoveHiddenElements { get; set; } = true;

    /// <summary>Remove small images (icons, tracking pixels) and images without a usable source. Defaults to <c>true</c>.</summary>
    public bool RemoveSmallImages { get; set; } = true;

    /// <summary>Remove elements by content patterns (read time, boilerplate, article cards, metadata). Defaults to <c>true</c>.</summary>
    public bool RemoveContentPatterns { get; set; } = true;

    /// <summary>Remove non-content blocks by scoring (link density, text ratios, navigation indicators). Defaults to <c>true</c>.</summary>
    public bool RemoveLowScoring { get; set; } = true;

    /// <summary>Remove elements that match the exact clutter selectors (ads, social widgets, ...). Defaults to <c>true</c>.</summary>
    public bool RemoveExactSelectors { get; set; } = true;

    /// <summary>Remove elements whose class, id or test attributes contain a clutter pattern. Defaults to <c>true</c>.</summary>
    public bool RemovePartialSelectors { get; set; } = true;
}
