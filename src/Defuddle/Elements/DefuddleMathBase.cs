// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using AngleSharp.Dom;

namespace Defuddle;

/// <summary>The MathML of a math element, its LaTeX and its display mode. Maps to <c>MathData</c>.</summary>
internal sealed record MathData(string Mathml, string? Latex, bool IsBlock);

/// <summary>Converts LaTeX to a MathML element, or returns null. Maps to <c>LatexToMathML</c>.</summary>
internal delegate IElement? LatexToMathML(string latex, bool isBlock, IDocument doc);

/// <summary>Math detection and standardization shared by the builds. Maps to <c>defuddle/src/elements/math.base.ts</c>.</summary>
internal static class DefuddleMathBase
{
    private static readonly TimeSpan s_timeout = TimeSpan.FromSeconds(2);

    // Invisible operators (function application, invisible times/separator) carry no LaTeX and are dropped.
    private static readonly Regex s_invisibleMathChars = new(
        "[⁡⁢⁣⁤]",
        RegexOptions.None,
        s_timeout
    );

    // Leaf token elements: their content is the (normalized) glyph text.
    private static readonly HashSet<string> s_mjxTokenTags = new(StringComparer.Ordinal)
    {
        "mi",
        "mo",
        "mn",
        "mtext",
        "ms",
        "mspace",
        "mglyph",
    };

    // Structural containers that map name-for-name and pass children through.
    private static readonly HashSet<string> s_mjxStructuralTags = new(StringComparer.Ordinal)
    {
        "mrow",
        "mstyle",
        "mpadded",
        "mphantom",
        "menclose",
        "merror",
        "mtable",
        "mtr",
        "mtd",
        "mlabeledtr",
    };

    // Layout-only artifacts that carry no math meaning.
    private static readonly HashSet<string> s_mjxDropTags = new(StringComparer.Ordinal)
    {
        "mjx-nstrut",
        "mjx-dstrut",
        "mjx-strut",
        "mjx-line",
        "mjx-spacer",
        "mjx-break",
        "mjx-mark",
    };

    /// <summary>Cheap presence check before running the full <see cref="MathSelectors"/> scan. Maps to <c>mathFastCheck</c>.</summary>
    public const string MathFastCheck =
        "math, mjx-container, .MathJax, .katex, img.latex, [data-math], [data-latex], script[type^=\"math/\"]";

    /// <summary>Shared selector for math elements. Maps to <c>mathSelectors</c>.</summary>
    public static readonly string MathSelectors = string.Join(
        ",",
        // WordPress LaTeX images
        "img.latex[src*=\"latex.php\"]",
        // MathJax elements (v2 and v3)
        "span.MathJax",
        "mjx-container",
        "script[type=\"math/tex\"]",
        "script[type=\"math/tex; mode=display\"]",
        ".MathJax_Preview + script[type=\"math/tex\"]",
        ".MathJax_Display",
        ".MathJax_SVG",
        ".MathJax_MathML",
        // MediaWiki math elements
        ".mwe-math-element",
        ".mwe-math-fallback-image-inline",
        ".mwe-math-fallback-image-display",
        ".mwe-math-mathml-inline",
        ".mwe-math-mathml-display",
        // KaTeX elements
        ".katex",
        ".katex-display",
        ".katex-mathml",
        ".katex-html",
        "[data-katex]",
        "script[type=\"math/katex\"]",
        // Generic math elements and other formats
        "math",
        "[data-math]",
        "[data-latex]",
        "[data-tex]",
        "script[type^=\"math/\"]",
        "annotation[encoding=\"application/x-tex\"]"
    );

    // Named query parameters used by LaTeX rendering services. latex/tex/eq/math = generic; chl = Google Charts.
    private static readonly Regex[] s_latexParamRegexes = new[]
    {
        "latex",
        "chl",
        "tex",
        "eq",
        "math",
    }
        .Select(param => new Regex($"[?&]{param}=([^&#]+)", RegexOptions.IgnoreCase, s_timeout))
        .ToArray();

    /// <summary>Matches a LaTeX command. Maps to <c>LOOKS_LIKE_LATEX_RE</c>.</summary>
    public static readonly Regex LooksLikeLatexRe = new(
        @"\\[a-zA-Z]{2,}",
        RegexOptions.None,
        s_timeout
    );

    private static readonly Regex s_queryRe = new(@"\?([^#]+)", RegexOptions.None, s_timeout);

    private static readonly Regex s_encodedBackslashRe = new(
        "%5[Cc]",
        RegexOptions.None,
        s_timeout
    );

    private static readonly Regex s_wordPressLatexRe = new(
        @"latex\.php\?latex=([^&]+)",
        RegexOptions.None,
        s_timeout
    );

    private static readonly Regex s_mathLibraryConfigRe = new(
        @"MathJax\s*[.=]",
        RegexOptions.None,
        s_timeout
    );

