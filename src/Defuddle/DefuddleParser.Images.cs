// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

using System.Globalization;
using System.Text.RegularExpressions;
using AngleSharp.Dom;

namespace Defuddle;

// Image preparation and deduplication of the parser.
public sealed partial class DefuddleParser
{
    private static readonly TimeSpan s_imageTimeout = TimeSpan.FromSeconds(2);

    private static readonly Regex s_imageSizeWord = new(
        @"^(?:large|medium|small|thumb|thumbnail|full|original|scaled|[0-9]+x[0-9]+|[0-9]+x|[wh][0-9]+|[0-9]+[wh])\z",
        RegexOptions.None,
        s_imageTimeout
    );

    private static readonly Regex s_fileExtension = new(
        @"\.[a-z0-9]+\z",
        RegexOptions.None,
        s_imageTimeout
    );

    // Matches width hints in CDN image URLs: /width:1300/, /w_1300/, ,w_1300, ?w=1300, &width=1300
    private static readonly Regex s_urlWidth = new(
        @"(?:width[=:/]|[/,?&]w[_:=])([0-9]+)",
        RegexOptions.None,
        s_imageTimeout
    );

    private static readonly Regex s_widthEntry = new(
        @"(.+?)\s+([0-9]+(?:\.[0-9]+)?)w",
        RegexOptions.None,
        TimeSpan.FromSeconds(5)
    );

    private static readonly Regex s_cdnWidth = new(@",w_[0-9]+", RegexOptions.None, s_imageTimeout);

    private static readonly Regex s_cdnCrop = new(
        @",c_[A-Za-z0-9_]+",
        RegexOptions.None,
        s_imageTimeout
    );

    private static readonly Regex s_protocol = new(
        @"^https?://",
        RegexOptions.None,
        s_imageTimeout
    );

    // The image's file name without its extension and size words: portrait-large.webp -> portrait.
    private static string ImageStem(string src)
    {
        var path = src;
        if (DefuddleUrl.TryResolve(src, "https://example.invalid", out var resolved))
        {
            var url = new Uri(resolved);
            // Image proxies such as Next.js /_next/image name the file in ?url=
            var proxied = url
                .Query.TrimStart('?')
                .Split('&')
                .Select(pair => pair.Split(['='], 2))
                .FirstOrDefault(pair => pair.Length == 2 && pair[0] == "url")
                ?[1];
            path = url.AbsolutePath;
            if (
                !string.IsNullOrEmpty(proxied)
                && DefuddleUrl.TryResolve(
                    Uri.UnescapeDataString(proxied!.Replace('+', ' ')),
                    resolved,
                    out var inner
                )
            )
            {
                path = new Uri(inner).AbsolutePath;
            }
        }

        var name = s_fileExtension.Replace(
            path.Substring(path.LastIndexOf('/') + 1).ToLowerInvariant(),
            string.Empty
        );
        return string.Join(
            "-",
            name.Split('-', '_', '.', '@')
                .Where(word => word.Length > 0 && !s_imageSizeWord.IsMatch(word))
        );
    }

    private static string Attribute(IElement element, string name) =>
        element.GetAttribute(name) ?? string.Empty;

    private static bool IsInlineData(string src) =>
        src.StartsWith("data:", StringComparison.Ordinal);

