// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using AngleSharp.Dom;

namespace Defuddle;

/// <summary>Extracts an X article. Maps to <c>XArticleExtractor</c> in <c>defuddle/src/extractors/x-article.ts</c>.</summary>
internal sealed class XArticleExtractor : BaseExtractor
{
    private const string ArticleReadView = "[data-testid=\"twitterArticleReadView\"]";
    private const string ArticleContainer = "[data-testid=\"twitterArticleRichTextView\"]";
    private const string Title = "[data-testid=\"twitter-article-title\"]";
    private const string Author = "[itemprop=\"author\"]";
    private const string AuthorName = "meta[itemprop=\"name\"]";
    private const string AuthorHandle = "meta[itemprop=\"additionalName\"]";
    private const string Images = "[data-testid=\"tweetPhoto\"] img";
    private const string DraftParagraphs = ".longform-unstyled, .public-DraftStyleDefault-block";
    private const string BoldSpans = "span[style*=\"font-weight: bold\"]";
    private const string DraftAttributes = "[data-offset-key]";
    private const string EmbeddedTweet = "[data-testid=\"simpleTweet\"]";
    private const string TweetText = "[data-testid=\"tweetText\"]";
    private const string UserName = "[data-testid=\"User-Name\"]";
    private const string CodeBlock = "[data-testid=\"markdown-code-block\"]";

    private static readonly Regex s_authorFromUrl = new(
        @"/([a-zA-Z0-9_][a-zA-Z0-9_]{0,14})/(article|status)/[0-9]+",
        RegexOptions.None,
        TimeSpan.FromSeconds(2)
    );
    private static readonly Regex s_authorFromOgTitle = new(
        @"^(?:\([0-9]+\)\s+)?([^\n\r\u2028\u2029]+?)\s+on\s+X\s*:",
        RegexOptions.None,
        TimeSpan.FromSeconds(2)
    );
    private static readonly Regex s_articleId = new(
        @"article/([0-9]+)",
        RegexOptions.None,
        TimeSpan.FromSeconds(2)
    );
    private static readonly Regex s_languageClass = new(
        @"language-([A-Za-z0-9_]+)",
        RegexOptions.None,
        TimeSpan.FromSeconds(2)
    );

    // The characters of the JavaScript \s class.
    private static readonly Regex s_whitespace = new(
        @"[\s\uFEFF-[\u0085]]+",
        RegexOptions.None,
        TimeSpan.FromSeconds(2)
    );
    private static readonly Regex s_nameParam = new(
        @"&name=[A-Za-z0-9_]+",
        RegexOptions.None,
        TimeSpan.FromSeconds(2)
    );

    private readonly IElement? _articleContainer;

    public XArticleExtractor(
        IDocument document,
        string url,
        IReadOnlyList<JsonNode?>? schemaOrgData,
        ExtractorOptions? options
    )
        : base(document, url, schemaOrgData, options)
    {
        _articleContainer = document.QuerySelector(ArticleContainer);
    }

    public override bool CanExtract() => _articleContainer != null;

    public override ExtractorResult Extract()
    {
        var title = ExtractTitle();
        var author = ExtractAuthor();
        var contentHtml = ExtractContent();
        var description = CreateDescription();

        return new ExtractorResult
        {
            Content = contentHtml,
            ContentHtml = contentHtml,
            ExtractedContent = new Dictionary<string, string> { ["articleId"] = GetArticleId() },
            Variables = new Dictionary<string, string>
            {
                ["title"] = title,
                ["author"] = author,
                ["site"] = "X (Twitter)",
                ["description"] = description,
            },
        };
    }

    private string ExtractTitle()
    {
        var text = Document.QuerySelector(Title)?.TextContent.TrimJs();
        return string.IsNullOrEmpty(text) ? "Untitled X Article" : text!;
    }

    private string ExtractAuthor()
    {
        var authorContainer = Document.QuerySelector(Author);
        if (authorContainer == null)
        {
            return GetAuthorFromUrl();
        }

        var name = authorContainer.QuerySelector(AuthorName)?.GetAttribute("content");
        var handle = authorContainer.QuerySelector(AuthorHandle)?.GetAttribute("content");
        if (!string.IsNullOrEmpty(name) && !string.IsNullOrEmpty(handle))
        {
            return $"{name} (@{handle})";
        }

        if (!string.IsNullOrEmpty(name))
        {
            return name!;
        }

        return !string.IsNullOrEmpty(handle) ? handle! : GetAuthorFromUrl();
    }

    private string GetAuthorFromUrl()
    {
        // match username before /article/ or /status/, excluding system paths like /i/
        var match = s_authorFromUrl.Match(Url);
        return match.Success ? $"@{match.Groups[1].Value}" : GetAuthorFromOgTitle();
    }

