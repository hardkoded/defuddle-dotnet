// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

using System.Text;
using System.Text.RegularExpressions;
using AngleSharp.Dom;
using AngleSharp.Html.Dom;

namespace Defuddle;

// DOM preparation and URL resolution of the parser.
public sealed partial class DefuddleParser
{
    private static IDocument CloneDocument(IDocument document) => (IDocument)document.Clone(true);

    private bool IsTooDeep() =>
        _doc.DocumentElement != null && IsDeeperThan(_doc.DocumentElement, MaxDomDepth);

    // Found without recursion so a hostile document cannot overflow the stack.
    private static bool IsDeeperThan(IElement root, int limit)
    {
        var stack = new Stack<(IElement Element, int Depth)>();
        stack.Push((root, 1));
        while (stack.Count > 0)
        {
            var (element, depth) = stack.Pop();
            if (depth > limit)
            {
                return true;
            }

            for (
                var child = element.FirstElementChild;
                child != null;
                child = child.NextElementSibling
            )
            {
                stack.Push((child, depth + 1));
            }
        }

        return false;
    }

    // The text of a tree that is too deep to process, collected without recursion.
    private static string GetPlainText(IElement root)
    {
        var text = new StringBuilder();
        var stack = new Stack<INode>();
        stack.Push(root);
        while (stack.Count > 0)
        {
            var node = stack.Pop();
            if (node.NodeType == NodeType.Text)
            {
                text.Append(node.TextContent);
                continue;
            }

            if (node is IElement { LocalName: "script" or "style" or "noscript" or "template" })
            {
                continue;
            }

            for (var child = node.LastChild; child != null; child = child.PreviousSibling)
            {
                stack.Push(child);
            }
        }

        return text.ToString().TrimJs();
    }

    private static void RemoveImages(IElement root)
    {
        foreach (var image in root.QuerySelectorAll("img").ToList())
        {
            image.Remove();
        }
    }

    // Moves footnote sections that live outside the main content element into it.
    private static void AdoptExternalFootnotes(IElement mainContent, IDocument document)
    {
        var body = document.Body;
        if (body == null || mainContent == body)
        {
            return;
        }

        foreach (var element in body.QuerySelectorAll("div, section, aside").ToList())
        {
            if (
                ContentScorer
                    .GetClassName(element)
                    .IndexOf("footnote", StringComparison.OrdinalIgnoreCase) < 0
                && (element.Id ?? string.Empty).IndexOf(
                    "footnote",
                    StringComparison.OrdinalIgnoreCase
                ) < 0
            )
            {
                continue;
            }

            if (mainContent.Contains(element) || element.Contains(mainContent))
            {
                continue;
            }

            var heading = element.QuerySelector("h1, h2, h3, h4, h5, h6");
            if (
                heading != null
                && DefuddleFootnotes.FootnoteSectionRe.IsMatch(heading.TextContent.TrimJs())
            )
            {
                mainContent.AppendChild(element);
            }
        }
    }

    // Hoists server-parsed declarative shadow roots into the light DOM.
    private static void FlattenDeclarativeShadowRoots(IDocument clone)
    {
        if (clone.Body == null)
        {
            return;
        }

        // Hoisting can expose nested templates; bound the traversal depth.
        for (var depth = 0; depth < 10; depth++)
        {
            var templates = clone
                .Body.QuerySelectorAll("template[shadowrootmode], template[shadowroot]")
                .Where(template =>
                {
                    // Prefer the standard attribute when both forms are present.
                    var mode = (
                        template.GetAttribute("shadowrootmode")
                        ?? template.GetAttribute("shadowroot")
                        ?? string.Empty
                    ).ToLowerInvariant();
                    return mode is "open" or "closed";
                })
                .ToList();
            if (templates.Count == 0)
            {
                return;
            }

            foreach (var template in templates)
            {
                var host = template.Parent;
                if (host == null)
                {
                    continue;
                }

                var content = (template as IHtmlTemplateElement)?.Content;
                INode source = content?.FirstChild != null ? content : template;
                while (source.FirstChild != null)
                {
                    host.InsertBefore(source.FirstChild, template);
                }

                template.Remove();
            }
        }
    }