    /// <summary>
    /// Removes duplicate images within figures and adjacent elements, keeping the highest resolution version. Handles Reader mode
    /// and lazy-loading hydration creating a second copy alongside the original.
    /// </summary>
    private static void DeduplicateImages(IElement body)
    {
        foreach (var figure in body.QuerySelectorAll("figure").ToList())
        {
            var figureImages = figure
                .QuerySelectorAll("img")
                .Where(img => img.Closest("noscript") == null && img.ParentElement != null)
                .ToList();
            if (figureImages.Count < 2)
            {
                continue;
            }

            // A copy has the same file name apart from size words, and the same alt or none, so a gallery's different images
            // stay apart.
            var groups = new List<(string Key, List<IElement> Images)>();
            var unlabeled = new List<(string Key, List<IElement> Images)>();
            foreach (var img in figureImages)
            {
                var src = Attribute(img, "src");
                if (src.Length == 0)
                {
                    src = DefuddleImages.ExtractLargestUrlFromSrcset(Attribute(img, "srcset"))
                        ?? string.Empty;
                }

                if (src.Length == 0 || IsInlineData(src))
                {
                    continue;
                }

                var alt = Attribute(img, "alt").TrimJs();
                var stem = ImageStem(src);
                var target = alt.Length > 0 ? groups : unlabeled;
                var key = alt.Length > 0 ? alt + "\n" + stem : stem;
                var group = target.FindIndex(g => g.Key == key);
                if (group < 0)
                {
                    target.Add((key, [img]));
                }
                else
                {
                    target[group].Images.Add(img);
                }
            }

            foreach (var (stem, images) in unlabeled)
            {
                var labeled = groups.FindIndex(g =>
                    g.Key.EndsWith("\n" + stem, StringComparison.Ordinal)
                );
                if (labeled >= 0)
                {
                    groups[labeled].Images.AddRange(images);
                }
                else
                {
                    var existing = groups.FindIndex(g => g.Key == stem);
                    if (existing >= 0)
                    {
                        groups[existing] = (stem, images);
                    }
                    else
                    {
                        groups.Add((stem, images));
                    }
                }
            }

            foreach (var (_, group) in groups)
            {
                if (group.Count < 2)
                {
                    continue;
                }

                // Same-src images with alt text are legitimate repeats, not duplicates
                if (
                    Attribute(group[0], "alt").TrimJs().Length > 0
                    && group.All(img => img.GetAttribute("src") == group[0].GetAttribute("src"))
                )
                {
                    continue;
                }

                KeepBestImage(group);
            }
        }

        // Also collapse the same image rendered twice by lazy-load hydration outside figures, only when the two are adjacent:
        // distinct images separated by text are real content even when they share alt text.
        var all = body.QuerySelectorAll("img").ToList();
        for (var i = 0; i < all.Count - 1; i++)
        {
            var img = all[i];
            var other = all[i + 1];
            if (img.ParentElement == null || img.Closest("noscript, figure") != null)
            {
                continue;
            }

            var alt = Attribute(img, "alt").TrimJs();
            var src = Attribute(img, "src");
            if (alt.Length == 0 || src.Length == 0 || IsInlineData(src))
            {
                continue;
            }

            if (other.ParentElement == null || other.Closest("noscript, figure") != null)
            {
                continue;
            }

            var otherSrc = Attribute(other, "src");
            if (
                Attribute(other, "alt").TrimJs() != alt
                || otherSrc.Length == 0
                || IsInlineData(otherSrc)
                || otherSrc == src
            )
            {
                continue;
            }

            if (NoVisibleContentBetween(img, other))
            {
                KeepBestImage([img, other]);
            }
        }

        // Remove lightbox duplicate images: <a href="full.jpg"><img src="thumb.jpg"></a><img src="full.jpg">
        foreach (var img in body.QuerySelectorAll("img").ToList())
        {
            if (img.ParentElement == null || img.Closest("a, figure, noscript") != null)
            {
                continue;
            }

            var src = Attribute(img, "src");
            if (src.Length == 0 || IsInlineData(src))
            {
                continue;
            }

            var normalized = NormalizeSrc(src);
            if (
                img.ParentElement.Children.Any(link =>
                    link.LocalName == "a"
                    && link.HasAttribute("href")
                    && link.QuerySelector("img") != null
                    && NormalizeSrc(Attribute(link, "href")) == normalized
                )
            )
            {
                img.Remove();
            }
        }
    }