    private static readonly Regex s_katexRe = new("katex", RegexOptions.IgnoreCase, s_timeout);

    // Combined regex for LaTeX delimiters. Ordered so longer/greedier delimiters match first: $$…$$, \[…\], $…$, \(…\).
    // The $…$ branch of the combined regex. The lazy branches are scanned by MatchLatexDelimiters so that unclosed
    // delimiters stay linear.
    private static readonly Regex s_latexDollarRe = new(
        @"\G\$([^\s$][^$]*[^\s$]|[^\s$])\$",
        RegexOptions.None,
        s_timeout
    );

    private static readonly Regex s_latexCmdRe = new(@"\\[a-zA-Z]", RegexOptions.None, s_timeout);

    private static readonly Regex s_latexStructRe = new(@"[_^{}]", RegexOptions.None, s_timeout);

    private static readonly HashSet<string> s_rawLatexSkipTags = new(StringComparer.Ordinal)
    {
        "PRE",
        "CODE",
        "SCRIPT",
        "STYLE",
        "MATH",
        "SVG",
        "TEXTAREA",
    };

    private const string MathScriptCleanupSelector =
        "script[type^=\"math/\"], .MathJax_Preview, script[type=\"text/javascript\"][src*=\"mathjax\"], script[type=\"text/javascript\"][src*=\"katex\"]";

    /// <summary>
    /// Rebuilds a <c>&lt;math&gt;</c> element from a MathJax CHTML <c>mjx-math</c> render tree. Returns null when there is
    /// nothing to recover (for example an unrendered <c>mjx-lazy</c> placeholder). Maps to <c>reconstructMathMLFromMjx</c>.
    /// </summary>
    public static MathData? ReconstructMathMLFromMjx(IElement mjxMath, IDocument doc)
    {
        var math = doc.CreateElement("math");
        math.SetAttribute("xmlns", "http://www.w3.org/1998/Math/MathML");

        foreach (var child in mjxMath.Children.ToArray())
        {
            foreach (var n in ConvertMjxNode(child, doc))
            {
                math.AppendChild(n);
            }
        }

        if (math.ChildNodes.Length == 0)
        {
            return null;
        }

        var isBlock = mjxMath.GetAttribute("display") == "true";
        if (isBlock)
        {
            math.SetAttribute("display", "block");
        }

        return new MathData(math.OuterHtml, null, isBlock);
    }

    /// <summary>Gets the MathML of an element from whichever format the page used. Maps to <c>getMathMLFromElement</c>.</summary>
    public static MathData? GetMathMLFromElement(IElement el)
    {
        // 1. Direct MathML content
        if (LowerName(el) == "math")
        {
            var isBlock = el.GetAttribute("display") == "block";
            return new MathData(
                SerializeNormalizedMathML(el),
                NullIfEmpty(el.GetAttribute("alttext")),
                isBlock
            );
        }

        // 2. MathML in data-mathml attribute
        var mathmlStr = el.GetAttribute("data-mathml");
        if (!string.IsNullOrEmpty(mathmlStr))
        {
            var doc = el.Owner!;
            var fragment = DefuddleDom.ParseHtml(doc, mathmlStr);
            var mathElement = fragment.QuerySelector("math");
            if (mathElement is not null)
            {
                var isBlock = mathElement.GetAttribute("display") == "block";
                return new MathData(
                    SerializeNormalizedMathML(mathElement),
                    NullIfEmpty(mathElement.GetAttribute("alttext")),
                    isBlock
                );
            }
        }

        // 3. MathJax assistive MathML
        var assistiveMmlContainer = el.QuerySelector(".MJX_Assistive_MathML, mjx-assistive-mml");
        if (assistiveMmlContainer is not null)
        {
            var mathElement = assistiveMmlContainer.QuerySelector("math");
            if (mathElement is not null)
            {
                // Check both the math element and container for display mode
                var mathDisplayAttr = mathElement.GetAttribute("display");
                var containerDisplayAttr = assistiveMmlContainer.GetAttribute("display");
                var isBlock = mathDisplayAttr == "block" || containerDisplayAttr == "block";

                return new MathData(
                    SerializeNormalizedMathML(mathElement),
                    NullIfEmpty(mathElement.GetAttribute("alttext")),
                    isBlock
                );
            }
        }

        // 4. KaTeX MathML
        var katexMathml = el.QuerySelector(".katex-mathml math");
        if (katexMathml is not null)
        {
            // We get the LaTeX separately for KaTeX, and determine the display mode from the container.
            return new MathData(SerializeNormalizedMathML(katexMathml), null, false);
        }

        // 5. MathJax v3 CHTML render tree (no assistive MathML / annotation): reconstruct MathML from the mjx-* tree.
        // Unrendered mjx-lazy placeholders have no mjx-math and fall through to null (the formula is simply dropped).
        var mjxMath = LowerName(el) == "mjx-math" ? el : el.QuerySelector("mjx-math");
        if (mjxMath is not null)
        {
            var reconstructed = ReconstructMathMLFromMjx(mjxMath, el.Owner!);
            if (reconstructed is not null)
            {
                return reconstructed;
            }
        }

        return null;
    }

