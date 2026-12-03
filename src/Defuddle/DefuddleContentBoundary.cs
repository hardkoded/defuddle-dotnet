// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

using System.Text.RegularExpressions;
using AngleSharp.Dom;

namespace Defuddle;

/// <summary>Finds where the prose body of the content starts. Maps to <c>defuddle/src/content-boundary.ts</c>.</summary>
internal static class DefuddleContentBoundary
{
    private const int ProseMinWords = 7;

    private const string DialogSelector = "[role=\"dialog\"], [role=\"alertdialog\"]";

    private const string SkipAncestorSelector =
        "aside, nav, header, footer, form, " + DialogSelector;

    private static readonly Regex s_datePattern = DefuddleJsRegex.Create(
        @"(?:(?:Jan|Feb|Mar|Apr|May|Jun|Jul|Aug|Sep|Oct|Nov|Dec)[a-z]*\s+\d{1,2}|\d{1,2}(?:st|nd|rd|th)?\s+(?:Jan|Feb|Mar|Apr|May|Jun|Jul|Aug|Sep|Oct|Nov|Dec)[a-z]*|\d{4}[-/]\d{1,2}[-/]\d{1,2})",
        RegexOptions.IgnoreCase
    );

    private static readonly Regex s_bylinePattern = DefuddleJsRegex.Create(
        @"^by\s+\S",
        RegexOptions.IgnoreCase
    );

    private static readonly Regex s_sentencePunct = DefuddleJsRegex.Create(@"[.!?]");

    private static readonly Regex s_hiddenClass = DefuddleJsRegex.Create(
        @"\b(?:isHidden(?:-[A-Za-z0-9_]+)?|is-hidden)\b"
    );

    private static readonly HashSet<string> s_candidateTags =
    [
        "P",
        "DIV",
        "SECTION",
        "ARTICLE",
        "BLOCKQUOTE",
        "FONT",
    ];

    // Leaf-like candidates are preferred over container candidates so a top-level wrapper whose textContent
    // happens to qualify doesn't outvote the real paragraph.
    private static readonly HashSet<string> s_leafCandidateTags = ["P", "BLOCKQUOTE", "FONT"];

    /// <summary>
    /// Score-based candidate for "this element is the start of the prose body". Anchors on the title (h1/h2
    /// matching the normalized page title) if present, then walks forward in document order for the first
    /// prose-length block. Returns <c>null</c> when no candidate qualifies.
    /// </summary>
    public static IElement? FindContentStart(IElement mainContent, string title)
    {
        var titleEl = FindTitleElement(mainContent, title);

        // Single walk that records the first leaf-candidate hit and, separately, the first container-candidate
        // hit. Prefer the leaf: a top-level wrapper would otherwise outvote a real paragraph inside it.
        var descendants = mainContent.QuerySelectorAll("*").ToList();
        var startIndex = titleEl == null ? 0 : descendants.IndexOf(titleEl) + 1;

        IElement? leafHit = null;
        IElement? containerHit = null;
        for (var i = startIndex; i < descendants.Count; i++)
        {
            var el = descendants[i];
            if (IsProseBlock(el))
            {
                if (s_leafCandidateTags.Contains(el.TagName))
                {
                    leafHit = el;
                    break;
                }

                containerHit ??= el;
            }
        }

        if (leafHit != null)
        {
            return leafHit;
        }

        if (containerHit != null)
        {
            // Drill down through wrapper containers to find the most specific qualifying block. At each level,
            // if exactly one child qualifies, descend into it. Stop when multiple children qualify (the
            // content area has been reached) or none do.
            var result = containerHit;
            while (true)
            {
                IElement? qualifyingChild = null;
                var multiple = false;
                foreach (var child in result.Children)
                {
                    if (IsProseBlock(child))
                    {
                        if (qualifyingChild != null)
                        {
                            multiple = true;
                            break;
                        }

                        qualifyingChild = child;
                    }
                }

                if (qualifyingChild != null && !multiple)
                {
                    result = qualifyingChild;
                }
                else
                {
                    break;
                }
            }

            return result;
        }

        // If we anchored on the title and found nothing after it, retry from the top.
        if (titleEl != null)
        {
            return FindContentStart(mainContent, string.Empty);
        }

        return null;
    }

