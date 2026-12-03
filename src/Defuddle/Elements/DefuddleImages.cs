// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
using AngleSharp.Dom;

namespace Defuddle;

/// <summary>Standardization rules for handling images. Maps to <c>defuddle/src/elements/images.ts</c>.</summary>
internal static class DefuddleImages
{
    private static readonly TimeSpan s_timeout = TimeSpan.FromSeconds(2);

    // Pre-compile regular expressions
    private static readonly Regex s_b64DataUrlRegex = new(
        @"^data:image/([^;]+);base64,",
        RegexOptions.None,
        s_timeout
    );

    private static readonly Regex s_imageUrlPattern = new(
        @"\.(jpg|jpeg|png|webp|gif|avif)(\?.*)?\z",
        RegexOptions.IgnoreCase,
        s_timeout
    );

    private static readonly Regex s_widthPattern = new(
        @"\s([0-9]+)w",
        RegexOptions.None,
        s_timeout
    );

    private static readonly Regex s_dprPattern = new(
        @"dpr=([0-9]+(?:\.[0-9]+)?)",
        RegexOptions.None,
        s_timeout
    );

    private static readonly Regex s_urlPattern = new(@"^(\S+)", RegexOptions.None, s_timeout);

    private static readonly Regex s_filenamePattern = new(
        @"^[A-Za-z0-9_\-\./\\]+\.(jpg|jpeg|png|gif|webp|svg)\z",
        RegexOptions.IgnoreCase,
        s_timeout
    );

    private static readonly Regex s_datePattern = new(
        @"^[0-9]{4}-[0-9]{2}-[0-9]{2}\z",
        RegexOptions.None,
        s_timeout
    );

    private static readonly Regex s_digitsPattern = new(@"^[0-9]+\z", RegexOptions.None, s_timeout);

    private static readonly Regex s_srcsetEntryPattern = new(
        @"(.+?)\s+([0-9]+(?:\.[0-9]+)?[wx])",
        RegexOptions.None,
        s_timeout
    );

    private static readonly Regex s_leadingComma = new(@"^,\s*", RegexOptions.None, s_timeout);

    // Explicit lazy-loading conventions, in precedence order. Other attributes are metadata.
    private static readonly (string Target, string[] Attributes)[] s_lazyImageAttributes =
    [
        ("src", ["data-src", "data-original", "data-lazy-src"]),
        ("srcset", ["data-srcset", "data-lazy-srcset"]),
    ];

    private static readonly string[] s_captionSelectors =
    [
        "[class*=\"caption\"]",
        "[class*=\"description\"]",
        "[class*=\"alt\"]",
        "[class*=\"title\"]",
        "[class*=\"credit\"]",
        "[class*=\"text\"]",
        "[class*=\"post-thumbnail-text\"]",
        "[class*=\"image-caption\"]",
        "[class*=\"photo-caption\"]",
        "[aria-label]",
        "[title]",
    ];

    private static readonly string[] s_followingCaptionTags =
    [
        "EM",
        "STRONG",
        "SPAN",
        "I",
        "B",
        "SMALL",
        "CITE",
    ];

    /// <summary>The image standardization rules. Maps to <c>imageRules</c>.</summary>
    public static readonly IReadOnlyList<ElementStandardizationRule> ImageRules =
    [
        // Handle picture elements first to ensure we get the highest resolution
        new("picture", "picture", TransformPicture),
        // Handle custom <uni-image-full-width> elements
        new("uni-image-full-width", "figure", TransformUniImageFullWidth),
        // Promote only explicit lazy sources; never infer image URLs from metadata.
        new(
            string.Join(
                ", ",
                s_lazyImageAttributes
                    .SelectMany(entry => entry.Attributes.Select(attr => $"img[{attr}]"))
                    .Append("img[data-image-loader]")
            ),
            "img",
            (el, _) => TransformLazyImage(el)
        ),
        // Handle span elements containing images with captions
        new("span:has(img)", "span", TransformSpanWithImage),
        // Standardize complex image elements (figure, picture, source, figcaption)
        new("figure, p:has([class*=\"caption\"])", "figure", TransformFigure),
    ];

