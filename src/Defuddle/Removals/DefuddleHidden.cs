// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

using System.Text.RegularExpressions;
using AngleSharp.Dom;

namespace Defuddle;

/// <summary>Removes hidden elements. Maps to <c>defuddle/src/removals/hidden.ts</c>.</summary>
internal static class DefuddleHidden
{
    // Check inline styles for hidden patterns.
    private static readonly Regex s_hiddenStylePattern = new(
        @"(?:^|;\s*)(?:display\s*:\s*none|visibility\s*:\s*hidden|opacity\s*:\s*0)(?:\s*;|\s*\z)",
        RegexOptions.IgnoreCase,
        TimeSpan.FromSeconds(2)
    );

    /// <summary>
    /// Removes elements hidden by an inline style or a CSS framework utility class. Computed styles are not
    /// evaluated, as defuddle does not evaluate them outside a real browser.
    /// </summary>
    public static void RemoveHiddenElements(
        IDocument document,
        List<DebugRemoval>? debugRemovals = null
    )
    {
        var elementsToRemove = new List<(IElement Element, string Reason)>();

        foreach (var element in document.QuerySelectorAll("*"))
        {
            // Skip elements that contain math: sites like Wikipedia wrap MathML in display:none spans for
            // accessibility, and the visible version is an image fallback.
            if (
                element.QuerySelector("math, [data-mathml], .katex-mathml") != null
                || string.Equals(element.LocalName, "math", StringComparison.OrdinalIgnoreCase)
            )
            {
                continue;
            }

            // Check inline style for hidden patterns
            var style = element.GetAttribute("style");
            if (!string.IsNullOrEmpty(style) && s_hiddenStylePattern.IsMatch(style))
            {
                var reason =
                    style!.Contains("display") ? "display:none"
                    : style.Contains("visibility") ? "visibility:hidden"
                    : "opacity:0";
                elementsToRemove.Add((element, reason));
                continue;
            }

            // Detect CSS framework hidden utilities (e.g. Tailwind's "hidden", "sm:hidden", "not-machine:hidden")
            var className = element.GetAttribute("class") ?? string.Empty;
            if (className.Length == 0)
            {
                continue;
            }

            if (DefuddleSelectors.HasResponsiveShowClass(className))
            {
                continue;
            }

            foreach (
                var token in className.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)
            )
            {
                // empty:hidden only hides elements matching :empty.
                if (
                    token.EndsWith(":hidden", StringComparison.Ordinal)
                    && token.Split(':').Contains("empty")
                    && !element.Matches(":empty")
                )
                {
                    continue;
                }

                // Match exact "hidden"/"invisible" and variant prefixes like "sm:hidden", "lg:invisible". Skip
                // Tailwind arbitrary variants containing "[" (e.g. "[&_.class]:hidden"): those are conditional
                // state selectors, not unconditional hiding.
                var isExact = token == "hidden" || token == "invisible";
                var isVariant =
                    token.IndexOf('[') < 0
                    && (
                        token.EndsWith(":hidden", StringComparison.Ordinal)
                        || token.EndsWith(":invisible", StringComparison.Ordinal)
                    );
                if (isExact || isVariant)
                {
                    elementsToRemove.Add((element, "class:" + token));
                    break;
                }
            }
        }

        // Batch remove all hidden elements
        foreach (var (element, reason) in elementsToRemove)
        {
            debugRemovals?.Add(
                new DebugRemoval
                {
                    Step = "removeHiddenElements",
                    Reason = reason,
                    Text = DefuddleDom.TextPreview(element),
                }
            );
            element.Remove();
        }
    }
}
