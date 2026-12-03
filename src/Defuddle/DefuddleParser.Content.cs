// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

using System.Globalization;
using System.Text;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using AngleSharp.Dom;

namespace Defuddle;

// Content selection of the parser.
public sealed partial class DefuddleParser
{
    private IElement? SelectMainContent(
        IDocument clone,
        DefuddleOptions options,
        IReadOnlyList<JsonNode?> schemaOrgData
    )
    {
        IElement? found = null;
        if (!string.IsNullOrEmpty(options.ContentSelector))
        {
            try
            {
                found = clone.QuerySelector(options.ContentSelector!);
            }
            catch (DomException exception)
            {
                var message =
                    "Invalid contentSelector \""
                    + options.ContentSelector
                    + "\": "
                    + exception.Message;
                Log(message);
                if (!_parseErrors.Contains(message))
                {
                    _parseErrors.Add(message);
                }
            }
        }

        found ??= FindMainContent(clone);

        // If the selected element is inside defuddle extractor output, expand to the whole container so post and comments stay
        // together.
        found = found?.Closest("[data-defuddle]") ?? found;

        // If we fell back to <body>, try using schema.org articleBody/text to find a more specific element within the DOM.
        if (found != null && found.LocalName == "body" && clone.Body != null)
        {
            var schemaText = GetSchemaText(ToJsonArray(schemaOrgData));
            if (schemaText.Length > 0)
            {
                var schemaContent = FindElementBySchemaText(clone.Body, schemaText);
                if (schemaContent != null)
                {
                    Log("Found content element via schema.org text");
                    found = schemaContent;
                }
            }
        }

        return found;
    }

    private static IElement? FindMainContent(IDocument document)
    {
        // Find all potential content containers
        var candidates = new List<(IElement Element, double Score, int SelectorIndex)>();
        var entryPoints = DefuddleConstants.EntryPointElements;
        for (var index = 0; index < entryPoints.Length; index++)
        {
            foreach (var element in document.QuerySelectorAll(entryPoints[index]))
            {
                // Base score from selector priority (earlier = higher), plus a score from the content
                var score = (entryPoints.Length - index) * 40d;
                score += ContentScorer.ScoreElement(element);
                candidates.Add((element, score, index));
            }
        }

        if (candidates.Count == 0)
        {
            // Fall back to scoring block elements
            return FindContentByScoring(document);
        }

        // Sort by score descending (stable, like Array.prototype.sort)
        candidates = candidates.OrderByDescending(candidate => candidate.Score).ToList();

        // If we only matched body, try table-based detection
        if (candidates.Count == 1 && candidates[0].Element.LocalName == "body")
        {
            var tableContent = FindTableBasedContent(document);
            if (tableContent != null)
            {
                return tableContent;
            }
        }

        // If the top candidate contains a child candidate that matched a higher-priority selector, prefer the most specific
        // child, if it has meaningful content. Skip this when the parent contains multiple children matching the same
        // selector, which indicates a listing page where the parent is the real content container.
        var top = candidates[0];
        var best = top;
        for (var i = 1; i < candidates.Count; i++)
        {
            var child = candidates[i];
            if (
                child.SelectorIndex < best.SelectorIndex
                && best.Element.Contains(child.Element)
                && ContentScorer.CountWords(child.Element.TextContent) > 50
            )
            {
                var siblingsAtIndex = candidates
                    .Where(c =>
                        c.SelectorIndex == child.SelectorIndex && top.Element.Contains(c.Element)
                    )
                    .Take(2)
                    .Count();
                if (siblingsAtIndex > 1)
                {
                    continue;
                }

                best = child;
            }
        }

        return best.Element;
    }

    private static IElement? FindTableBasedContent(IDocument document)
    {
        // First check if this looks like an old-style table-based layout
        var hasTableLayout = document
            .GetElementsByTagName("table")
            .Any(table =>
            {
                var tableClass = ContentScorer.GetClassName(table).ToLowerInvariant();
                return ParseLeadingInt(table.GetAttribute("width")) > 400
                    || GetInlinePixelWidth(table) > 400
                    || table.GetAttribute("align") == "center"
                    || tableClass.Contains("content")
                    || tableClass.Contains("article")
                    // Multi-column layout: a row with 2+ cells where at least one has an explicit width
                    || table
                        .GetElementsByTagName("tr")
                        .Any(row =>
                        {
                            var cells = row.Children.Where(c => c.TagName == "TD").ToList();
                            return cells.Count >= 2
                                && cells.Any(c => !string.IsNullOrEmpty(c.GetAttribute("width")));
                        });
            });

        if (!hasTableLayout)
        {
            return null;
        }

        var bestCell = ContentScorer.FindBestElement(document.GetElementsByTagName("td"));
        if (bestCell == null)
        {
            return null;
        }

        // If there's more text outside the best cell than inside it, tables are peripheral. Fall back to body.
        var bestCellWords = ContentScorer.CountWords(bestCell.TextContent);
        var bodyWords = ContentScorer.CountWords(
            (document.Body ?? document.DocumentElement)?.TextContent
        );
        return bestCellWords * 2 < bodyWords ? null : bestCell;
    }