    /// <summary>Checks if a string is a base64 placeholder image. Maps to <c>isBase64Placeholder</c>.</summary>
    public static bool IsBase64Placeholder(string src)
    {
        // Check if it's a base64 data URL
        var match = s_b64DataUrlRegex.Match(src);
        if (!match.Success)
        {
            return false;
        }

        // Skip SVG images as they can be meaningful even when small
        if (match.Groups[1].Value == "svg+xml")
        {
            return false;
        }

        // Check if the base64 part is too small (likely a placeholder)
        var b64starts = match.Length;
        var b64length = src.Length - b64starts;

        // If less than 133 bytes (100 bytes after base64 encoding), it's likely a placeholder
        return b64length < 133;
    }

    private static IElement TransformPicture(IElement el, IDocument doc)
    {
        var sourceElements = el.QuerySelectorAll("source");
        var imgElement = el.QuerySelector("img");
        if (imgElement == null)
        {
            var bestSource = SelectBestSource(sourceElements);
            if (bestSource != null)
            {
                var srcset = bestSource.GetAttribute("srcset");
                if (!string.IsNullOrEmpty(srcset))
                {
                    var newImg = doc.CreateElement("img");
                    ApplySrcsetToImage(srcset!, newImg);
                    foreach (var child in el.ChildNodes.ToList())
                    {
                        el.RemoveChild(child);
                    }

                    el.AppendChild(newImg);
                    return el;
                }
            }

            return el;
        }

        string? bestSrcset = null;
        string? bestSrc = null;
        if (sourceElements.Length > 0)
        {
            var bestSource = SelectBestSource(sourceElements);
            if (bestSource != null)
            {
                bestSrcset = bestSource.GetAttribute("srcset");
                if (!string.IsNullOrEmpty(bestSrcset))
                {
                    bestSrc = ExtractFirstUrlFromSrcset(bestSrcset!);
                }
            }
        }

        if (!string.IsNullOrEmpty(bestSrcset))
        {
            imgElement.SetAttribute("srcset", bestSrcset);
        }

        if (!string.IsNullOrEmpty(bestSrc) && IsValidImageUrl(bestSrc!))
        {
            imgElement.SetAttribute("src", bestSrc);
        }
        else if (
            !imgElement.HasAttribute("src")
            || !IsValidImageUrl(imgElement.GetAttribute("src") ?? string.Empty)
        )
        {
            var srcsetValue = imgElement.GetAttribute("srcset");
            if (string.IsNullOrEmpty(srcsetValue))
            {
                srcsetValue = bestSrcset ?? string.Empty;
            }

            var firstUrl = ExtractFirstUrlFromSrcset(srcsetValue!);
            if (!string.IsNullOrEmpty(firstUrl) && IsValidImageUrl(firstUrl!))
            {
                imgElement.SetAttribute("src", firstUrl);
            }
        }

        foreach (var source in sourceElements.ToList())
        {
            source.Remove();
        }

        return el;
    }

