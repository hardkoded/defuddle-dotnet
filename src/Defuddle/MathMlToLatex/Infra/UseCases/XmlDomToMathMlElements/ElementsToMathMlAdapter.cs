// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

using AngleSharp.Dom;

namespace Defuddle.MathMlToLatex;

/// <summary>
/// Builds <see cref="MathMlElement"/> trees from DOM elements. Maps to <c>ElementsToMathMLAdapter</c>; upstream reads an
/// xmldom tree, the port an AngleSharp one.
/// </summary>
internal sealed class ElementsToMathMlAdapter
{
    /// <summary>Converts each element. Built with an explicit stack, so deep markup cannot overflow the call stack.</summary>
    public List<MathMlElement> Convert(IEnumerable<IElement> els)
    {
        var result = new List<MathMlElement>();
        var stack = new Stack<(IElement El, List<MathMlElement> Target)>();
        foreach (var el in els.Reverse())
        {
            stack.Push((el, result));
        }

        while (stack.Count > 0)
        {
            var (el, target) = stack.Pop();
            var node = ConvertElement(el);
            target.Add(node);
            if (!HasElementChild(el))
            {
                continue;
            }

            foreach (var child in el.Children.Reverse())
            {
                stack.Push((child, node.Children));
            }
        }

        return result;
    }

    private static MathMlElement ConvertElement(IElement el) =>
        new(
            el.LocalName,
            HasElementChild(el) ? string.Empty : el.TextContent,
            attributes: ConvertElementAttributes(el)
        );

    // The first attribute of a name wins. A value equal to the name becomes empty.
    private static Dictionary<string, string> ConvertElementAttributes(IElement el)
    {
        var attributes = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var attribute in el.Attributes)
        {
            if (!attributes.ContainsKey(attribute.Name))
            {
                attributes[attribute.Name] =
                    attribute.Value == attribute.Name ? string.Empty : attribute.Value;
            }
        }

        return attributes;
    }

    // Any child that is not text (a comment too) leaves the element without a value.
    private static bool HasElementChild(IElement el) =>
        el.ChildNodes.Any(child => child.NodeType != NodeType.Text);
}