    private string GetAuthorFromOgTitle()
    {
        var ogTitle = Document.QuerySelector("meta[property=\"og:title\"]")?.GetAttribute("content")
            ?? string.Empty;

        // Match patterns like "(4) Heinrich on X: ..." or "Heinrich on X: ..."
        var match = s_authorFromOgTitle.Match(ogTitle);
        return match.Success ? match.Groups[1].Value.TrimJs() : "Unknown";
    }

    private string GetArticleId()
    {
        var match = s_articleId.Match(Url);
        return match.Success ? match.Groups[1].Value : string.Empty;
    }

    private string ExtractContent()
    {
        if (_articleContainer == null)
        {
            return string.Empty;
        }

        var clone = (IElement)_articleContainer.Clone(true);
        CleanContent(clone);

        var headerImage = ExtractHeaderImage();
        return $"<article class=\"x-article\">{headerImage}{DefuddleDom.SerializeHtml(clone)}</article>";
    }

    private string ExtractHeaderImage()
    {
        var readView = Document.QuerySelector(ArticleReadView);
        var headerPhoto = readView?.QuerySelector(Images);
        if (headerPhoto == null || _articleContainer!.Contains(headerPhoto))
        {
            return string.Empty;
        }

        var src = headerPhoto.GetAttribute("src");
        if (string.IsNullOrEmpty(src))
        {
            return string.Empty;
        }

        var alt = s_whitespace
            .Replace(headerPhoto.GetAttribute("alt") ?? string.Empty, " ")
            .TrimJs();
        if (alt.Length == 0)
        {
            alt = "Image";
        }

        return $"<img src=\"{DefuddleDom.EscapeHtml(UpgradeImageSrc(src!))}\" alt=\"{DefuddleDom.EscapeHtml(alt)}\">";
    }

    private void CleanContent(IElement container)
    {
        var ownerDoc = container.Owner ?? Document;

        // convert complex elements first (before other transformations)
        ConvertEmbeddedTweets(container, ownerDoc);
        ConvertCodeBlocks(container, ownerDoc);
        ConvertHeaders(container, ownerDoc);
        UnwrapLinkedImages(container, ownerDoc);
        UpgradeImageQuality(container);

        // convert bold spans BEFORE paragraphs so formatting is preserved
        ConvertBoldSpans(container, ownerDoc);
        ConvertDraftParagraphs(container, ownerDoc);
        RemoveDraftAttributes(container);
        RepairSurrogatePairs(container, ownerDoc);
    }

    private static void ConvertEmbeddedTweets(IElement container, IDocument ownerDoc)
    {
        foreach (var tweet in container.QuerySelectorAll(EmbeddedTweet).ToList())
        {
            var blockquote = ownerDoc.CreateElement("blockquote");
            blockquote.ClassName = "embedded-tweet";

            // extract author info
            var authorLinks = tweet.QuerySelector(UserName)?.QuerySelectorAll("a").ToList();
            var fullName = authorLinks?.ElementAtOrDefault(0)?.TextContent.TrimJs() ?? string.Empty;
            var handle = authorLinks?.ElementAtOrDefault(1)?.TextContent.TrimJs() ?? string.Empty;

            // extract tweet text
            var tweetText = tweet.QuerySelector(TweetText)?.TextContent.TrimJs() ?? string.Empty;

            // build clean blockquote content
            if (fullName.Length > 0 || handle.Length > 0)
            {
                var cite = ownerDoc.CreateElement("cite");
                cite.TextContent = handle.Length > 0 ? $"{fullName} {handle}" : fullName;
                blockquote.AppendChild(cite);
            }

            if (tweetText.Length > 0)
            {
                var p = ownerDoc.CreateElement("p");
                p.TextContent = tweetText;
                blockquote.AppendChild(p);
            }

            tweet.Replace(blockquote);
        }
    }

    private static void ConvertCodeBlocks(IElement container, IDocument ownerDoc)
    {
        foreach (var block in container.QuerySelectorAll(CodeBlock).ToList())
        {
            var pre = block.QuerySelector("pre");
            var code = block.QuerySelector("code");
            if (pre == null || code == null)
            {
                continue;
            }

            // extract language from class (e.g., "language-bash") or from span
            string language;
            var langClass = s_languageClass.Match(code.ClassName ?? string.Empty);
            if (langClass.Success)
            {
                language = langClass.Groups[1].Value;
            }
            else
            {
                // fallback: look for language label in the block header
                language = block.QuerySelector("span")?.TextContent.TrimJs() ?? string.Empty;
            }

            // create clean pre/code structure
            var newPre = ownerDoc.CreateElement("pre");
            var newCode = ownerDoc.CreateElement("code");
            if (language.Length > 0)
            {
                newCode.SetAttribute("data-lang", language);
                newCode.ClassName = $"language-{language}";
            }

            newCode.TextContent = code.TextContent;
            newPre.AppendChild(newCode);

            // replace the entire block container
            block.Replace(newPre);
        }
    }