    private static IElement TransformUniImageFullWidth(IElement el, IDocument doc)
    {
        var figure = doc.CreateElement("figure");
        var img = doc.CreateElement("img");

        // Find the original image element
        var originalImg = el.QuerySelector("img");
        if (originalImg == null)
        {
            // If no img inside, return an empty figure, as it represents a failed conversion.
            return figure;
        }

        var bestSrc = originalImg.GetAttribute("src"); // Default to src
        var dataLoadingAttr = originalImg.GetAttribute("data-loading");
        if (!string.IsNullOrEmpty(dataLoadingAttr))
        {
            try
            {
                using var json = JsonDocument.Parse(dataLoadingAttr!);
                if (
                    json.RootElement.ValueKind == JsonValueKind.Object
                    && json.RootElement.TryGetProperty("desktop", out var desktop)
                    && desktop.ValueKind == JsonValueKind.String
                )
                {
                    var desktopUrl = desktop.GetString();
                    if (!string.IsNullOrEmpty(desktopUrl) && IsValidImageUrl(desktopUrl!))
                    {
                        bestSrc = desktopUrl; // Prefer desktop URL
                    }
                }
            }
            catch (JsonException)
            {
                // Invalid data-loading JSON, skip
            }
        }

        if (!string.IsNullOrEmpty(bestSrc) && IsValidImageUrl(bestSrc!))
        {
            img.SetAttribute("src", bestSrc);
        }
        else
        {
            // If no valid src found, skip this image
            return figure;
        }

        var altText = originalImg.GetAttribute("alt");
        if (string.IsNullOrEmpty(altText))
        {
            altText = el.GetAttribute("alt-text"); // Fallback to parent attribute
        }

        if (!string.IsNullOrEmpty(altText))
        {
            img.SetAttribute("alt", altText);
        }

        // Append the image to the figure
        figure.AppendChild(img);

        // Find and add caption
        var figcaptionEl = el.QuerySelector("figcaption");
        if (figcaptionEl != null)
        {
            // Extract text content, potentially from nested elements like <p>
            var captionText = figcaptionEl.TextContent.TrimJs();
            if (captionText.Length > 5) // Basic check for meaningful caption
            {
                var figcaption = doc.CreateElement("figcaption");

                // Try to get cleaner text from specific inner element if possible
                var richTextP = figcaptionEl.QuerySelector(".rich-text p");
                if (richTextP != null)
                {
                    TransferContent(richTextP, figcaption);
                }
                else
                {
                    figcaption.TextContent = captionText;
                }

                figure.AppendChild(figcaption);
            }
        }

        return figure;
    }

    private static IElement TransformLazyImage(IElement el)
    {
        foreach (var (target, attrs) in s_lazyImageAttributes)
        {
            var source = attrs
                .Select(attr => el.GetAttribute(attr)?.TrimJs())
                .FirstOrDefault(value =>
                    !string.IsNullOrEmpty(value) && !DefuddleDom.IsDangerousUrl(value!)
                );
            if (!string.IsNullOrEmpty(source))
            {
                el.SetAttribute(target, source);
            }

            foreach (var attr in attrs)
            {
                el.RemoveAttribute(attr);
            }
        }

        // This loader also remains on loaded images; use it only for missing or inline previews.
        var src = el.GetAttribute("src") ?? string.Empty;
        var loader = el.GetAttribute("data-image-loader")?.TrimJs();
        if (
            !string.IsNullOrEmpty(loader)
            && !DefuddleDom.IsDangerousUrl(loader!)
            && (src.Length == 0 || IsBase64Placeholder(src) || IsSvgDataUrl(src))
        )
        {
            el.SetAttribute("src", loader);
        }

        el.RemoveAttribute("data-image-loader");
        el.ClassList.Remove("lazy", "lazyload");
        el.RemoveAttribute("data-ll-status");
        el.RemoveAttribute("loading");
        return el;
    }

    private static IElement TransformSpanWithImage(IElement el, IDocument doc)
    {
        try
        {
            if (!ContainsImage(el))
            {
                return el;
            }

            // Skip spans that are content containers rather than image wrappers.
            // A span with block-level children (p, h1-h6, div, etc.) is a content
            // container that happens to contain images, not an image wrapper.
            foreach (var child in el.Children)
            {
                if (DefuddleConstants.BlockLevelElements.Contains(child.TagName.ToLowerInvariant()))
                {
                    return el;
                }
            }

            var imgElement = FindMainImage(el);
            if (imgElement == null)
            {
                return el;
            }

            var caption = FindCaption(el);

            // Process the image element (might return the img itself or handle picture/source)
            var processedImg = ProcessImageElement(imgElement, doc);
            if (caption != null && HasMeaningfulCaption(caption))
            {
                var figure = CreateFigureWithCaption(processedImg, caption, doc);

                // Remove the original caption element from its parent
                // to prevent duplication, as the span itself might remain.
                caption.Parent?.RemoveChild(caption);
                return figure; // Replace the span (or its content) with the figure
            }

            // No meaningful caption, return just the processed image.
            return processedImg;
        }
        catch (Exception ex) when (ex is DomException or InvalidOperationException)
        {
            // Failed to process span with image, return as-is
            return el;
        }
    }