    private static void KeepBestImage(IReadOnlyList<IElement> group)
    {
        var best = group[0];
        for (var i = 1; i < group.Count; i++)
        {
            var winner = PickBestImage(best, group[i]);
            var loser = winner == best ? group[i] : best;
            // Keep the alt text and fallback src a copy had and the winner lacks.
            foreach (var name in new[] { "alt", "src" })
            {
                var value = loser.GetAttribute(name)?.TrimJs();
                if (!string.IsNullOrEmpty(value) && Attribute(winner, name).TrimJs().Length == 0)
                {
                    winner.SetAttribute(name, value);
                }
            }

            loser.Remove();
            best = winner;
        }
    }

    // True when nothing but whitespace and wrapper markup sits between the two nodes in document order.
    private static bool NoVisibleContentBetween(INode first, INode second)
    {
        static INode? Next(INode node)
        {
            if (node.FirstChild != null)
            {
                return node.FirstChild;
            }

            for (var current = node; current != null; current = current.Parent)
            {
                if (DefuddleDom.NextSibling(current) != null)
                {
                    return DefuddleDom.NextSibling(current);
                }
            }

            return null;
        }

        for (var node = Next(first); node != null && node != second; node = Next(node))
        {
            if (node.NodeType == NodeType.Text && node.TextContent.TrimJs().Length > 0)
            {
                return false;
            }
        }

        return true;
    }

    // Strips protocol and query string for loose URL comparison.
    private static string NormalizeSrc(string url) =>
        s_protocol.Replace(url, string.Empty).Split('?')[0];

    // Removes the cover image from the content when it matches the metadata image, unless it is in a figure with a caption.
    // Returns the largest URL of its srcset so the metadata image can be upgraded.
    private static string? RemoveCoverImage(IElement body, string metadataImage)
    {
        if (metadataImage.Length == 0)
        {
            return null;
        }

        var normalized = NormalizeSrc(metadataImage);
        foreach (var img in body.QuerySelectorAll("img"))
        {
            var src = Attribute(img, "src");
            if (src.Length == 0 || IsInlineData(src) || NormalizeSrc(src) != normalized)
            {
                continue;
            }

            var bestUrl = GetLargestImageSrc(img);
            if (img.Closest("figure")?.QuerySelector("figcaption") == null)
            {
                img.Remove();
            }

            return bestUrl;
        }

        return null;
    }

    private static string GetLargestImageSrc(IElement img)
    {
        var srcset = Attribute(img, "srcset");
        if (srcset.Length == 0)
        {
            return Attribute(img, "src");
        }

        // Entries end with a width descriptor. URLs may contain commas, so split on the descriptors.
        var bestUrl = string.Empty;
        double bestWidth = 0;
        var first = true;
        foreach (Match match in s_widthEntry.Matches(srcset))
        {
            var url = match.Groups[1].Value.TrimJs();
            if (!first)
            {
                url = s_leadingComma.Replace(url, string.Empty);
            }

            first = false;
            var width = double.Parse(match.Groups[2].Value, CultureInfo.InvariantCulture);
            if (url.Length > 0 && width > bestWidth)
            {
                bestWidth = width;
                bestUrl = url;
            }
        }

        var result = bestUrl.Length > 0 ? bestUrl : Attribute(img, "src");
        // Strip CDN width/crop constraints to get the full resolution image
        return s_cdnCrop.Replace(s_cdnWidth.Replace(result, string.Empty), string.Empty);
    }

    private static IElement PickBestImage(IElement a, IElement b)
    {
        // Tier 1: prefer images with srcset or inside <picture>
        static int Tier(IElement img) =>
            Attribute(img, "srcset").Length > 0 ? 2
            : img.Closest("picture") != null ? 1
            : 0;

        // Tier 2: compare URL width hints within the same tier
        static double UrlWidth(IElement img)
        {
            var match = s_urlWidth.Match(Attribute(img, "src"));
            return match.Success
                ? double.Parse(match.Groups[1].Value, CultureInfo.InvariantCulture)
                : 0;
        }

        if (Tier(a) != Tier(b))
        {
            return Tier(a) > Tier(b) ? a : b;
        }

        return UrlWidth(b) > UrlWidth(a) ? b : a;
    }