    /// <summary>Gets the LaTeX of an element without converting MathML. Maps to <c>getBasicLatexFromElement</c>.</summary>
    public static string? GetBasicLatexFromElement(IElement el)
    {
        // Direct data-latex attribute
        var dataLatex = el.GetAttribute("data-latex");
        if (!string.IsNullOrEmpty(dataLatex))
        {
            return dataLatex;
        }

        var dataMath = el.GetAttribute("data-math");
        if (!string.IsNullOrEmpty(dataMath))
        {
            return dataMath;
        }

        var parentDataEntry =
            el.ParentElement?.ClassList.Contains("hurmet-tex") == true
                ? el.ParentElement.GetAttribute("data-entry")
                : null;
        if (!string.IsNullOrEmpty(parentDataEntry))
        {
            return parentDataEntry;
        }

        // WordPress LaTeX images
        if (LowerName(el) == "img" && el.ClassList.Contains("latex"))
        {
            // Try alt text first as it's cleaner
            var altLatex = el.GetAttribute("alt");
            if (!string.IsNullOrEmpty(altLatex))
            {
                return altLatex;
            }

            // Fallback to extracting from URL
            var src = el.GetAttribute("src");
            if (!string.IsNullOrEmpty(src))
            {
                var match = s_wordPressLatexRe.Match(src);
                if (match.Success)
                {
                    return DecodeUriComponent(match.Groups[1].Value)
                        .Replace('+', ' ') // Replace + with spaces
                        .Replace("%5C", "\\"); // Fix escaped backslashes
                }
            }
        }

        // LaTeX in annotation
        var annotation = el.QuerySelector("annotation[encoding=\"application/x-tex\"]");
        if (!string.IsNullOrEmpty(annotation?.TextContent))
        {
            return annotation!.TextContent.Trim();
        }

        // KaTeX formats
        if (el.Matches(".katex"))
        {
            var katexAnnotation = el.QuerySelector(
                ".katex-mathml annotation[encoding=\"application/x-tex\"]"
            );
            if (!string.IsNullOrEmpty(katexAnnotation?.TextContent))
            {
                return katexAnnotation!.TextContent.Trim();
            }
        }

        // MathJax scripts
        if (
            el.Matches("script[type=\"math/tex\"]")
            || el.Matches("script[type=\"math/tex; mode=display\"]")
        )
        {
            return NullIfEmpty(el.TextContent?.Trim());
        }

        // Check for sibling script element
        if (el.ParentElement is not null)
        {
            var siblingScript = el.ParentElement.QuerySelector(
                "script[type=\"math/tex\"], script[type=\"math/tex; mode=display\"]"
            );
            if (siblingScript is not null)
            {
                return NullIfEmpty(siblingScript.TextContent?.Trim());
            }
        }

        // For <math> elements, textContent gives clean Unicode (e.g. "f′", "a~"). Only safe for <math>: other containers
        // (mjx-container, .katex) have garbage textContent.
        if (LowerName(el) == "math" && !string.IsNullOrEmpty(el.TextContent?.Trim()))
        {
            return el.TextContent.Trim();
        }

        // Fallback to alt text only
        return NullIfEmpty(el.GetAttribute("alt"));
    }

    /// <summary>Checks whether a math element is displayed as a block. Maps to <c>isBlockDisplay</c>.</summary>
    public static bool IsBlockDisplay(IElement el)
    {
        // Check explicit display attribute
        if (el.GetAttribute("display") == "block")
        {
            return true;
        }

        // Check common class names
        var classNames = ContentScorer.GetClassName(el).ToLowerInvariant();
        if (classNames.Contains("display") || classNames.Contains("block"))
        {
            return true;
        }

        // Check container classes
        if (el.Closest(".katex-display, .MathJax_Display, [data-display=\"block\"]") is not null)
        {
            return true;
        }

        // Check if preceded by block element
        if (
            DefuddleDom.PreviousElementSibling(el) is { } prevElement
            && LowerName(prevElement) == "p"
        )
        {
            return true;
        }

        // Check specific formats
        if (el.Matches(".mwe-math-fallback-image-display"))
        {
            return true;
        }

        // Check KaTeX display mode
        if (el.Matches(".katex"))
        {
            // KaTeX elements are inline by default. Only block if explicitly marked as display.
            return el.Closest(".katex-display") is not null;
        }

        // Check MathJax v3 display attribute
        if (el.HasAttribute("display"))
        {
            return el.GetAttribute("display") == "true";
        }

        // Check MathJax script display attribute
        if (el.Matches("script[type=\"math/tex; mode=display\"]"))
        {
            return true;
        }

        // Check parent container display attribute
        var parentContainer = el.Closest("[display]");
        if (parentContainer is not null)
        {
            return parentContainer.GetAttribute("display") == "true";
        }

        return false;
    }