    private static IElement TransformFigure(IElement el, IDocument doc)
    {
        try
        {
            if (!ContainsImage(el))
            {
                return el;
            }

            var imgElement = FindMainImage(el); // Initial find (might be picture)
            if (imgElement == null)
            {
                return el;
            }

            // Note: Previous rules might have processed the image inside 'el'.
            var caption = FindCaption(el);
            if (caption != null && HasMeaningfulCaption(caption))
            {
                // Find the *current* image element inside 'el' again.
                // It might have been modified (e.g., picture rule -> img)
                var currentImg = FindMainImage(el);

                // Fallback: process the initially found element.
                // The helper clones the image before appending.
                var imageToAdd = currentImg ?? ProcessImageElement(imgElement, doc);
                return CreateFigureWithCaption(imageToAdd, caption, doc);
            }

            // No meaningful caption found. Return the original element 'el'.
            // Preceding rules should have processed the image content *within* 'el'.
            return el;
        }
        catch (Exception ex) when (ex is DomException or InvalidOperationException)
        {
            // Failed to process complex image element, return as-is
            return el;
        }
    }

    // Creates a standard <figure> element containing an image and a caption.
    private static IElement CreateFigureWithCaption(
        IElement imageElement,
        IElement captionElement,
        IDocument doc
    )
    {
        var figure = doc.CreateElement("figure");

        // Append a clone of the image element to prevent side effects
        figure.AppendChild(imageElement.Clone(true));

        // Add caption
        var figcaption = doc.CreateElement("figcaption");
        var uniqueCaptionContent = ExtractUniqueCaptionContent(captionElement);
        figcaption.AppendChild(ParseHtml(doc, uniqueCaptionContent));
        figure.AppendChild(figcaption);

        return figure;
    }

    // Apply srcset to an image element
    private static void ApplySrcsetToImage(string srcset, IElement img)
    {
        img.SetAttribute("srcset", srcset);

        // Extract the first URL from srcset as the src
        var firstUrl = ExtractFirstUrlFromSrcset(srcset);
        if (!string.IsNullOrEmpty(firstUrl) && IsValidImageUrl(firstUrl!))
        {
            img.SetAttribute("src", firstUrl);
        }
    }

    // Copy attributes from one element to another, excluding specified attributes
    private static void CopyAttributesExcept(
        IElement source,
        IElement target,
        string[] excludeAttrs
    )
    {
        foreach (var attr in source.Attributes.ToList())
        {
            if (!excludeAttrs.Contains(attr.Name))
            {
                target.SetAttribute(attr.Name, attr.Value);
            }
        }
    }

    // Check if a string is an SVG data URL
    private static bool IsSvgDataUrl(string src) =>
        src.StartsWith("data:image/svg+xml", StringComparison.Ordinal);

    // Check if a string is a valid image URL
    private static bool IsValidImageUrl(string src)
    {
        // Skip data URLs (both base64 and SVG)
        if (src.StartsWith("data:", StringComparison.Ordinal))
        {
            return false;
        }

        // Skip empty or invalid URLs
        if (src.Length == 0 || src.TrimJs().Length == 0)
        {
            return false;
        }

        // Check if it's a valid image URL
        return s_imageUrlPattern.IsMatch(src)
            || src.Contains("image", StringComparison.Ordinal)
            || src.Contains("img", StringComparison.Ordinal)
            || src.Contains("photo", StringComparison.Ordinal);
    }

    // Check if an element or its children contain an image
    private static bool ContainsImage(IElement element) =>
        IsImageElement(element)
        || element.QuerySelectorAll("img, video, picture, source").Length > 0;

