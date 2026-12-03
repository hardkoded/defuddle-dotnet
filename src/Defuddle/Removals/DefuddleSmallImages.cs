// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

using System.Globalization;
using System.Text.RegularExpressions;
using AngleSharp.Dom;

namespace Defuddle;

/// <summary>Finds and removes small images. Maps to <c>defuddle/src/removals/small-images.ts</c>.</summary>
internal static class DefuddleSmallImages
{
    private static readonly TimeSpan s_timeout = TimeSpan.FromSeconds(2);

    private static readonly Regex s_styleWidthPattern = new(
        @"width\s*:\s*(\d+)",
        RegexOptions.None,
        s_timeout
    );

    private static readonly Regex s_styleHeightPattern = new(
        @"height\s*:\s*(\d+)",
        RegexOptions.None,
        s_timeout
    );

    // Matches width hints in CDN image URLs: ?w=48, &width=48, /w:48/, /width:48/
    private static readonly Regex s_urlWidthPattern = new(
        @"(?:width[=:/]|[/,?&]w[_:=])(\d+)",
        RegexOptions.None,
        s_timeout
    );

    // The lookbehind changes no match, and keeps a long URL list from being scanned once for each of its characters.
    private static readonly Regex s_oneXPattern = new(
        @"(?<!\S)(\S+)\s+1x",
        RegexOptions.None,
        s_timeout
    );

    private static readonly Regex s_viewBoxSeparator = new(@"[\s,]+", RegexOptions.None, s_timeout);

    /// <summary>Creates an identifier for an element, or <c>null</c> when it has nothing to identify it by.</summary>
    public static string? GetElementIdentifier(IElement element)
    {
        var isSvg = element.LocalName == "svg";

        // Try to create a unique identifier using various attributes
        if (element.LocalName == "img")
        {
            // For lazy-loaded images, use data-src as identifier if available
            var dataSrc = element.GetAttribute("data-src");
            if (!string.IsNullOrEmpty(dataSrc))
            {
                return "src:" + dataSrc;
            }

            var src = element.GetAttribute("src") ?? string.Empty;
            var srcset = element.GetAttribute("srcset") ?? string.Empty;
            var dataSrcset = element.GetAttribute("data-srcset");
            if (src.Length > 0)
            {
                return "src:" + src;
            }

            if (srcset.Length > 0)
            {
                return "srcset:" + srcset;
            }

            if (!string.IsNullOrEmpty(dataSrcset))
            {
                return "srcset:" + dataSrcset;
            }
        }

        var id = element.Id ?? string.Empty;
        var className = ContentScorer.GetClassName(element);
        var viewBox = isSvg ? element.GetAttribute("viewBox") ?? string.Empty : string.Empty;
        if (id.Length > 0)
        {
            return "id:" + id;
        }

        if (viewBox.Length > 0)
        {
            return "viewBox:" + viewBox;
        }

        if (className.Length > 0)
        {
            return "class:" + className;
        }

        return null;
    }