    /// <summary>
    /// Extracts LaTeX from an image src URL by detecting URL-encoded LaTeX commands. Works with any LaTeX rendering service
    /// without hardcoding domain names. Maps to <c>extractLatexFromImageSrc</c>.
    /// </summary>
    public static string? ExtractLatexFromImageSrc(string src)
    {
        // Try named query parameters
        foreach (var re in s_latexParamRegexes)
        {
            var match = re.Match(src);
            if (match.Success)
            {
                var latex = DecodeLatex(match.Groups[1].Value);
                if (!string.IsNullOrEmpty(latex))
                {
                    return latex;
                }
            }
        }

        // Try the full query string as bare LaTeX (e.g. CodeCogs, mimeTeX)
        var queryMatch = s_queryRe.Match(src);
        if (queryMatch.Success)
        {
            var latex = DecodeLatex(queryMatch.Groups[1].Value);
            if (!string.IsNullOrEmpty(latex))
            {
                return latex;
            }
        }

        // Try URL path segments containing encoded LaTeX
        var queryIndex = src.IndexOf('?');
        var pathPart = queryIndex >= 0 ? src.Substring(0, queryIndex) : src;
        var segments = pathPart.Split('/');
        for (var i = segments.Length - 1; i >= 0; i--)
        {
            if (s_encodedBackslashRe.IsMatch(segments[i]))
            {
                var latex = DecodeLatex(segments[i]);
                if (!string.IsNullOrEmpty(latex))
                {
                    return latex;
                }
            }
        }

        return null;
    }

    /// <summary>
    /// Scans text nodes inside <paramref name="element"/> for raw LaTeX delimiters (<c>$...$</c>, <c>$$...$$</c>,
    /// <c>\(...\)</c>, <c>\[...\]</c>) and wraps each match in a <c>&lt;math&gt;</c> element so the math pipeline can process
    /// them. Only runs when a MathJax or KaTeX script tag is present in the document, to avoid false positives on pages that
    /// use <c>$</c> for currency. Maps to <c>wrapRawLatexDelimiters</c>.
    /// </summary>
    public static void WrapRawLatexDelimiters(IElement element, IDocument doc)
    {
        if (!HasMathLibrary(doc))
        {
            return;
        }

        // Skip if the page already has rendered math elements: the normal math pipeline will handle those.
        if (element.QuerySelector(MathFastCheck) is not null)
        {
            return;
        }

        var textNodes = new List<IText>();
        Walk(element, textNodes);

        foreach (var textNode in textNodes)
        {
            var text = textNode.Data;
            if (!text.Contains('$') && !text.Contains("\\(") && !text.Contains("\\["))
            {
                continue;
            }

            // First pass: collect all valid LaTeX matches (block display TBD)
            var parts = new List<LatexPart>();
            var lastIndex = 0;
            var hasBlockMath = false;

            foreach (var match in MatchLatexDelimiters(text))
            {
                var isBlock = match.Kind is LatexDelimiter.DoubleDollar or LatexDelimiter.Bracket;
                var latex = match.Content.Trim();
                // Backslash delimiters (\[…\], \(…\)) are unambiguous math markers.
                // Dollar delimiters need the heuristic to avoid matching currency.
                var isBackslashDelim = match.Kind is LatexDelimiter.Bracket or LatexDelimiter.Paren;
                if (!isBackslashDelim && !ContainsLatexCommand(latex))
                {
                    continue;
                }

                if (lastIndex < match.Index)
                {
                    parts.Add(
                        new LatexPart(
                            text.Substring(lastIndex, match.Index - lastIndex),
                            null,
                            false
                        )
                    );
                }

                if (isBlock)
                {
                    hasBlockMath = true;
                }

                parts.Add(new LatexPart(null, latex, isBlock));
                lastIndex = match.Index + match.Length;
            }

            if (parts.Count == 0)
            {
                continue;
            }

            if (lastIndex < text.Length)
            {
                parts.Add(new LatexPart(text.Substring(lastIndex), null, false));
            }

            // Determine if $$...$$ should be forced inline: block only when the text node is the sole content of its
            // parent paragraph.
            if (hasBlockMath)
            {
                var hasSurroundingText = parts.Any(p =>
                    p.Text is not null && p.Text.Trim().Length > 0
                );
                var parent = textNode.ParentElement;
                var parentHasOtherContent =
                    parent is not null
                    && parent.ChildNodes.Any(n =>
                        !ReferenceEquals(n, textNode)
                        && ((n is IText t && t.Data.Trim().Length > 0) || n is IElement)
                    );

                if (hasSurroundingText || parentHasOtherContent)
                {
                    foreach (var part in parts)
                    {
                        if (part.Text is null)
                        {
                            part.IsBlock = false;
                        }
                    }
                }
            }

            var frag = doc.CreateDocumentFragment();
            foreach (var part in parts)
            {
                if (part.Text is not null)
                {
                    DefuddleDom.AppendToFragment(frag, doc.CreateTextNode(part.Text));
                }
                else
                {
                    var mathEl = doc.CreateElement("math");
                    mathEl.SetAttribute("xmlns", "http://www.w3.org/1998/Math/MathML");
                    mathEl.SetAttribute("display", part.IsBlock ? "block" : "inline");
                    mathEl.SetAttribute("data-latex", part.Latex!);
                    mathEl.TextContent = part.Latex!;
                    DefuddleDom.AppendToFragment(frag, mathEl);
                }
            }

            textNode.Parent?.ReplaceChild(frag, textNode);
        }
    }

