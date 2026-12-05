// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

using AngleSharp.Html.Parser;

namespace Defuddle.MathMlToLatex;

/// <summary>
/// Parses a string into <see cref="MathMlElement"/> trees. Maps to <c>XmlToMathMLAdapter</c>.
/// </summary>
/// <remarks>
/// The package parses its input as XML and repairs attributes without a value. The port reads it with the HTML parser, as
/// the MathML it receives is serialized by an HTML DOM, and that parser accepts those attributes. So the port does not
/// call <see cref="ErrorHandler"/>, which it keeps for parity.
/// </remarks>
internal sealed class XmlToMathMlAdapter(ElementsToMathMlAdapter elementsConvertor)
{
    /// <summary>Returns one tree per <c>math</c> element of the markup.</summary>
    public List<MathMlElement> Convert(string xml)
    {
        xml = RemoveMsWordPrefixes(RemoveLineBreaks(xml));
        var document = new HtmlParser().ParseDocument("<body>" + xml + "</body>");
        return elementsConvertor.Convert(
            document.QuerySelectorAll("*").Where(element => element.LocalName == "math")
        );
    }

    private static string RemoveLineBreaks(string xml) =>
        xml.Replace("\r\n", string.Empty).Replace("\n", string.Empty).Replace("\r", string.Empty);

    private static string RemoveMsWordPrefixes(string xml) => xml.Replace("mml:", string.Empty);
}