    // Runs on a copy: these fixes would reload images on the caller's page.
    private void PrepareImages(IElement? body)
    {
        if (body == null)
        {
            return;
        }

        StepHook?.Invoke("normalizeAttributes");
        NormalizeAttributes(body);
        ResolveNoscriptImages(body);
    }

    // Renames camelCase attributes React SSR outputs, such as srcSet, to their canonical names.
    private static void NormalizeAttributes(IElement body)
    {
        foreach (var element in body.QuerySelectorAll("img, source"))
        {
            // The HTML parser lowercases names, so this only matters for documents built through the DOM.
            var value = element.Attributes.FirstOrDefault(a => a.Name == "srcSet")?.Value;
            if (value != null)
            {
                element.RemoveAttribute("srcSet");
                element.SetAttribute("srcset", value);
            }
        }
    }

    private static void ResolveNoscriptImages(IElement body)
    {
        foreach (var noscript in body.QuerySelectorAll("noscript").ToList())
        {
            // The noscript content is parsed elements, or raw text in a document parsed with scripting enabled.
            var noscriptImg = noscript.QuerySelector("img");
            if (noscriptImg == null)
            {
                var html = noscript.InnerHtml;
                if (html.IndexOf("<img", StringComparison.Ordinal) < 0)
                {
                    html = noscript.TextContent;
                }

                if (html.IndexOf("<img", StringComparison.Ordinal) < 0)
                {
                    continue;
                }

                noscriptImg = DefuddleDom.ParseHtml(body.Owner!, html).QuerySelector("img");
            }

            if (noscriptImg == null)
            {
                continue;
            }

            var realSrc = Attribute(noscriptImg, "src");
            var parent = noscript.ParentElement;
            if (realSrc.Length == 0 || IsInlineData(realSrc) || parent == null)
            {
                continue;
            }

            var alt = noscriptImg.GetAttribute("alt");
            // Match by alt text; require a non-empty alt to avoid false matches
            var match = string.IsNullOrEmpty(alt)
                ? null
                : parent.Children.FirstOrDefault(img =>
                    img.LocalName == "img"
                    && IsInlineData(Attribute(img, "src"))
                    && img.GetAttribute("alt") == alt
                );
            if (match != null)
            {
                match.SetAttribute("src", realSrc);
                var srcset = Attribute(noscriptImg, "srcset");
                if (srcset.Length > 0)
                {
                    match.SetAttribute("srcset", srcset);
                }

                continue;
            }

            // No matching sibling: promote the noscript img, only in lazy-loading contexts (not tracking pixels) and only when
            // there is no image with a real source yet.
            if (IsLazyImageContext(noscript))
            {
                var container = noscript.Closest("figure") ?? parent;
                var hasRealImage = container
                    .QuerySelectorAll("img")
                    .Any(img =>
                        img.Closest("noscript") == null
                        && Attribute(img, "src") is { Length: > 0 } src
                        && !IsInlineData(src)
                    );
                if (!hasRealImage)
                {
                    parent.InsertBefore(noscriptImg.Clone(true), noscript);
                }
            }
        }
    }

    // Whether a noscript is inside a lazy-loading image wrapper, as opposed to a standalone tracking pixel.
    private static bool IsLazyImageContext(IElement noscript)
    {
        if (noscript.Closest("figure") != null)
        {
            return true;
        }

        var parent = noscript.ParentElement;
        if (parent == null)
        {
            return false;
        }

        if (
            parent.Children.Any(sibling =>
                sibling != noscript
                && ContentScorer.GetClassName(sibling).ToLowerInvariant().Contains("lazy")
            )
        )
        {
            return true;
        }

        var parentClass = ContentScorer.GetClassName(parent).ToLowerInvariant();
        return new[] { "image", "img", "picture", "photo", "media" }.Any(parentClass.Contains);
    }
}