    // Flattens shadow DOM content into the clone. Walks both trees in parallel so positional correspondence is exact.
    private static void FlattenShadowRoots(IDocument original, IDocument clone)
    {
        if (original.Body == null || clone.Body == null)
        {
            return;
        }

        // Capture references before hoisting shifts positional indices.
        var originalElements = original.Body.QuerySelectorAll("*").ToList();
        var cloneElements = clone.Body.QuerySelectorAll("*").ToList();

        // Server DOMs leave declarative roots as inert templates; browsers do not.
        FlattenDeclarativeShadowRoots(clone);

        var firstShadow = originalElements.FirstOrDefault(el => el.ShadowRoot != null);
        var canReadShadow = firstShadow?.ShadowRoot?.ChildNodes.Length > 0;
        var replacements = new List<(IElement Element, string Html)>();
        for (var i = 0; i < originalElements.Count && i < cloneElements.Count; i++)
        {
            var html = canReadShadow
                ? originalElements[i].ShadowRoot?.InnerHtml
                // A browser can stamp the shadow content on the host with this attribute.
                : originalElements[i].GetAttribute("data-defuddle-shadow");
            if (string.IsNullOrEmpty(html))
            {
                continue;
            }

            cloneElements[i].RemoveAttribute("data-defuddle-shadow");
            replacements.Add((cloneElements[i], html!));
        }

        if (canReadShadow)
        {
            replacements.Reverse();
        }

        // Upstream only looks at the stamped attributes of a page that has a shadow root.
        if (firstShadow == null)
        {
            return;
        }

        foreach (var (element, html) in replacements)
        {
            ReplaceShadowHost(element, html, clone);
        }
    }

    private static void ReplaceShadowHost(IElement element, string shadowHtml, IDocument document)
    {
        var fragment = DefuddleDom.ParseHtml(document, shadowHtml);
        if (element.TagName.Contains('-'))
        {
            // Custom element: replace with a div, so it does not initialize again when inserted into a live DOM.
            var div = document.CreateElement("div");
            div.AppendChild(fragment);
            element.Parent?.ReplaceChild(div, element);
        }
        else
        {
            element.TextContent = string.Empty;
            element.AppendChild(fragment);
        }
    }

    private static readonly Regex s_streamingSwap = new(
        @"\$RC\(""(B:[0-9]+)"",""(S:[0-9]+)""\)",
        RegexOptions.None,
        TimeSpan.FromSeconds(5)
    );

    // React streaming SSR places content in hidden divs and template placeholders with $RC scripts to swap them. Scripts do not
    // run, so the swap is made here.
    private void ResolveStreamedContent(IDocument document)
    {
        var swaps = new List<(string TemplateId, string ContentId)>();
        foreach (var script in document.QuerySelectorAll("script"))
        {
            var text = script.TextContent;
            if (text.IndexOf("$RC(", StringComparison.Ordinal) < 0)
            {
                continue;
            }

            foreach (Match match in s_streamingSwap.Matches(text))
            {
                swaps.Add((match.Groups[1].Value, match.Groups[2].Value));
            }
        }

        var count = 0;
        foreach (var (templateId, contentId) in swaps)
        {
            var template = document.GetElementById(templateId);
            var content = document.GetElementById(contentId);
            var parent = template?.Parent;
            if (template == null || content == null || parent == null)
            {
                continue;
            }

            // Remove the fallback content after the template up to the <!--/$--> comment marker
            var next = template.NextSibling;
            var foundMarker = false;
            while (next != null)
            {
                var following = next.NextSibling;
                var isMarker = next is IComment { Data: "/$" };
                next.Parent?.RemoveChild(next);
                if (isMarker)
                {
                    foundMarker = true;
                    break;
                }

                next = following;
            }

            // Skip the swap if the marker wasn't found: malformed streaming output
            if (!foundMarker)
            {
                continue;
            }

            while (content.FirstChild != null)
            {
                parent.InsertBefore(content.FirstChild, template);
            }

            template.Remove();
            content.Remove();
            count++;
        }

        if (count > 0)
        {
            Log("Resolved streamed content: " + count + " suspense boundaries");
        }
    }