    /// <summary>True when <paramref name="el"/> is positioned strictly before <paramref name="boundary"/> in document order.</summary>
    public static bool IsAboveContentStart(IElement el, IElement? boundary)
    {
        if (boundary == null)
        {
            return false;
        }

        return IsNodeBefore(el, boundary);
    }

    /// <summary>Maps to <c>isNodeBefore</c> in <c>utils/dom.ts</c>.</summary>
    public static bool IsNodeBefore(INode node, INode other)
    {
        if (ReferenceEquals(node, other))
        {
            return false;
        }

        var left = Ancestors(node);
        var right = Ancestors(other);

        // Detached subtrees have no shared document order.
        if (!ReferenceEquals(left[left.Count - 1], right[right.Count - 1]))
        {
            return false;
        }

        while (
            left.Count > 0
            && right.Count > 0
            && ReferenceEquals(left[left.Count - 1], right[right.Count - 1])
        )
        {
            left.RemoveAt(left.Count - 1);
            right.RemoveAt(right.Count - 1);
        }

        if (left.Count == 0)
        {
            return true; // node is an ancestor of other
        }

        if (right.Count == 0)
        {
            return false;
        }

        // Walks the siblings once. Reading NextSibling in AngleSharp searches the parent's child list on every call, so
        // following it node by node is quadratic on a parent with many children.
        var leftChild = left[left.Count - 1];
        var rightChild = right[right.Count - 1];
        var seenLeft = false;
        foreach (var sibling in leftChild.Parent!.ChildNodes)
        {
            if (seenLeft)
            {
                if (ReferenceEquals(sibling, rightChild))
                {
                    return true;
                }
            }
            else if (ReferenceEquals(sibling, leftChild))
            {
                seenLeft = true;
            }
            else if (ReferenceEquals(sibling, rightChild))
            {
                return false;
            }
        }

        return false;
    }

    private static List<INode> Ancestors(INode current)
    {
        var path = new List<INode>();
        for (INode? n = current; n != null; n = n.Parent)
        {
            path.Add(n);
        }

        return path;
    }

    private static IElement? FindTitleElement(IElement mainContent, string title)
    {
        var normalizedTitle = DefuddleContentPatterns.NormalizeText(title);
        if (normalizedTitle.Length == 0)
        {
            return null;
        }

        foreach (var h in mainContent.QuerySelectorAll("h1, h2"))
        {
            if (
                DefuddleContentPatterns.NormalizeText(h.TextContent ?? string.Empty)
                == normalizedTitle
            )
            {
                return h;
            }
        }

        return null;
    }

    private static int LinkTextLength(IElement el)
    {
        var len = 0;
        foreach (var a in el.QuerySelectorAll("a"))
        {
            len += (a.TextContent ?? string.Empty).Length;
        }

        return len;
    }

    private static bool IsProseBlock(IElement el)
    {
        if (!s_candidateTags.Contains(el.TagName))
        {
            return false;
        }

        if (el.Closest(SkipAncestorSelector) != null)
        {
            return false;
        }

        var className = el.GetAttribute("class") ?? string.Empty;
        if (s_hiddenClass.IsMatch(className))
        {
            return false;
        }

        // A dialog inside the subtree pollutes the element's textContent with modal copy; a script/style
        // descendant pollutes it with source code.
        if (el.QuerySelector(DialogSelector) != null)
        {
            return false;
        }

        if (el.QuerySelector("script, style") != null)
        {
            return false;
        }

        var text = (el.TextContent ?? string.Empty).TrimJs();
        if (text.Length == 0)
        {
            return false;
        }

        var words = ContentScorer.CountWords(text);
        if (words < ProseMinWords)
        {
            return false;
        }

        if (!s_sentencePunct.IsMatch(text))
        {
            return false;
        }

        // "By Jane Smith, reporter": a short text starting with "By" is a byline. Real prose that happens to
        // start with "By" (e.g. "By the residue theorem...") tends to be longer.
        if (s_bylinePattern.IsMatch(text) && words < 15)
        {
            return false;
        }

        if (s_datePattern.IsMatch(text) && words < 20)
        {
            return false;
        }

        if (LinkTextLength(el) > text.Length * 0.7)
        {
            return false;
        }

        // A DIV whose text comes from spans/labels (cookie banners, button groups) can pass the word-count bar
        // without actually containing article prose.
        if (el.TagName == "DIV" && el.QuerySelector("p") == null)
        {
            return false;
        }

        return true;
    }
}