    // Check if an element is an image element
    private static bool IsImageElement(IElement element)
    {
        var tagName = element.TagName.ToLowerInvariant();
        return tagName is "img" or "video" or "picture" or "source";
    }

    // Find the main image element in a container
    private static IElement? FindMainImage(IElement element)
    {
        // If element itself is an image, return it
        if (IsImageElement(element))
        {
            return element;
        }

        // Look for picture elements first - they often contain the highest quality images
        var pictureElements = element.QuerySelectorAll("picture");
        if (pictureElements.Length > 0)
        {
            // For picture elements, we want to return the picture itself
            // so we can process all its sources
            return pictureElements[0];
        }

        // Look for img elements next, but skip placeholder images
        var imgElements = element.QuerySelectorAll("img");
        var filteredImgElements = new List<IElement>();
        foreach (var img in imgElements)
        {
            // Skip placeholder images (SVG data URLs, empty alt, etc.)
            var src = img.GetAttribute("src") ?? string.Empty;
            var alt = img.GetAttribute("alt") ?? string.Empty;

            // Skip SVG data URLs (placeholders)
            if (IsSvgDataUrl(src))
            {
                continue;
            }

            // Skip base64 placeholder images
            if (IsBase64Placeholder(src))
            {
                continue;
            }

            // Skip empty alt text (often indicates decorative images)
            // But only if we have other images with alt text
            if (alt.TrimJs().Length == 0 && imgElements.Length > 1)
            {
                continue;
            }

            filteredImgElements.Add(img);
        }

        if (filteredImgElements.Count > 0)
        {
            return filteredImgElements[0];
        }

        // Look for video elements next
        var videoElements = element.QuerySelectorAll("video");
        if (videoElements.Length > 0)
        {
            return videoElements[0];
        }

        // Look for any source elements as a last resort
        var anySourceElements = element.QuerySelectorAll("source");
        if (anySourceElements.Length > 0)
        {
            return anySourceElements[0];
        }

        // If we still haven't found an image, try a more aggressive search
        // This helps with deeply nested structures like Medium articles
        var allImages = element.QuerySelectorAll("img, picture, source, video");
        return allImages.Length > 0 ? allImages[0] : null;
    }