    /// <summary>Finds small <c>img</c> and <c>svg</c> elements and returns their identifiers.</summary>
    public static HashSet<string> FindSmallImages(IDocument document)
    {
        const int minDimension = 33;
        var smallImages = new HashSet<string>(StringComparer.Ordinal);

        foreach (var element in document.QuerySelectorAll("img, svg"))
        {
            var isImg = element.LocalName == "img";
            var attrWidth = ParseInt(element.GetAttribute("width"));
            var attrHeight = ParseInt(element.GetAttribute("height"));

            // For SVGs, use viewBox dimensions as fallback when no explicit width/height
            double viewBoxWidth = 0,
                viewBoxHeight = 0;
            if (element.LocalName == "svg")
            {
                var viewBox = element.GetAttribute("viewBox");
                if (!string.IsNullOrEmpty(viewBox))
                {
                    var parts = s_viewBoxSeparator.Split(viewBox);
                    if (parts.Length == 4)
                    {
                        viewBoxWidth = ParseFloat(parts[2]);
                        viewBoxHeight = ParseFloat(parts[3]);
                    }
                }
            }

            // Check inline style dimensions
            var style = element.GetAttribute("style") ?? string.Empty;
            var styleWidth = ParseInt(s_styleWidthPattern.Match(style).Groups[1].Value);
            var styleHeight = ParseInt(s_styleHeightPattern.Match(style).Groups[1].Value);

            // Computed styles and layout are not available outside a browser.
            var widths = new List<double>();
            var heights = new List<double>();
            AddIfPositive(widths, attrWidth);
            AddIfPositive(widths, styleWidth);
            AddIfPositive(widths, viewBoxWidth);
            AddIfPositive(heights, attrHeight);
            AddIfPositive(heights, styleHeight);
            AddIfPositive(heights, viewBoxHeight);

            // Fallback: when no explicit dimensions, check srcset 1x URL width hint.
            // Images served at <=32px via CDN params (e.g. ?w=32 1x) are icons.
            if (widths.Count == 0 && heights.Count == 0 && isImg)
            {
                var srcset = element.GetAttribute("srcset") ?? string.Empty;
                var oneXMatch = s_oneXPattern.Match(srcset);
                if (oneXMatch.Success)
                {
                    var urlWidth = ParseInt(
                        s_urlWidthPattern.Match(oneXMatch.Groups[1].Value).Groups[1].Value
                    );
                    if (urlWidth > 0)
                    {
                        widths.Add(urlWidth);
                    }
                }
            }

            if (widths.Count > 0 || heights.Count > 0)
            {
                var effectiveWidth = widths.Count > 0 ? widths.Min() : double.PositiveInfinity;
                var effectiveHeight = heights.Count > 0 ? heights.Min() : double.PositiveInfinity;
                if (effectiveWidth < minDimension || effectiveHeight < minDimension)
                {
                    // Skip math/equation images
                    if (isImg)
                    {
                        var alt = element.GetAttribute("alt") ?? string.Empty;
                        if (DefuddleMathBase.LooksLikeLatexRe.IsMatch(alt))
                        {
                            continue;
                        }

                        if (
                            element.ClassList.Contains("latex") || element.ClassList.Contains("tex")
                        )
                        {
                            continue;
                        }

                        if (
                            !string.IsNullOrEmpty(element.GetAttribute("data-latex"))
                            || !string.IsNullOrEmpty(element.GetAttribute("data-math"))
                        )
                        {
                            continue;
                        }
                    }

                    var identifier = GetElementIdentifier(element);
                    if (identifier != null)
                    {
                        smallImages.Add(identifier);
                    }
                }
            }
        }

        return smallImages;
    }

    /// <summary>Removes the images found by <see cref="FindSmallImages"/>, and images that have no usable source.</summary>
    public static void RemoveSmallImages(IDocument document, HashSet<string> smallImages)
    {
        foreach (var tag in new[] { "img", "svg" })
        {
            foreach (var element in document.GetElementsByTagName(tag).ToList())
            {
                // Remove images with no source information at all (broken/empty images) or unresolvable base64
                // placeholder images (e.g. lazy-loaded images where JS never ran to inject the real URL)
                if (tag == "img")
                {
                    var src = element.GetAttribute("src") ?? string.Empty;
                    var hasAltSrc =
                        !string.IsNullOrEmpty(element.GetAttribute("srcset"))
                        || !string.IsNullOrEmpty(element.GetAttribute("data-src"))
                        || !string.IsNullOrEmpty(element.GetAttribute("data-srcset"))
                        || !string.IsNullOrEmpty(element.GetAttribute("data-lazy-src"))
                        || !string.IsNullOrEmpty(element.GetAttribute("data-original"));
                    if (src.Length == 0 && !hasAltSrc)
                    {
                        element.Remove();
                        continue;
                    }

                    // Base64 placeholder with no alternative source: unresolvable. Skip images inside <picture>;
                    // the picture transform will resolve them from <source> srcsets.
                    if (
                        !hasAltSrc
                        && element.Closest("picture") == null
                        && DefuddleImages.IsBase64Placeholder(src)
                    )
                    {
                        element.Remove();
                        continue;
                    }
                }

                var identifier = GetElementIdentifier(element);
                if (identifier != null && smallImages.Contains(identifier))
                {
                    element.Remove();
                }
            }
        }
    }

    private static void AddIfPositive(List<double> values, double value)
    {
        if (value > 0)
        {
            values.Add(value);
        }
    }

    // Like JavaScript parseInt: the leading integer, or 0 when there is none.
    private static double ParseInt(string? value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return 0;
        }

        var text = value!.TrimStart();
        var end = 0;
        if (end < text.Length && (text[end] == '-' || text[end] == '+'))
        {
            end++;
        }

        var digitsStart = end;
        while (end < text.Length && text[end] >= '0' && text[end] <= '9')
        {
            end++;
        }

        if (end == digitsStart)
        {
            return 0;
        }

        return double.Parse(text.Substring(0, end), CultureInfo.InvariantCulture);
    }

    // Like JavaScript parseFloat(x) || 0.
    private static double ParseFloat(string value)
    {
        var text = value.TrimStart();
        var match = Regex.Match(
            text,
            @"^[+-]?(?:\d+\.?\d*|\.\d+)(?:[eE][+-]?\d+)?",
            RegexOptions.None,
            s_timeout
        );
        return match.Success ? double.Parse(match.Value, CultureInfo.InvariantCulture) : 0;
    }
}
