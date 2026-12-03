// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Defuddle.Cli;

/// <summary>
/// Writes JSON values as JavaScript does. <see cref="JsonSerializer"/> escapes more characters than <c>JSON.stringify</c>
/// and keeps the original spelling of numbers.
/// </summary>
internal static class JsJson
{
    /// <summary>Maps to <c>JSON.stringify(value, null, 2)</c>.</summary>
    public static string Stringify(JsonNode? value)
    {
        var json = new StringBuilder();
        Write(json, value, 0);
        return json.ToString();
    }

    /// <summary>Maps to <c>value?.toString() || ''</c>.</summary>
    public static string ToJsString(JsonNode? value) =>
        value switch
        {
            null => string.Empty,
            JsonObject => "[object Object]",
            JsonArray array => string.Join(",", array.Select(ToJsString)),
            _ => value.GetValueKind() switch
            {
                JsonValueKind.String => value.GetValue<string>(),
                JsonValueKind.Number => Number(value),
                JsonValueKind.True => "true",
                JsonValueKind.False => "false",
                _ => string.Empty,
            },
        };

    private static void Write(StringBuilder json, JsonNode? value, int depth)
    {
        switch (value)
        {
            case null:
                json.Append("null");
                break;
            case JsonObject obj:
                WriteItems(
                    json,
                    '{',
                    '}',
                    obj.Count,
                    depth,
                    obj.Select(p => ((string?)p.Key, p.Value))
                );
                break;
            case JsonArray array:
                WriteItems(
                    json,
                    '[',
                    ']',
                    array.Count,
                    depth,
                    array.Select(item => ((string?)null, item))
                );
                break;
            default:
                if (value.GetValueKind() == JsonValueKind.String)
                {
                    WriteString(json, value.GetValue<string>());
                }
                else
                {
                    json.Append(
                        value.GetValueKind() == JsonValueKind.Null ? "null" : ToJsString(value)
                    );
                }

                break;
        }
    }

    private static void WriteItems(
        StringBuilder json,
        char open,
        char close,
        int count,
        int depth,
        IEnumerable<(string? Key, JsonNode? Value)> items
    )
    {
        json.Append(open);
        if (count > 0)
        {
            var separator = "\n";
            foreach (var (key, value) in items)
            {
                json.Append(separator).Append(' ', (depth + 1) * 2);
                separator = ",\n";
                if (key != null)
                {
                    WriteString(json, key);
                    json.Append(": ");
                }

                Write(json, value, depth + 1);
            }

            json.Append('\n').Append(' ', depth * 2);
        }

        json.Append(close);
    }

    private static void WriteString(StringBuilder json, string value)
    {
        json.Append('"');
        for (var i = 0; i < value.Length; i++)
        {
            var c = value[i];
            var escape = c switch
            {
                '"' => "\\\"",
                '\\' => "\\\\",
                '\b' => "\\b",
                '\f' => "\\f",
                '\n' => "\\n",
                '\r' => "\\r",
                '\t' => "\\t",
                _ => null,
            };
            if (escape != null)
            {
                json.Append(escape);
            }
            else if (
                char.IsHighSurrogate(c)
                && i + 1 < value.Length
                && char.IsLowSurrogate(value[i + 1])
            )
            {
                json.Append(c).Append(value[++i]);
            }
            else if (c < ' ' || char.IsSurrogate(c))
            {
                // Control characters and lone surrogates.
                json.Append('\\')
                    .Append('u')
                    .Append(((int)c).ToString("x4", CultureInfo.InvariantCulture));
            }
            else
            {
                json.Append(c);
            }
        }

        json.Append('"');
    }

    // JavaScript numbers are doubles, written in their shortest form.
    private static string Number(JsonNode value)
    {
        var number = double.Parse(value.ToJsonString(), CultureInfo.InvariantCulture);
        if (!double.IsFinite(number))
        {
            return "null";
        }

        if (number == 0)
        {
            return "0";
        }

        var magnitude = Math.Abs(number);
        var text = number.ToString("R", CultureInfo.InvariantCulture);
        if (magnitude is >= 1e-6 and < 1e21)
        {
            return text.Contains('E')
                ? number.ToString("0.#####################", CultureInfo.InvariantCulture)
                : text;
        }

        var exponent = text.IndexOf('E');
        return text[..exponent] + "e" + text[exponent + 1] + text[(exponent + 2)..].TrimStart('0');
    }
}
