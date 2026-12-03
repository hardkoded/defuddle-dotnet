// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

using System.Text.Json.Nodes;

namespace Defuddle;

/// <summary>A <c>meta</c> tag of the page. Maps to <c>MetaTagItem</c>.</summary>
/// <param name="Name">The <c>name</c> attribute.</param>
/// <param name="Property">The <c>property</c> attribute.</param>
/// <param name="Content">The <c>content</c> attribute.</param>
public sealed record MetaTagItem(string? Name, string? Property, string? Content);

/// <summary>One element the pipeline removed. Maps to <c>DebugRemoval</c>.</summary>
public sealed class DebugRemoval
{
    /// <summary>The pipeline step that removed the element.</summary>
    public string Step { get; set; } = string.Empty;

    /// <summary>The selector that matched, if the element was removed by a selector.</summary>
    public string? Selector { get; set; }

    /// <summary>Why the element was removed.</summary>
    public string? Reason { get; set; }

    /// <summary>The start of the text of the element (at most 200 characters).</summary>
    public string Text { get; set; } = string.Empty;
}

/// <summary>Debug information of a parse. Maps to <c>DebugInfo</c>.</summary>
public sealed class DebugInfo
{
    /// <summary>CSS selector of the element chosen as the main content.</summary>
    public string ContentSelector { get; set; } = string.Empty;

    /// <summary>The elements the pipeline removed.</summary>
    public IReadOnlyList<DebugRemoval> Removals { get; set; } = [];

    /// <summary>Errors that were caught during the parse.</summary>
    public IReadOnlyList<string>? Errors { get; set; }
}

/// <summary>The result of a parse. Maps to <c>DefuddleResponse</c>.</summary>
public sealed class DefuddleResponse
{
    /// <summary>Title of the page.</summary>
    public string Title { get; set; } = string.Empty;

    /// <summary>Description or summary of the page.</summary>
    public string Description { get; set; } = string.Empty;

    /// <summary>Domain name of the page.</summary>
    public string Domain { get; set; } = string.Empty;

    /// <summary>URL of the favicon.</summary>
    public string Favicon { get; set; } = string.Empty;

    /// <summary>URL of the main image.</summary>
    public string Image { get; set; } = string.Empty;

    /// <summary>Language of the page (BCP 47).</summary>
    public string Language { get; set; } = string.Empty;

    /// <summary>Time the parse took, in milliseconds.</summary>
    public long ParseTime { get; set; }

    /// <summary>Publication date of the page.</summary>
    public string Published { get; set; } = string.Empty;

    /// <summary>Author of the page.</summary>
    public string Author { get; set; } = string.Empty;

    /// <summary>Name of the site.</summary>
    public string Site { get; set; } = string.Empty;

    /// <summary>The schema.org JSON-LD data of the page.</summary>
    public JsonNode? SchemaOrgData { get; set; }

    /// <summary>Number of words in the extracted content.</summary>
    public int WordCount { get; set; }

    /// <summary>The cleaned HTML of the main content, or Markdown when <see cref="DefuddleOptions.Markdown"/> is set.</summary>
    public string Content { get; set; } = string.Empty;

    /// <summary>The content as Markdown, when <see cref="DefuddleOptions.SeparateMarkdown"/> is set.</summary>
    public string? ContentMarkdown { get; set; }

    /// <summary>Name of the site extractor that produced the content.</summary>
    public string? ExtractorType { get; set; }

    /// <summary>The <c>meta</c> tags of the page.</summary>
    public IReadOnlyList<MetaTagItem>? MetaTags { get; set; }

    /// <summary>Debug information, when <see cref="DefuddleOptions.Debug"/> is set.</summary>
    public DebugInfo? Debug { get; set; }

    /// <summary>Time of each pipeline step in milliseconds, when <see cref="DefuddleOptions.Profile"/> is set.</summary>
    public IReadOnlyDictionary<string, double>? Profile { get; set; }

    /// <summary>Custom variables of the site extractor.</summary>
    public IReadOnlyDictionary<string, string>? Variables { get; set; }
}