    // Find caption in an element
    private static IElement? FindCaption(IElement element)
    {
        // Check for existing figcaption
        var figcaption = element.QuerySelector("figcaption");
        if (figcaption != null)
        {
            return figcaption;
        }

        // Track found captions to avoid duplicates
        var foundCaptions = new HashSet<string>(StringComparer.Ordinal);

        // Combine selectors for a single query
        var combinedSelector = string.Join(", ", s_captionSelectors);
        foreach (var captionEl in element.QuerySelectorAll(combinedSelector))
        {
            // Skip if this is the image element itself
            if (IsImageElement(captionEl))
            {
                continue;
            }

            // Check if this element has text content
            var textContent = captionEl.TextContent.TrimJs();
            if (textContent.Length > 0 && foundCaptions.Add(textContent))
            {
                return captionEl;
            }
        }

        // Check for alt attribute on image
        var imgElement = element.QuerySelector("img");
        if (imgElement != null && imgElement.HasAttribute("alt"))
        {
            var altText = imgElement.GetAttribute("alt");
            if (!string.IsNullOrEmpty(altText) && altText!.TrimJs().Length > 0)
            {
                // Create a new element for the alt text
                var captionEl = element.Owner!.CreateElement("div");
                captionEl.TextContent = altText;
                return captionEl;
            }
        }

        // Check for sibling elements that might contain captions
        // This is useful for cases where the caption is in a sibling div
        if (element.ParentElement != null)
        {
            foreach (var sibling in element.ParentElement.Children)
            {
                if (ReferenceEquals(sibling, element))
                {
                    continue;
                }

                // Check if the sibling has caption-related classes
                var hasCaptionClass = sibling.ClassList.Any(cls =>
                    cls.Contains("caption", StringComparison.Ordinal)
                    || cls.Contains("credit", StringComparison.Ordinal)
                    || cls.Contains("text", StringComparison.Ordinal)
                    || cls.Contains("description", StringComparison.Ordinal)
                );
                if (hasCaptionClass && sibling.TextContent.TrimJs().Length > 0)
                {
                    return sibling;
                }
            }
        }

        // Look for text elements that follow an image within the same parent
        // This handles cases like <p><img><em>caption</em></p>
        var imgElements = element.QuerySelectorAll("img");
        foreach (var img in imgElements)
        {
            if (img.ParentElement == null)
            {
                continue;
            }

            // Look for text elements that follow the image
            var nextElement = img.NextElementSibling;
            while (nextElement != null)
            {
                // Check if it's a text element (em, strong, span, etc.)
                if (
                    s_followingCaptionTags.Contains(nextElement.TagName)
                    && nextElement.TextContent.TrimJs().Length > 0
                )
                {
                    return nextElement;
                }

                nextElement = nextElement.NextElementSibling;
            }
        }

        // Check for text elements that are children of the same parent as the image
        // This handles cases like <span><img><em>caption</em></span>
        foreach (var img in imgElements)
        {
            var parent = img.ParentElement;
            if (parent == null)
            {
                continue;
            }

            // Get all text elements in the parent
            foreach (var textEl in parent.QuerySelectorAll("em, strong, span, i, b, small, cite"))
            {
                // Skip if this is the image itself
                if (ReferenceEquals(textEl, img))
                {
                    continue;
                }

                if (textEl.TextContent.TrimJs().Length > 0)
                {
                    return textEl;
                }
            }
        }

        return null;
    }

    // Extract unique caption content to avoid duplication
    private static string ExtractUniqueCaptionContent(IElement caption)
    {
        // Get all text nodes and elements with text content
        var textNodes = new List<string>();
        var processedTexts = new HashSet<string>(StringComparer.Ordinal);

        void ProcessNode(INode node)
        {
            if (node.NodeType == NodeType.Text)
            {
                var text = (node.TextContent ?? string.Empty).TrimJs();
                if (text.Length > 0 && processedTexts.Add(text))
                {
                    textNodes.Add(text);
                }
            }
            else if (node.NodeType == NodeType.Element)
            {
                // Process child nodes
                foreach (var child in node.ChildNodes)
                {
                    ProcessNode(child);
                }
            }
        }

        // Process all child nodes
        foreach (var child in caption.ChildNodes)
        {
            ProcessNode(child);
        }

        // If we found unique text nodes, use them
        if (textNodes.Count > 0)
        {
            return string.Join(" ", textNodes);
        }

        // Otherwise, just use the inner HTML but try to clean it up
        return caption.InnerHtml;
    }

    // Check if a caption is meaningful enough to warrant a figure element
    private static bool HasMeaningfulCaption(IElement caption)
    {
        // Get the text content
        var textContent = caption.TextContent.TrimJs();

        // If it's just a URL or very short, it's not meaningful
        if (
            textContent.Length < 10
            || textContent.StartsWith("http://", StringComparison.Ordinal)
            || textContent.StartsWith("https://", StringComparison.Ordinal)
        )
        {
            return false;
        }

        // Check if it's just a filename or path
        if (s_filenamePattern.IsMatch(textContent))
        {
            return false;
        }

        // Check if it's just a number or date
        return !(s_digitsPattern.IsMatch(textContent) || s_datePattern.IsMatch(textContent));
    }

    // Process an image element
    private static IElement ProcessImageElement(IElement element, IDocument doc)
    {
        var tagName = element.TagName.ToLowerInvariant();

        // Handle different types of image elements
        switch (tagName)
        {
            case "img":
                return ProcessImgElement(element, doc);
            case "picture":
                // The picture rule modifies the img inside the picture and returns the picture itself.
                // If it receives a picture element processed by the picture rule, it extracts the img inside.
                var imgInside = element.QuerySelector("img");
                return imgInside != null
                    ? ProcessImgElement(imgInside, doc)
                    : (IElement)element.Clone(true);
            case "source":
                return ProcessSourceElement(element, doc);
            default:
                // Default case: return a clone
                return (IElement)element.Clone(true);
        }
    }

