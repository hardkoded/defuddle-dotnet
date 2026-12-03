// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using AngleSharp.Dom;

namespace Defuddle;

/// <summary>
/// Extracts BBCode announcements stored in a <c>data-partnereventstore</c> attribute (Steam). Maps to <c>BbcodeDataExtractor</c> in
/// <c>defuddle/src/extractors/bbcode-data.ts</c>.
/// </summary>
internal sealed class BbcodeDataExtractor(
    IDocument document,
    string url,
    IReadOnlyList<JsonNode?>? schemaOrgData,
    ExtractorOptions? options
) : BaseExtractor(document, url, schemaOrgData, options)
{
    private bool _eventDataRead;
    private JsonObject? _eventData;

    public override bool CanExtract() => GetString(GetBody(GetEventData())?["body"]).Length > 0;

    public override ExtractorResult Extract()
    {
        var eventData = GetEventData();
        var body = GetBody(eventData)!;
        var contentHtml = DefuddleBbcode.BbcodeToHtml(GetString(body["body"]));
        var headline = GetString(body["headline"]);
        var title = headline.Length > 0 ? headline : GetString(eventData?["event_name"]);
        var published = "";
        if (TryGetPostTime(body["posttime"], out var seconds) && seconds != 0)
        {
            published = DateTimeOffset
                .FromUnixTimeMilliseconds((long)(seconds * 1000))
                .UtcDateTime.ToString("yyyy-MM-dd'T'HH:mm:ss.fff'Z'", CultureInfo.InvariantCulture);
        }

        return new ExtractorResult
        {
            Content = contentHtml,
            ContentHtml = contentHtml,
            ExtractedContent = [],
            Variables = new Dictionary<string, string>
            {
                ["title"] = title,
                ["author"] = GetGroupName(),
                ["published"] = published,
            },
        };
    }

    // posttime * 1000 converts a numeric string too.
    private static bool TryGetPostTime(JsonNode? node, out double seconds)
    {
        seconds = 0;
        return node is JsonValue value
            && (
                value.TryGetValue(out seconds)
                || double.TryParse(
                    GetString(value),
                    NumberStyles.Float,
                    CultureInfo.InvariantCulture,
                    out seconds
                )
            );
    }

    private static JsonObject? GetBody(JsonObject? eventData) =>
        eventData?["announcement_body"] as JsonObject;

    private static string GetString(JsonNode? node) =>
        node is JsonValue value && value.TryGetValue<string>(out var text) ? text : "";

    private JsonObject? GetEventData()
    {
        if (!_eventDataRead)
        {
            _eventData = ParseConfigAttr("data-partnereventstore");
            _eventDataRead = true;
        }

        return _eventData;
    }

    private string GetGroupName() =>
        GetString(ParseConfigAttr("data-groupvanityinfo")?["group_name"]);

    private JsonObject? ParseConfigAttr(string attr)
    {
        var raw = Document.QuerySelector("#application_config")?.GetAttribute(attr);
        if (string.IsNullOrEmpty(raw))
        {
            return null;
        }

        try
        {
            var parsed = JsonNode.Parse(raw!);
            return (parsed is JsonArray array ? (array.Count > 0 ? array[0] : null) : parsed)
                as JsonObject;
        }
        catch (JsonException)
        {
            return null;
        }
    }
}
