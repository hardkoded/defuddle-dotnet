// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

using System.Globalization;
using System.Text.RegularExpressions;

namespace Defuddle;

/// <summary>A transcript segment with its timestamp and speaker info. Maps to <c>TranscriptSegment</c> in <c>defuddle/src/utils/transcript.ts</c>.</summary>
internal sealed class TranscriptSegment
{
    public double Start { get; set; }

    public string Text { get; set; } = string.Empty;

    /// <summary>True when this segment starts a new speaker turn.</summary>
    public bool SpeakerChange { get; set; }

    /// <summary>Speaker index, or null when the transcript has no speakers.</summary>
    public int? Speaker { get; set; }
}

/// <summary>A chapter heading with its start time. Maps to <c>TranscriptChapter</c>.</summary>
internal sealed class TranscriptChapter
{
    public string Title { get; init; } = string.Empty;

    public double Start { get; init; }
}

/// <summary>The built transcript markup and text. Stands for the <c>{ html, text }</c> result of <c>buildTranscript</c>.</summary>
internal sealed class BuiltTranscript
{
    public string Html { get; init; } = string.Empty;

    public string Text { get; init; } = string.Empty;
}

/// <summary>
/// Standardized transcript HTML and text construction, used by YouTube and Bilibili to produce consistent transcript markup.
/// Maps to <c>defuddle/src/utils/transcript.ts</c>.
/// </summary>
internal static class DefuddleTranscript
{
    /// <summary>Sites whose name is the wrapper class of a transcript. Maps to <c>TRANSCRIPT_SITES</c>.</summary>
    public static readonly string[] TranscriptSites = ["bilibili", "youtube"];

    private static readonly Regex s_transcriptClassToken = new(
        @"^(?:transcript|transcript-segment|timestamp|speaker-\d+)\z",
        RegexOptions.None,
        TimeSpan.FromSeconds(2)
    );

    /// <summary>Whether a class token is part of the markup <see cref="BuildTranscript"/> emits. Maps to <c>isTranscriptClass</c>.</summary>
    public static bool IsTranscriptClass(string token) =>
        Array.IndexOf(TranscriptSites, token) >= 0 || s_transcriptClassToken.IsMatch(token);

    /// <summary>Formats seconds as a human-readable timestamp (M:SS or H:MM:SS). Maps to <c>formatTimestamp</c>.</summary>
    public static string FormatTimestamp(double seconds)
    {
        var h = (long)Math.Floor(seconds / 3600);
        var m = (long)Math.Floor(seconds % 3600 / 60);
        var s = (long)Math.Floor(seconds % 60);
        return h > 0
            ? FormattableString.Invariant($"{h}:{m:D2}:{s:D2}")
            : FormattableString.Invariant($"{m}:{s:D2}");
    }

    /// <summary>Builds transcript HTML and text from segments and optional chapters. Maps to <c>buildTranscript</c>.</summary>
    /// <param name="site">Site identifier for the wrapper class (for example <c>youtube</c>).</param>
    /// <param name="segments">Grouped transcript segments with timestamps and speaker info.</param>
    /// <param name="chapters">Optional chapter headings with start times.</param>
    public static BuiltTranscript BuildTranscript(
        string site,
        IReadOnlyList<TranscriptSegment> segments,
        IReadOnlyList<TranscriptChapter>? chapters = null
    )
    {
        var sortedChapters = (chapters ?? []).OrderBy(c => c.Start).ToList();
        var chapterIdx = 0;
        var htmlParts = new List<string>();
        var textParts = new List<string>();

        foreach (var segment in segments)
        {
            // Insert chapter headings before this segment.
            while (
                chapterIdx < sortedChapters.Count
                && sortedChapters[chapterIdx].Start <= segment.Start
            )
            {
                var title = sortedChapters[chapterIdx].Title;
                htmlParts.Add($"<h3>{DefuddleDom.EscapeHtml(title)}</h3>");
                if (textParts.Count > 0)
                {
                    textParts.Add(string.Empty);
                }

                textParts.Add($"### {title}");
                textParts.Add(string.Empty);
                chapterIdx++;
            }

            var timestamp = FormatTimestamp(segment.Start);
            var speakerClass = segment.Speaker is { } speaker
                ? $" speaker-{speaker}"
                : string.Empty;
            var start = segment.Start.ToString("R", CultureInfo.InvariantCulture);
            var tsHtml =
                $"<strong><span class=\"timestamp\" data-timestamp=\"{start}\">{timestamp}</span></strong>";
            htmlParts.Add(
                $"<p class=\"transcript-segment{speakerClass}\">{tsHtml} · {DefuddleDom.EscapeHtml(segment.Text)}</p>"
            );

            if (segment.SpeakerChange && textParts.Count > 0)
            {
                textParts.Add(string.Empty);
            }

            textParts.Add($"**{timestamp}** · {segment.Text}");
        }

        return new BuiltTranscript
        {
            Html =
                $"<div class=\"{site} transcript\">\n<h2>Transcript</h2>\n{string.Join("\n", htmlParts)}\n</div>",
            Text = string.Join("\n", textParts),
        };
    }
}