    // Process an img element
    private static IElement ProcessImgElement(IElement element, IDocument doc)
    {
        // For img elements, check if it's a placeholder
        var src = element.GetAttribute("src") ?? string.Empty;
        if (IsBase64Placeholder(src) || IsSvgDataUrl(src))
        {
            // Try to find a better image in the parent
            var parent = element.ParentElement;
            if (parent != null)
            {
                // Look for source elements with data-srcset
                var filteredSources = parent
                    .QuerySelectorAll("source")
                    .Where(source => !string.IsNullOrEmpty(source.GetAttribute("data-srcset")))
                    .ToList();
                if (filteredSources.Count > 0)
                {
                    // Create a new img element with the data-src
                    var newImg = doc.CreateElement("img");
                    var dataSrc = element.GetAttribute("data-src");
                    if (!string.IsNullOrEmpty(dataSrc) && !IsSvgDataUrl(dataSrc!))
                    {
                        newImg.SetAttribute("src", dataSrc);
                    }

                    // Copy other attributes
                    CopyAttributesExcept(element, newImg, ["src"]);
                    return newImg;
                }
            }
        }

        // Return a clone of the img element
        return (IElement)element.Clone(true);
    }

    // Process a source element
    private static IElement ProcessSourceElement(IElement element, IDocument doc)
    {
        // For source elements, create a new img element
        var newImg = doc.CreateElement("img");

        // Get the srcset from the source
        var srcset = element.GetAttribute("srcset");
        if (!string.IsNullOrEmpty(srcset))
        {
            ApplySrcsetToImage(srcset!, newImg);
        }

        // Try to find a related img element to copy other attributes
        var parent = element.ParentElement;
        if (parent != null)
        {
            var filteredImgElements = parent
                .QuerySelectorAll("img")
                .Where(img =>
                {
                    var src = img.GetAttribute("src") ?? string.Empty;
                    return !IsBase64Placeholder(src) && !IsSvgDataUrl(src) && src.Length != 0;
                })
                .ToList();
            if (filteredImgElements.Count > 0)
            {
                CopyAttributesExcept(filteredImgElements[0], newImg, ["src", "srcset"]);

                // If we still don't have a valid src, use the img's src
                if (
                    !newImg.HasAttribute("src")
                    || !IsValidImageUrl(newImg.GetAttribute("src") ?? string.Empty)
                )
                {
                    var imgSrc = filteredImgElements[0].GetAttribute("src");
                    if (!string.IsNullOrEmpty(imgSrc) && IsValidImageUrl(imgSrc!))
                    {
                        newImg.SetAttribute("src", imgSrc);
                    }
                }
            }
            else
            {
                // If no good img found, look for one with data-src
                var dataSrcImg = parent.QuerySelector("img[data-src]");
                if (dataSrcImg != null)
                {
                    CopyAttributesExcept(dataSrcImg, newImg, ["src", "srcset"]);

                    // If we still don't have a valid src, use the data-src
                    if (
                        !newImg.HasAttribute("src")
                        || !IsValidImageUrl(newImg.GetAttribute("src") ?? string.Empty)
                    )
                    {
                        var dataSrc = dataSrcImg.GetAttribute("data-src");
                        if (!string.IsNullOrEmpty(dataSrc) && IsValidImageUrl(dataSrc!))
                        {
                            newImg.SetAttribute("src", dataSrc);
                        }
                    }
                }
            }
        }

        return newImg;
    }