    private static IElement? FindContentByScoring(IDocument document)
    {
        IElement? best = null;
        double bestScore = 0;
        foreach (var element in document.QuerySelectorAll(DefuddleConstants.BlockElementsSelector))
        {
            var score = ContentScorer.ScoreElement(element);
            if (score > bestScore)
            {
                best = element;
                bestScore = score;
            }
        }

        return best;
    }

    private static int ParseLeadingInt(string? value)
    {
        var digits = new string(
            (value ?? string.Empty).Trim().TakeWhile(c => c is >= '0' and <= '9').ToArray()
        );
        return int.TryParse(digits, NumberStyles.None, CultureInfo.InvariantCulture, out var result)
            ? result
            : 0;
    }

    private static readonly Regex s_pixelWidth = new(
        @"(?:^|;)\s*width\s*:\s*(\d+)\s*px",
        RegexOptions.IgnoreCase,
        TimeSpan.FromSeconds(2)
    );

    // Upstream reads the computed width. Without a layout engine only the inline style is available.
    private static int GetInlinePixelWidth(IElement element)
    {
        var match = s_pixelWidth.Match(element.GetAttribute("style") ?? string.Empty);
        return match.Success ? ParseLeadingInt(match.Groups[1].Value) : 0;
    }

    private static readonly Regex s_paragraphBreak = new(
        @"\n\s*\n",
        RegexOptions.None,
        TimeSpan.FromSeconds(2)
    );

    // Finds the smallest element whose text contains the start of the schema text and has at least 80% of its words.
    private IElement? FindElementBySchemaText(IElement root, string schemaText)
    {
        StepHook?.Invoke("findElementBySchemaText");
        var firstParagraph = s_paragraphBreak.Split(schemaText)[0].TrimJs();
        var searchPhrase = (
            firstParagraph.Length > 100 ? firstParagraph.Substring(0, 100) : firstParagraph
        ).TrimJs();
        if (searchPhrase.Length == 0)
        {
            return null;
        }

        var schemaWordCount = ContentScorer.CountWords(schemaText);
        IElement? bestMatch = null;
        var bestSize = int.MaxValue;
        foreach (var element in root.QuerySelectorAll("*"))
        {
            var text = element.TextContent;
            if (text.IndexOf(searchPhrase, StringComparison.Ordinal) < 0)
            {
                continue;
            }

            var words = ContentScorer.CountWords(text);
            if (words >= schemaWordCount * 0.8 && words < bestSize)
            {
                bestSize = words;
                bestMatch = element;
            }
        }

        return bestMatch;
    }

    internal string? FindLargestHiddenContentSelector()
    {
        if (_doc.Body == null)
        {
            return null;
        }

        // Search the DOM a contentSelector retry queries: shadow-root hoisting and streamed-content swaps move elements.
        var document = CloneDocument(_doc);
        FlattenShadowRoots(_doc, document);
        PrepareImages(document.Body);
        ResolveStreamedContent(document);
        if (document.Body == null)
        {
            return null;
        }

        IElement? best = null;
        var bestWords = 0;
        foreach (
            var element in document.Body.QuerySelectorAll(DefuddleConstants.HiddenExactSkipSelector)
        )
        {
            if (ContentScorer.GetClassName(element).Contains("math"))
            {
                continue;
            }

            var words = ContentScorer.CountWords(element.TextContent);
            if (words > bestWords)
            {
                best = element;
                bestWords = words;
            }
        }

        return best == null || bestWords < 30 ? null : GetElementSelector(best);
    }

    private static readonly char[] s_asciiWhitespace = ['\t', '\n', '\f', '\r', ' '];

    internal string GetElementSelector(IElement element)
    {
        var parts = new List<string>();
        var current = element;
        while (current != null && current != _doc.DocumentElement && current.LocalName != "html")
        {
            var selector = new StringBuilder(current.LocalName);
            var idSelector = string.IsNullOrEmpty(current.Id)
                ? null
                : DefuddleDom.ClassOrIdSelector("id", current.Id!);
            // Class tokens split on ASCII whitespace only, like DOMTokenList.
            var classNames =
                idSelector != null
                    ? []
                    : ContentScorer
                        .GetClassName(current)
                        .Split(s_asciiWhitespace, StringSplitOptions.RemoveEmptyEntries)
                        .Where(name => DefuddleDom.ClassOrIdSelector("class", name) != null)
                        .ToArray();
            selector.Append(
                idSelector
                    ?? string.Concat(
                        classNames.Select(name => DefuddleDom.ClassOrIdSelector("class", name))
                    )
            );
            if (idSelector == null && current.ParentElement != null)
            {
                var tagName = current.TagName;
                var sameTag = current
                    .ParentElement.Children.Where(c => c.TagName == tagName)
                    .ToList();
                if (sameTag.Count(c => classNames.All(c.ClassList.Contains)) > 1)
                {
                    selector
                        .Append(":nth-of-type(")
                        .Append(
                            (sameTag.IndexOf(current) + 1).ToString(CultureInfo.InvariantCulture)
                        )
                        .Append(')');
                }
            }

            parts.Insert(0, selector.ToString());
            current = current.ParentElement;
        }

        return string.Join(" > ", parts);
    }
}