    /// <summary>Creates the clean <c>&lt;math&gt;</c> element of a math element. Maps to <c>createMathElement</c>.</summary>
    public static IElement CreateMathElement(
        MathData? mathData,
        string? latex,
        bool isBlock,
        IDocument doc,
        LatexToMathML? latexToMathML = null
    )
    {
        var cleanMathEl = doc.CreateElement("math");

        cleanMathEl.SetAttribute("xmlns", "http://www.w3.org/1998/Math/MathML");
        cleanMathEl.SetAttribute("display", isBlock ? "block" : "inline");
        cleanMathEl.SetAttribute("data-latex", latex ?? string.Empty);

        // First try to use existing MathML content
        if (!string.IsNullOrEmpty(mathData?.Mathml))
        {
            var fragment = DefuddleDom.ParseHtml(doc, mathData!.Mathml);
            var mathContent = fragment.QuerySelector("math");
            if (mathContent is not null)
            {
                TransferContent(mathContent, cleanMathEl);
            }
        }
        // If no MathML but we have LaTeX, convert it when possible or keep it as text
        else if (!string.IsNullOrEmpty(latex))
        {
            var mathContent = latexToMathML?.Invoke(latex, isBlock, doc);
            if (mathContent is not null)
            {
                TransferContent(mathContent, cleanMathEl);
            }
            else
            {
                cleanMathEl.TextContent = latex;
            }
        }

        return cleanMathEl;
    }

    /// <summary>Creates the math standardization rules from a LaTeX source. Maps to <c>createMathRules</c>.</summary>
    public static IReadOnlyList<ElementStandardizationRule> CreateMathRules(
        Func<IElement, string?> getLatex,
        LatexToMathML? latexToMathML = null
    ) => [new(MathSelectors, "math", (el, doc) =>
            {
                var mathData = GetMathMLFromElement(el);
                var latex = getLatex(el);
                var isBlock = IsBlockDisplay(el);
                // Create nodes in the element's own document; the pipeline passes the original document while
                // standardizing a clone.
                var cleanMathEl = CreateMathElement(
                    mathData,
                    latex,
                    isBlock,
                    el.Owner ?? doc,
                    latexToMathML
                );

                // Clean up any associated math scripts after we've extracted their content. Skip when el itself is a
                // math script: it will be replaced by the caller, and removing siblings here would destroy
                // unprocessed scripts.
                if (el.ParentElement is not null && !el.Matches("script[type^=\"math/\"]"))
                {
                    foreach (
                        var script in el
                            .ParentElement.QuerySelectorAll(MathScriptCleanupSelector)
                            .ToList()
                    )
                    {
                        script.Remove();
                    }
                }

                return cleanMathEl;
            })];

    private static string LowerName(IElement el) => el.LocalName.ToLowerInvariant();

    private static string? NullIfEmpty(string? value) => string.IsNullOrEmpty(value) ? null : value;

    private static string NormalizeMathGlyphs(string s) =>
        s_invisibleMathChars.Replace(NormalizeCompatibility(s), string.Empty);

    // NFKC as JavaScript applies it: a lone surrogate stays as it is. string.Normalize throws on one, and on U+FFFE.
    private static string NormalizeCompatibility(string s)
    {
        var result = new StringBuilder(s.Length);
        var start = 0;
        for (var i = 0; i < s.Length; i++)
        {
            if (char.IsHighSurrogate(s[i]) && i + 1 < s.Length && char.IsLowSurrogate(s[i + 1]))
            {
                i++;
            }
            else if (char.IsSurrogate(s[i]) || s[i] == (char)0xFFFE)
            {
                result.Append(s.Substring(start, i - start).Normalize(NormalizationForm.FormKC));
                result.Append(s[i]);
                start = i + 1;
            }
        }

        return result.Append(s.Substring(start).Normalize(NormalizationForm.FormKC)).ToString();
    }