    // Extract the first URL from a srcset attribute.
    // Handles URLs that contain commas (e.g., Substack CDN URLs like
    // https://substackcdn.com/image/fetch/$s_!YemM!,w_424,c_limit,f_webp/...)
    // by parsing based on width/density descriptors rather than splitting on commas.
    private static string? ExtractFirstUrlFromSrcset(string srcset)
    {
        if (srcset.TrimJs().Length == 0)
        {
            return null;
        }

        var trimmed = srcset.TrimJs();

        // Match srcset entries by finding URL + descriptor pairs.
        // Each entry ends with a width descriptor (e.g., "424w") or density descriptor (e.g., "2x").
        // The URL is everything before the whitespace that precedes the descriptor.
        var lastIndex = 0;
        var match = s_srcsetEntryPattern.Match(trimmed);
        while (match.Success)
        {
            // Extract URL from this entry, trimming any leading comma+whitespace from previous entry
            var url = match.Groups[1].Value.TrimJs();
            if (lastIndex > 0)
            {
                // Remove leading comma separator from previous entry
                url = s_leadingComma.Replace(url, string.Empty);
            }

            lastIndex = match.Index + match.Length;
            if (url.Length > 0 && !IsSvgDataUrl(url))
            {
                return url;
            }

            match = match.NextMatch();
        }

        // Fallback: try extracting URL before first whitespace (for srcset with single entry and no descriptor)
        var urlMatch = s_urlPattern.Match(trimmed);
        if (
            urlMatch.Success
            && urlMatch.Groups[1].Value.Length > 0
            && !IsSvgDataUrl(urlMatch.Groups[1].Value)
        )
        {
            return urlMatch.Groups[1].Value;
        }

        return null;
    }

    // Select the best source element from a list of sources based on media queries and srcset values
    private static IElement? SelectBestSource(IEnumerable<IElement> sourceCollection)
    {
        var sources = sourceCollection.ToList();
        if (sources.Count == 0)
        {
            return null;
        }

        // If only one source, return it
        if (sources.Count == 1)
        {
            return sources[0];
        }

        // First, try to find a source without media queries (default)
        foreach (var source in sources)
        {
            if (!source.HasAttribute("media"))
            {
                return source;
            }
        }

        // If no default source, try to find the highest resolution source
        // by analyzing the srcset values
        IElement? bestSource = null;
        double maxResolution = 0;
        foreach (var source in sources)
        {
            var srcset = source.GetAttribute("srcset");
            if (string.IsNullOrEmpty(srcset))
            {
                continue;
            }

            // Extract width and DPR from srcset
            var widthMatch = s_widthPattern.Match(srcset!);
            var dprMatch = s_dprPattern.Match(srcset!);
            if (widthMatch.Success && widthMatch.Groups[1].Length > 0)
            {
                var width = double.Parse(widthMatch.Groups[1].Value, CultureInfo.InvariantCulture);
                var dpr = dprMatch.Success
                    ? double.Parse(dprMatch.Groups[1].Value, CultureInfo.InvariantCulture)
                    : 1;

                // Calculate effective resolution (width * DPR)
                var resolution = width * dpr;
                if (resolution > maxResolution)
                {
                    maxResolution = resolution;
                    bestSource = source;
                }
            }
        }

        // If we found a source with resolution, return it; otherwise return the first source
        return bestSource ?? sources[0];
    }

    // Maps to transferContent in utils/dom.ts: moves all child nodes from source to target.
    private static void TransferContent(INode source, INode target)
    {
        foreach (var child in target.ChildNodes.ToList())
        {
            target.RemoveChild(child);
        }

        foreach (var child in source.ChildNodes.ToList())
        {
            target.AppendChild(child);
        }
    }

    // Maps to parseHTML in utils/dom.ts.
    private static IDocumentFragment ParseHtml(IDocument doc, string html)
    {
        var fragment = doc.CreateDocumentFragment();
        if (html.Length == 0)
        {
            return fragment;
        }

        var div = doc.CreateElement("div");
        div.InnerHtml = html;
        foreach (var child in div.ChildNodes.ToList())
        {
            fragment.AppendChild(child);
        }

        return fragment;
    }
}