    private static void ConvertHeaders(IElement container, IDocument ownerDoc)
    {
        // X articles use h2/h3 elements but content may be nested in spans/divs
        foreach (var header in container.QuerySelectorAll("h1, h2, h3, h4, h5, h6").ToList())
        {
            var text = header.TextContent.TrimJs();
            if (text.Length == 0)
            {
                continue;
            }

            var newHeader = ownerDoc.CreateElement(header.LocalName);
            newHeader.TextContent = text;
            header.Replace(newHeader);
        }
    }

    private void UnwrapLinkedImages(IElement container, IDocument ownerDoc)
    {
        foreach (var img in container.QuerySelectorAll(Images).ToList())
        {
            var anchor = img.Closest("a");
            if (anchor == null || !container.Contains(anchor))
            {
                continue;
            }

            var src = img.GetAttribute("src") ?? string.Empty;
            var alt = s_whitespace.Replace(img.GetAttribute("alt") ?? string.Empty, " ").TrimJs();
            if (alt.Length == 0)
            {
                alt = "Image";
            }

            var cleanImg = ownerDoc.CreateElement("img");
            cleanImg.SetAttribute("src", UpgradeImageSrc(src));
            cleanImg.SetAttribute("alt", alt);
            anchor.Replace(cleanImg);
        }
    }

    private void UpgradeImageQuality(IElement container)
    {
        foreach (var img in container.QuerySelectorAll(Images))
        {
            var src = img.GetAttribute("src");
            if (string.IsNullOrEmpty(src))
            {
                continue;
            }

            img.SetAttribute("src", UpgradeImageSrc(src!));
        }
    }

    private static string UpgradeImageSrc(string src)
    {
        if (src.Contains("&name=", StringComparison.Ordinal))
        {
            return s_nameParam.Replace(src, "&name=large", 1);
        }

        if (src.IndexOf('?') >= 0)
        {
            return $"{src}&name=large";
        }

        return $"{src}?name=large";
    }

    private static void ConvertDraftParagraphs(IElement container, IDocument ownerDoc)
    {
        foreach (var div in container.QuerySelectorAll(DraftParagraphs).ToList())
        {
            var p = ownerDoc.CreateElement("p");

            // preserve formatting (strong, links, code) by processing children
            void ProcessNode(INode node)
            {
                if (node.NodeType == NodeType.Text)
                {
                    p.AppendChild(ownerDoc.CreateTextNode(node.TextContent));
                }
                else if (node is IElement el)
                {
                    switch (el.LocalName)
                    {
                        case "strong":
                            var strong = ownerDoc.CreateElement("strong");
                            strong.TextContent = el.TextContent;
                            p.AppendChild(strong);
                            break;
                        case "a":
                            var link = ownerDoc.CreateElement("a");
                            link.SetAttribute("href", el.GetAttribute("href") ?? string.Empty);
                            link.TextContent = el.TextContent;
                            p.AppendChild(link);
                            break;
                        case "code":
                            var code = ownerDoc.CreateElement("code");
                            code.TextContent = el.TextContent;
                            p.AppendChild(code);
                            break;
                        default:
                            // recurse into other elements (spans, divs, etc.)
                            foreach (var child in el.ChildNodes.ToList())
                            {
                                ProcessNode(child);
                            }

                            break;
                    }
                }
            }

            foreach (var child in div.ChildNodes.ToList())
            {
                ProcessNode(child);
            }

            div.Replace(p);
        }
    }

    private static void ConvertBoldSpans(IElement container, IDocument ownerDoc)
    {
        foreach (var span in container.QuerySelectorAll(BoldSpans).ToList())
        {
            var strong = ownerDoc.CreateElement("strong");
            strong.TextContent = span.TextContent;
            span.Replace(strong);
        }
    }

    private static void RemoveDraftAttributes(IElement container)
    {
        foreach (var el in container.QuerySelectorAll(DraftAttributes))
        {
            el.RemoveAttribute("data-offset-key");
        }
    }

    private static void RepairSurrogatePairs(IElement container, IDocument ownerDoc)
    {
        var walker = ownerDoc.CreateTreeWalker(container, FilterSettings.Text);
        INode? prev = null;
        INode? node;
        while ((node = walker.ToNext()) != null)
        {
            var curr = node;
            if (prev != null)
            {
                var prevText = prev.TextContent;
                var currText = curr.TextContent;
                if (prevText.Length > 0 && currText.Length > 0)
                {
                    var lastCode = prevText[prevText.Length - 1];
                    var firstCode = currText[0];

                    // high surrogate followed by low surrogate across a node boundary
                    if (char.IsHighSurrogate(lastCode) && char.IsLowSurrogate(firstCode))
                    {
                        prev.TextContent = prevText.Substring(0, prevText.Length - 1);
                        curr.TextContent = prevText.Substring(prevText.Length - 1) + currText;
                    }
                }
            }

            prev = curr;
        }
    }

    private string CreateDescription()
    {
        var text = _articleContainer?.TextContent.TrimJs() ?? string.Empty;
        return (text.Length > 140 ? text.Substring(0, 140) : text)
            + (text.Length > 140 ? "..." : string.Empty);
    }
}