    private static IElement? DirectChild(IElement node, string tag)
    {
        foreach (var child in node.Children)
        {
            if (LowerName(child) == tag)
            {
                return child;
            }
        }

        return null;
    }

    private static List<INode> FlattenMjxChildren(
        IElement? node,
        IDocument doc,
        IElement? skip = null
    )
    {
        var output = new List<INode>();
        if (node is null)
        {
            return output;
        }

        foreach (var child in node.Children.ToArray())
        {
            if (ReferenceEquals(child, skip))
            {
                continue;
            }

            output.AddRange(ConvertMjxNode(child, doc));
        }

        return output;
    }

    // Collapses a role's parts into a single MathML node (MathML scripts/fractions expect exactly one node per slot);
    // wraps multiples in an mrow.
    private static INode WrapParts(List<INode> parts, IDocument doc)
    {
        if (parts.Count == 1)
        {
            return parts[0];
        }

        var mrow = doc.CreateElement("mrow");
        foreach (var p in parts)
        {
            mrow.AppendChild(p);
        }

        return mrow;
    }

    private static IElement BuildEl(string name, IEnumerable<INode> children, IDocument doc)
    {
        var el = doc.CreateElement(name);
        foreach (var c in children)
        {
            el.AppendChild(c);
        }

        return el;
    }

    private static List<INode> ConvertMjxNode(IElement node, IDocument doc)
    {
        var tag = LowerName(node);

        if (tag == "mjx-c")
        {
            var glyph = NormalizeMathGlyphs(node.TextContent ?? string.Empty);
            return glyph.Length > 0 ? [doc.CreateTextNode(glyph)] : [];
        }

        if (s_mjxDropTags.Contains(tag))
        {
            return [];
        }

        if (!tag.StartsWith("mjx-", StringComparison.Ordinal))
        {
            return [];
        }

        var name = tag.Substring(4); // strip 'mjx-'

        if (s_mjxTokenTags.Contains(name))
        {
            var text = NormalizeMathGlyphs(node.TextContent ?? string.Empty);
            // Drop tokens left empty after stripping invisible operators.
            if (text.Length == 0 && name != "mspace")
            {
                return [];
            }

            var el = doc.CreateElement(name);
            if (text.Length > 0)
            {
                el.TextContent = text;
            }

            return [el];
        }

        if (s_mjxStructuralTags.Contains(name))
        {
            return [BuildEl(name, FlattenMjxChildren(node, doc), doc)];
        }

        switch (name)
        {
            case "mfrac":
            {
                var num = WrapParts(FlattenMjxChildren(node.QuerySelector("mjx-num"), doc), doc);
                var den = WrapParts(FlattenMjxChildren(node.QuerySelector("mjx-den"), doc), doc);
                return [BuildEl("mfrac", [num, den], doc)];
            }
            case "msqrt":
            {
                // The radicand sits in mjx-box; mjx-surd holds the √ glyph (implicit in MathML).
                var box = node.QuerySelector("mjx-box");
                return [BuildEl("msqrt", FlattenMjxChildren(box ?? node, doc), doc)];
            }
            case "msub":
            case "msup":
            {
                var script = DirectChild(node, "mjx-script");
                var baseNode = WrapParts(FlattenMjxChildren(node, doc, script), doc);
                var sup = WrapParts(FlattenMjxChildren(script, doc), doc);
                return [BuildEl(name, [baseNode, sup], doc)];
            }
            case "msubsup":
            {
                var script = DirectChild(node, "mjx-script");
                var baseNode = WrapParts(FlattenMjxChildren(node, doc, script), doc);
                // CHTML stacks the script as [sup, sub] (top→bottom); MathML msubsup expects [base, sub, sup], so the
                // script parts are reversed.
                var parts = FlattenMjxChildren(script, doc);
                var sub =
                    parts.Count > 1 ? parts[parts.Count - 1]
                    : parts.Count == 1 ? parts[0]
                    : doc.CreateElement("mrow");
                var sup = parts.Count > 1 ? parts[0] : doc.CreateElement("mrow");
                return [BuildEl("msubsup", [baseNode, sub, sup], doc)];
            }
            case "munder":
            case "mover":
            case "munderover":
            {
                // CHTML lays limits out as [over?, box[ munder[ base, under? ] ]]; read the role wrappers directly and
                // emit MathML order.
                var baseNode = WrapParts(
                    FlattenMjxChildren(node.QuerySelector("mjx-base"), doc),
                    doc
                );
                var under = node.QuerySelector("mjx-under");
                var over = node.QuerySelector("mjx-over");
                if (name == "munder")
                {
                    return
                    [
                        BuildEl(
                            "munder",
                            [baseNode, WrapParts(FlattenMjxChildren(under, doc), doc)],
                            doc
                        ),
                    ];
                }

                if (name == "mover")
                {
                    return
                    [
                        BuildEl(
                            "mover",
                            [baseNode, WrapParts(FlattenMjxChildren(over, doc), doc)],
                            doc
                        ),
                    ];
                }

                return
                [
                    BuildEl(
                        "munderover",
                        [
                            baseNode,
                            WrapParts(FlattenMjxChildren(under, doc), doc),
                            WrapParts(FlattenMjxChildren(over, doc), doc),
                        ],
                        doc
                    ),
                ];
            }
            default:
                // Layout wrapper (mjx-frac, mjx-num, mjx-box, mjx-script, …): transparent.
                return FlattenMjxChildren(node, doc);
        }
    }