    // Resolves the relative URLs of an HTML string.
    private string ResolveContentUrls(string html)
    {
        if (ExtractorUrl(_options).Length == 0)
        {
            return html;
        }

        var container = _doc.CreateElement("div");
        container.AppendChild(DefuddleDom.ParseHtml(_doc, html));
        ResolveRelativeUrls(container);
        return container.InnerHtml;
    }

    private static readonly Regex s_leadingQuotes = new(
        @"^\\?[""']+",
        RegexOptions.None,
        TimeSpan.FromSeconds(2)
    );

    private static readonly Regex s_trailingQuotes = new(
        @"\\?[""']+\z",
        RegexOptions.None,
        TimeSpan.FromSeconds(2)
    );

    private static readonly Regex s_srcsetEntry = new(
        @"(.+?)\s+([0-9]+(?:\.[0-9]+)?[wx])",
        RegexOptions.None,
        TimeSpan.FromSeconds(5)
    );

    private static readonly Regex s_leadingComma = new(
        @"^,\s*",
        RegexOptions.None,
        TimeSpan.FromSeconds(2)
    );

    private static readonly Regex s_spaces = new(
        @"\s+",
        RegexOptions.None,
        TimeSpan.FromSeconds(5)
    );

    private void ResolveRelativeUrls(IElement element)
    {
        var documentUrl = ExtractorUrl(_options);
        if (documentUrl.Length == 0)
        {
            return;
        }

        // Respect <base href> for relative URL resolution, as a browser does.
        var baseUrl = documentUrl;
        var baseHref = _doc.QuerySelector("base[href]")?.GetAttribute("href");
        if (
            !string.IsNullOrEmpty(baseHref)
            && DefuddleUrl.TryResolve(baseHref!, documentUrl, out var resolvedBase)
        )
        {
            baseUrl = resolvedBase;
        }

        string Resolve(string url)
        {
            // Some pages ship escaped quoted hrefs like \"mailto:...\" in server templates.
            var normalized = s_trailingQuotes.Replace(
                s_leadingQuotes.Replace(url.TrimJs(), string.Empty),
                string.Empty
            );
            // Fragment-only hrefs reference anchors within the same document: keep them relative.
            if (normalized.StartsWith("#", StringComparison.Ordinal))
            {
                return normalized;
            }

            return DefuddleUrl.TryResolve(normalized, baseUrl, out var resolved) ? resolved
                : normalized.Length > 0 ? normalized
                : url;
        }

        foreach (var attribute in new[] { "href", "src", "srcset", "poster" })
        {
            foreach (var node in element.QuerySelectorAll("[" + attribute + "]"))
            {
                var value = node.GetAttribute(attribute);
                if (string.IsNullOrEmpty(value))
                {
                    continue;
                }

                node.SetAttribute(
                    attribute,
                    attribute == "srcset" ? ResolveSrcset(value!, Resolve) : Resolve(value!)
                );
            }
        }
    }

    // Descriptors delimit the entries of a srcset, not commas: URLs may contain commas.
    private static string ResolveSrcset(string srcset, Func<string, string> resolve)
    {
        var entries = new List<string>();
        var first = true;
        foreach (Match match in s_srcsetEntry.Matches(srcset))
        {
            var url = match.Groups[1].Value.TrimJs();
            if (!first)
            {
                url = s_leadingComma.Replace(url, string.Empty);
            }

            first = false;
            entries.Add(resolve(url) + " " + match.Groups[2].Value);
        }

        if (entries.Count > 0)
        {
            return string.Join(", ", entries);
        }

        // Fallback: simple comma split for srcsets without descriptors
        return string.Join(
            ", ",
            srcset
                .Split(',')
                .Select(entry =>
                {
                    var parts = s_spaces.Split(entry.TrimJs());
                    if (parts[0].Length > 0)
                    {
                        parts[0] = resolve(parts[0]);
                    }

                    return string.Join(" ", parts);
                })
        );
    }
}
