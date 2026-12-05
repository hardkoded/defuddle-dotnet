// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

namespace Defuddle.MathMlToLatex;

/// <summary>
/// Converts a MathML <c>&lt;mfenced&gt;</c> element into LaTeX delimited content.
/// </summary>
/// <remarks>
/// Children are converted and either wrapped as a matrix (when a descendant <c>&lt;mtable&gt;</c> is present, picking
/// the environment from the open/close fences) or joined with the <c>separators</c>/<c>open</c>/<c>close</c> attributes
/// as a delimited vector. For example <c>&lt;mfenced open="(" close=")"&gt;&lt;mi&gt;a&lt;/mi&gt;&lt;mi&gt;b&lt;/mi&gt;&lt;/mfenced&gt;</c>
/// becomes <c>\left(a,b\right)</c>. Maps to <c>MFenced</c> in <c>mfenced/mfenced.ts</c>.
/// </remarks>
internal sealed class MFenced : IToLatexConverter
{
    private readonly MathMlElement _mathmlElement;
    private readonly string _open;
    private readonly string _close;

    /// <summary>Creates a converter for <paramref name="mathmlElement"/>.</summary>
    public MFenced(MathMlElement mathmlElement)
    {
        _mathmlElement = mathmlElement;
        _open = _mathmlElement.Attributes.TryGetValue("open", out var open) ? open : string.Empty;
        _close = _mathmlElement.Attributes.TryGetValue("close", out var close)
            ? close
            : string.Empty;
    }

    /// <summary>Returns the LaTeX representation of this element.</summary>
    public string Convert()
    {
        var latexChildren = _mathmlElement
            .Children.Select(child => MathMlElementToLatexConverter.For(child))
            .Select(converter => converter.Convert())
            .ToList();

        if (IsThereRelativeOfName(_mathmlElement.Children, "mtable"))
        {
            return new Matrix(_open, _close).Apply(latexChildren);
        }

        var hasSeparatorsAttribute = _mathmlElement.Attributes.TryGetValue(
            "separators",
            out var separatorsAttr
        );
        var separatorsArray = hasSeparatorsAttribute ? CodePoints(separatorsAttr!) : [];

        // Use comma default only if no separators **attribute** was provided
        var defaultSeparator = !hasSeparatorsAttribute ? "," : string.Empty;
        return new Vector(_open, _close, separatorsArray, defaultSeparator).Apply(latexChildren);
    }

    // Maps to Array.from(string), which splits a string by code point.
    private static List<string> CodePoints(string value)
    {
        var codePoints = new List<string>();
        for (var i = 0; i < value.Length; i++)
        {
            var length = char.IsSurrogatePair(value, i) ? 2 : 1;
            codePoints.Add(value.Substring(i, length));
            i += length - 1;
        }

        return codePoints;
    }

    /// <summary>Depth-first searches the subtree for any descendant element with the given name.</summary>
    private static bool IsThereRelativeOfName(
        IEnumerable<MathMlElement> mathmlElements,
        string elementName
    )
    {
        // Iterative depth-first search so a deeply nested subtree cannot overflow
        // the call stack.
        var stack = new Stack<MathMlElement>(mathmlElements);

        while (stack.Count > 0)
        {
            var element = stack.Pop();
            if (element.Name == elementName)
            {
                return true;
            }

            foreach (var child in element.Children)
            {
                stack.Push(child);
            }
        }

        return false;
    }
}