    // Flattens a tagged single equation (\tag{…}) back into an inline expression.
    //
    // MathJax renders `equation \tag{x}` as an <mtable> whose only row is an <mlabeledtr>: the first <mtd> holds the (x)
    // label, the rest holds the equation. MathML Core dropped mlabeledtr, so native MathML renderers can't lay the table
    // out and collapse the whole equation into a vertical stack. It also breaks the MathML→LaTeX conversion, which emits a
    // bogus \begin{matrix} wrapping the label and the equation together.
    //
    // Unwrap the table into the equation content with the label appended on the right, so it renders horizontally
    // everywhere. Multi-row tables (genuine aligned systems) are left untouched.
    private static void FlattenTaggedEquationTables(IElement mathEl)
    {
        var doc = mathEl.Owner;
        if (doc is null)
        {
            return;
        }

        foreach (var table in mathEl.QuerySelectorAll("mtable").ToList())
        {
            var rows = table
                .Children.Where(child => LowerName(child) is "mtr" or "mlabeledtr")
                .ToList();
            if (rows.Count != 1)
            {
                continue;
            }

            var row = rows[0];
            if (LowerName(row) != "mlabeledtr")
            {
                continue;
            }

            var cells = row.Children.Where(child => LowerName(child) == "mtd").ToList();
            if (cells.Count < 2)
            {
                continue;
            }

            // In an mlabeledtr the first cell is the equation number/label; the remaining cells are the equation itself.
            var labelCell = cells[0];
            var replacement = doc.CreateElement("mrow");

            foreach (var cell in cells.Skip(1))
            {
                while (cell.FirstChild is not null)
                {
                    replacement.AppendChild(cell.FirstChild);
                }
            }

            if (labelCell.ChildNodes.Length > 0)
            {
                var spacer = doc.CreateElement("mspace");
                spacer.SetAttribute("width", "2em");
                replacement.AppendChild(spacer);
                while (labelCell.FirstChild is not null)
                {
                    replacement.AppendChild(labelCell.FirstChild);
                }
            }

            table.Replace(replacement);
        }
    }

    // Clones a math element, flattens tagged-equation tables, and serializes it.
    private static string SerializeNormalizedMathML(IElement mathEl)
    {
        var clone = (IElement)mathEl.Clone(true);
        FlattenTaggedEquationTables(clone);
        return clone.OuterHtml;
    }

    // Decodes a URL-encoded string and returns it if it contains a LaTeX command.
    private static string? DecodeLatex(string raw)
    {
        try
        {
            var decoded = DecodeUriComponent(raw.Replace('+', ' '));
            return LooksLikeLatexRe.IsMatch(decoded) ? decoded : null;
        }
        catch (UriFormatException)
        {
            return null;
        }
    }

    // Strict decodeURIComponent: malformed escapes and invalid UTF-8 throw, like a JavaScript URIError.
    internal static string DecodeUriComponent(string value)
    {
        var builder = new StringBuilder(value.Length);
        var bytes = new List<byte>();
        var utf8 = new UTF8Encoding(false, true);

        void Flush()
        {
            if (bytes.Count == 0)
            {
                return;
            }

            try
            {
                builder.Append(utf8.GetString(bytes.ToArray()));
            }
            catch (ArgumentException)
            {
                throw new UriFormatException("URI malformed");
            }

            bytes.Clear();
        }

        for (var i = 0; i < value.Length; i++)
        {
            if (value[i] == '%')
            {
                if (
                    i + 2 >= value.Length
                    || !byte.TryParse(
                        value.Substring(i + 1, 2),
                        NumberStyles.AllowHexSpecifier,
                        CultureInfo.InvariantCulture,
                        out var b
                    )
                )
                {
                    throw new UriFormatException("URI malformed");
                }

                bytes.Add(b);
                i += 2;
            }
            else
            {
                Flush();
                builder.Append(value[i]);
            }
        }

        Flush();
        return builder.ToString();
    }

