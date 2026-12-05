// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

using System.Text.RegularExpressions;

namespace Defuddle.MathMlToLatex;

/// <summary>
/// Recovers from the malformed-attribute errors commonly produced by MS Word exports (for example
/// <c>&lt;mfenced open='{' close= &gt;</c>) by removing the value-less attribute from the markup. Maps to <c>ErrorHandler</c>.
/// </summary>
/// <remarks>
/// The port parses with the HTML parser, which accepts attributes without a value, so <see cref="XmlToMathMlAdapter"/>
/// does not call it. It is the same pure string helper as upstream's, kept for parity.
/// </remarks>
internal sealed class ErrorHandler
{
    private static readonly TimeSpan s_matchTimeout = TimeSpan.FromSeconds(2);

    private readonly List<string> _errors = [];

    /// <summary>
    /// Records a recoverable missing-attribute-value error and returns the markup without the offending attribute.
    /// Any other error leaves the markup unchanged. Maps to <c>fixError</c>.
    /// </summary>
    public string FixError(string xml, string errorMessage)
    {
        if (!IsMissingAttributeValueError(errorMessage))
        {
            return xml;
        }

        _errors.Add(errorMessage);
        return FixMissingAttribute(errorMessage, xml);
    }

    /// <summary>Whether an error was recorded since the last <see cref="CleanErrors"/>. Maps to <c>isThereAnyErrors</c>.</summary>
    public bool IsThereAnyErrors() => _errors.Count > 0;

    /// <summary>Forgets the recorded errors. Maps to <c>cleanErrors</c>.</summary>
    public void CleanErrors() => _errors.Clear();

    private static string FixMissingAttribute(string errorMessage, string xml)
    {
        var missingAttribute = AttributeNameFromError(errorMessage);
        if (missingAttribute is not null)
        {
            return MatchMissingValueForAttribute(missingAttribute).Replace(xml, string.Empty);
        }

        var generic = MathGenericMissingValue();
        while (generic.IsMatch(xml))
        {
            xml = generic.Replace(xml, "$1$3");
        }

        return xml;
    }

    // Only the "missed value" warning carries the offending attribute name.
    private static string? AttributeNameFromError(string errorMessage)
    {
        var match = Regex.Match(
            errorMessage,
            "attribute \"([^\"]+)\" missed value",
            RegexOptions.None,
            s_matchTimeout
        );
        return match.Success ? match.Groups[1].Value : null;
    }

    private static Regex MatchMissingValueForAttribute(string attribute)
    {
        var escaped = Regex.Escape(attribute);
        return new Regex(
            $"({escaped}=(?!(\"|')))|({escaped}(?!(\"|')))",
            RegexOptions.Multiline,
            s_matchTimeout
        );
    }

    private static Regex MathGenericMissingValue() =>
        new(@"(\<.* )(\w+=(?!\""|'))(.*\>)", RegexOptions.Multiline, s_matchTimeout);

    private static bool IsMissingAttributeValueError(string errorMessage) =>
        (errorMessage.Contains("attribute") && errorMessage.Contains("missed"))
        || errorMessage.Contains("attribute value missed")
        || errorMessage.Contains("AttValue: ' or \" expected");
}