    // Checks whether the document includes a MathJax or KaTeX library script. This is used as a gate so we only scan for raw
    // $-delimited LaTeX on pages that are known to use a math rendering library.
    private static bool HasMathLibrary(IDocument doc)
    {
        // Check for MathJax/KaTeX script src
        foreach (var s in doc.QuerySelectorAll("script[src]"))
        {
            var src = (s.GetAttribute("src") ?? string.Empty).ToLowerInvariant();
            if (src.Contains("mathjax") || src.Contains("katex"))
            {
                return true;
            }
        }

        // Check for MathJax config objects
        foreach (var s in doc.QuerySelectorAll("script:not([src])"))
        {
            var text = s.TextContent ?? string.Empty;
            if (s_mathLibraryConfigRe.IsMatch(text) || s_katexRe.IsMatch(text))
            {
                return true;
            }
        }

        return false;
    }

    private static bool ContainsLatexCommand(string s) =>
        s_latexCmdRe.IsMatch(s) || s_latexStructRe.IsMatch(s);

    private static void Walk(INode node, List<IText> textNodes)
    {
        if (node is IElement element && s_rawLatexSkipTags.Contains(element.TagName))
        {
            return;
        }

        if (node is IText text)
        {
            textNodes.Add(text);
            return;
        }

        for (var child = node.FirstChild; child is not null; child = DefuddleDom.NextSibling(child))
        {
            Walk(child, textNodes);
        }
    }

    // Moves the children of source into target, replacing the target's children.
    private static void TransferContent(INode source, INode target)
    {
        while (target.FirstChild is not null)
        {
            target.RemoveChild(target.FirstChild);
        }

        while (source.FirstChild is not null)
        {
            target.AppendChild(source.FirstChild);
        }
    }

    // Finds LaTeX delimiters left to right, with the same results as the upstream LATEX_DELIM_RE: $$…$$, \[…\], $…$,
    // \(…\). The lazy branches look for their closer with IndexOf and remember when none is left, so a page full of
    // unclosed delimiters is scanned in linear time instead of once per opener.
    private static IEnumerable<LatexMatch> MatchLatexDelimiters(string text)
    {
        var noDoubleDollar = false;
        var noBracket = false;
        var noParen = false;
        var i = 0;
        while (i < text.Length)
        {
            var c = text[i];
            if (c == '$')
            {
                if (!noDoubleDollar && i + 1 < text.Length && text[i + 1] == '$')
                {
                    var close =
                        i + 3 <= text.Length
                            ? text.IndexOf("$$", i + 3, StringComparison.Ordinal)
                            : -1;
                    if (close >= 0)
                    {
                        yield return new LatexMatch(
                            LatexDelimiter.DoubleDollar,
                            i,
                            close + 2 - i,
                            text.Substring(i + 2, close - i - 2)
                        );
                        i = close + 2;
                        continue;
                    }

                    noDoubleDollar = true;
                }

                var dollar = s_latexDollarRe.Match(text, i);
                if (dollar.Success)
                {
                    yield return new LatexMatch(
                        LatexDelimiter.Dollar,
                        i,
                        dollar.Length,
                        dollar.Groups[1].Value
                    );
                    i += dollar.Length;
                    continue;
                }
            }
            else if (c == '\\' && i + 1 < text.Length)
            {
                var next = text[i + 1];
                if (next == '[' && !noBracket)
                {
                    var close =
                        i + 3 <= text.Length
                            ? text.IndexOf("\\]", i + 3, StringComparison.Ordinal)
                            : -1;
                    if (close >= 0)
                    {
                        yield return new LatexMatch(
                            LatexDelimiter.Bracket,
                            i,
                            close + 2 - i,
                            text.Substring(i + 2, close - i - 2)
                        );
                        i = close + 2;
                        continue;
                    }

                    noBracket = true;
                }
                else if (next == '(' && !noParen)
                {
                    var close =
                        i + 3 <= text.Length
                            ? text.IndexOf("\\)", i + 3, StringComparison.Ordinal)
                            : -1;
                    if (close >= 0)
                    {
                        yield return new LatexMatch(
                            LatexDelimiter.Paren,
                            i,
                            close + 2 - i,
                            text.Substring(i + 2, close - i - 2)
                        );
                        i = close + 2;
                        continue;
                    }

                    noParen = true;
                }
            }

            i++;
        }
    }

    private enum LatexDelimiter
    {
        DoubleDollar,
        Bracket,
        Dollar,
        Paren,
    }

    private readonly record struct LatexMatch(
        LatexDelimiter Kind,
        int Index,
        int Length,
        string Content
    );

    private sealed class LatexPart(string? text, string? latex, bool isBlock)
    {
        public string? Text { get; } = text;

        public string? Latex { get; } = latex;

        public bool IsBlock { get; set; } = isBlock;
    }
}
