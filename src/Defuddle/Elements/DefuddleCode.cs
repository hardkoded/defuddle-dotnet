// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

using System.Text;
using System.Text.RegularExpressions;
using AngleSharp.Dom;

namespace Defuddle;

/// <summary>
/// Converts code blocks of different syntax highlighters and line numbers to a standard <c>pre</c> and
/// <c>code</c> element with a language attribute. Maps to <c>defuddle/src/elements/code.ts</c>.
/// </summary>
internal static class DefuddleCode
{
    private static readonly TimeSpan s_timeout = TimeSpan.FromSeconds(2);

    // Language patterns
    private static readonly Regex[] s_highlighterPatterns =
    [
        new(@"^language-(\w+)\z", RegexOptions.ECMAScript, s_timeout), // language-javascript
        new(@"^lang-(\w+)\z", RegexOptions.ECMAScript, s_timeout), // lang-javascript
        new(@"^(\w+)-code\z", RegexOptions.ECMAScript, s_timeout), // javascript-code
        new(@"^code-(\w+)\z", RegexOptions.ECMAScript, s_timeout), // code-javascript
        new(@"^syntax-(\w+)\z", RegexOptions.ECMAScript, s_timeout), // syntax-javascript
        new(@"^code-snippet__(\w+)\z", RegexOptions.ECMAScript, s_timeout), // code-snippet__javascript
        new(@"^highlight-(\w+)\z", RegexOptions.ECMAScript, s_timeout), // highlight-javascript
        new(@"^(\w+)-snippet\z", RegexOptions.ECMAScript, s_timeout), // javascript-snippet
        // fallback
        new(
            @"(?:^|\s)(?:language|lang|brush|syntax)-(\w+)(?:\s|\z)",
            RegexOptions.ECMAScript | RegexOptions.IgnoreCase,
            s_timeout
        ),
    ];

    // Languages to detect in code blocks
    private static readonly HashSet<string> s_codeLanguages = new(StringComparer.Ordinal)
    {
        "abap",
        "actionscript",
        "ada",
        "adoc",
        "agda",
        "antlr4",
        "applescript",
        "arduino",
        "armasm",
        "asciidoc",
        "aspnet",
        "atom",
        "bash",
        "batch",
        "c",
        "clojure",
        "cmake",
        "cobol",
        "coffeescript",
        "cpp",
        "c++",
        "crystal",
        "csharp",
        "cs",
        "dart",
        "django",
        "dockerfile",
        "dotnet",
        "elixir",
        "elm",
        "erlang",
        "fortran",
        "fsharp",
        "gdscript",
        "gitignore",
        "glsl",
        "golang",
        "gradle",
        "graphql",
        "groovy",
        "haskell",
        "hs",
        "haxe",
        "hlsl",
        "html",
        "idris",
        "java",
        "javascript",
        "js",
        "jsx",
        "jsdoc",
        "json",
        "jsonp",
        "julia",
        "kotlin",
        "latex",
        "lean",
        "lean4",
        "lisp",
        "elisp",
        "livescript",
        "lua",
        "makefile",
        "markdown",
        "md",
        "markup",
        "masm",
        "mathml",
        "matlab",
        "mongodb",
        "mysql",
        "nasm",
        "nginx",
        "nim",
        "nix",
        "objc",
        "ocaml",
        "pascal",
        "perl",
        "php",
        "postgresql",
        "powershell",
        "prolog",
        "puppet",
        "python",
        "regex",
        "rss",
        "ruby",
        "rb",
        "rust",
        "scala",
        "scheme",
        "shell",
        "sh",
        "solidity",
        "sparql",
        "sql",
        "ssml",
        "svg",
        "swift",
        "tcl",
        "terraform",
        "tex",
        "toml",
        "typescript",
        "ts",
        "tsx",
        "unrealscript",
        "verilog",
        "vhdl",
        "webassembly",
        "wasm",
        "xml",
        "yaml",
        "yml",
        "zig",
    };

    private static readonly Regex s_digits = new(@"^\d+\z", RegexOptions.ECMAScript, s_timeout);
    private static readonly Regex s_nonSpace = new(
        "[^ \\t\\n\\v\\f\\r\u00a0\u1680\u2000-\u200a\u2028\u2029\u202f\u205f\u3000\ufeff]",
        RegexOptions.None,
        s_timeout
    );
    private static readonly Regex s_manyNewlines = new(@"\n{3,}", RegexOptions.None, s_timeout);
    private static readonly Regex s_leadingNewlines = new(@"^\n+", RegexOptions.None, s_timeout);
    private static readonly Regex s_trailingNewline = new(@"\n\z", RegexOptions.None, s_timeout);

    private const string LineSelector =
        "div[class*=\"line\"], span[class*=\"line\"], .ec-line, [data-line-number], [data-line]";

    /// <summary>The code block rules. Maps to <c>codeBlockRules</c>.</summary>
    public static readonly IReadOnlyList<ElementStandardizationRule> CodeBlockRules =
    [
        new(
            Selector: string.Join(
                ", ",
                // Basic code blocks
                "pre",
                // Common syntax highlighter containers
                "div[class*=\"prismjs\"]",
                ".syntaxhighlighter",
                ".highlight",
                ".highlight-source",
                ".wp-block-syntaxhighlighter-code",
                ".wp-block-code",
                "div[class*=\"language-\"]",
                // JetBrains Writerside documentation code blocks
                ".code-block[data-lang]",
                // Verso/Lean docs style highlighted code blocks
                "code.hl.block"
            ),
            Element: "pre",
            Transform: TransformCodeBlock
        ),
    ];

    private static IElement TransformCodeBlock(IElement el, IDocument doc)
    {
        // Remove UI buttons (copy, fullscreen, etc.) added by sites like Discourse, GitHub, etc. These survive
        // normal button removal because elements inside <pre>/<code> are protected.
        foreach (var btn in el.QuerySelectorAll("button, [class*=\"codeblock-button\"]").ToList())
        {
            btn.Remove();
        }

        // Runs after button removal so header text is just labels, not "bash Copy".
        foreach (
            var elem in el.QuerySelectorAll(
                    "[class*=\"header\"], [class*=\"toolbar\"], [class*=\"titlebar\"], [class*=\"title-bar\"]"
                )
                .ToList()
        )
        {
            var tag = elem.TagName;
            if (tag != "DIV" && tag != "SPAN")
            {
                continue;
            }

            var lineAncestor = elem.Closest("[data-line], .line");
            if (lineAncestor != null && el.Contains(lineAncestor))
            {
                continue;
            }

            if (elem.QuerySelector("[data-line], .line, pre") != null)
            {
                continue;
            }

            var text = elem.TextContent.Trim();
            if (ContentScorer.CountWords(text) <= 5)
            {
                elem.Remove();
            }
        }

        // Try to get the language from the element and its ancestors. Only search inside the element itself (not
        // ancestors) to avoid picking up language from already-processed sibling code blocks.
        var language = string.Empty;
        IElement? currentElement = el;
        while (currentElement != null && language.Length == 0)
        {
            language = GetCodeLanguage(currentElement);
            if (language.Length == 0 && currentElement == el)
            {
                // Prefer a code element that already has language attributes; fall back to the first code element
                // if none found. (In table-based layouts like Hugo/Chroma, the first <code> is the line-number
                // column and has no language attribute.)
                var codeEl = currentElement.QuerySelector(
                    "code[data-lang], code[class*=\"language-\"]"
                ) ?? currentElement.QuerySelector("code");
                if (codeEl != null)
                {
                    language = GetCodeLanguage(codeEl);
                }
            }

            currentElement = currentElement.ParentElement;
        }

        // Detect CodeMirror-based code blocks (e.g. ChatGPT's runnable code blocks). The language is only in the
        // header text, not in class/data attributes.
        var cmContent = el.QuerySelector(".cm-content");
        if (cmContent != null && language.Length == 0)
        {
            foreach (var div in el.QuerySelectorAll("div").ToList())
            {
                if (div.Contains(cmContent))
                {
                    continue; // skip code area and its ancestors
                }

                var text = div.TextContent.Trim().ToLowerInvariant();
                if (text.Length > 0 && s_codeLanguages.Contains(text))
                {
                    language = text;
                    break;
                }
            }
        }

        // Extract content based on element type
        var codeContent = string.Empty;
        if (el.Matches(".syntaxhighlighter, .wp-block-syntaxhighlighter-code"))
        {
            codeContent = ExtractWordPressContent(el);
        }

        // If no content extracted from WordPress format, use structured text extraction. For CodeMirror blocks
        // (e.g. ChatGPT runnable snippets), only extract from .cm-content to avoid mixing in UI chrome (header,
        // copy/run buttons).
        if (codeContent.Length == 0 && cmContent != null)
        {
            codeContent = ExtractStructuredText(cmContent, []);
        }
        else if (codeContent.Length == 0)
        {
            // If the matched element is a wrapper (not pre/code) that contains a <pre>, extract from the code
            // <pre> to avoid HTML template whitespace leaking in from wrapper elements (e.g. .highlight wrapping
            // a table with line numbers).
            var extractTarget = el;
            if (el.TagName != "PRE" && el.TagName != "CODE")
            {
                // Find the <pre> with actual code content (has language-annotated <code>, or contains .line
                // spans). Avoids picking the line-number <pre> in table-based layouts (Chroma, Rouge, etc.).
                var pres = el.QuerySelectorAll("pre").ToList();
                var codePre = pres.FirstOrDefault(p =>
                    p.QuerySelector(
                        "code[data-lang], code[class*=\"language-\"], .line, [data-line]"
                    ) != null
                )
                    ?? pres.FirstOrDefault(p =>
                        p.QuerySelector("span[class]") != null && !p.ClassList.Contains("lineno")
                    );
                if (codePre != null)
                {
                    extractTarget = codePre;
                }
            }

            codeContent = ExtractStructuredText(extractTarget, []);
        }

        // Clean up the content
        var isVersoLeanBlock = el.Matches("code.hl.block");
        if (isVersoLeanBlock)
        {
            // Preserve trailing newlines for Verso blocks so section gaps survive merging.
            codeContent = TrimSpacesAndTabs(codeContent) // Trim spaces/tabs at boundaries only
                .Replace("\t", "    ") // Convert tabs to spaces
                .Replace('\u00a0', ' '); // Replace non-breaking spaces
            codeContent = s_leadingNewlines.Replace(codeContent, string.Empty); // Remove extra newlines at start
        }
        else
        {
            codeContent = codeContent.Replace("\t", "    ").Replace('\u00a0', ' ');

            // Dedent: remove common leading whitespace (e.g. HTML template indentation in non-pre containers like
            // JetBrains Writerside <div class="code-block">). Runs before trimming so the first line's indent is
            // still present.
            var lines = codeContent.Split('\n');
            var minIndent = int.MaxValue;
            foreach (var line in lines)
            {
                var firstChar = s_nonSpace.Match(line);
                if (firstChar.Success)
                {
                    minIndent = Math.Min(minIndent, firstChar.Index);
                }
            }

            if (minIndent == int.MaxValue)
            {
                minIndent = 0;
            }

            if (minIndent > 0)
            {
                codeContent = string.Join(
                    "\n",
                    lines.Select(line =>
                        line.Length > minIndent ? line.Substring(minIndent) : string.Empty
                    )
                );
            }

            codeContent = TrimJs(codeContent); // Trim start/end whitespace
            codeContent = s_manyNewlines.Replace(codeContent, "\n\n"); // Normalize multiple newlines
            codeContent = s_leadingNewlines.Replace(codeContent, string.Empty); // Remove extra newlines at start
            codeContent = codeContent.TrimEnd('\n'); // Remove extra newlines at end
        }

        // Remove code block header/toolbar siblings (e.g. filename labels, copy buttons) before replacing, so they
        // don't leak into content when wrappers are flattened. Only remove non-semantic divs/spans, not headings,
        // paragraphs, etc. Check a few levels up since pre may be nested inside wrapper divs.
        IElement? ancestor = el;
        for (var i = 0; i < 3 && ancestor != null; i++)
        {
            var container = ancestor.ParentElement;
            if (container == null || container.TagName == "BODY")
            {
                break;
            }

            // Stop if the container has many children — it's the main content area, not a tight code block wrapper.
            if (container.Children.Length > 5)
            {
                break;
            }

            // Don't clean up siblings inside callouts — those are callout structure (title, content), not code
            // block chrome.
            if (container.Closest("[data-callout]") != null)
            {
                break;
            }

            foreach (var sib in container.Children.ToList())
            {
                if (sib.Contains(el))
                {
                    continue;
                }

                var sibTag = sib.TagName;
                if (sibTag != "DIV" && sibTag != "SPAN")
                {
                    continue;
                }

                var sibWords = ContentScorer.CountWords(sib.TextContent.Trim());
                if (
                    sibWords <= 5
                    && sib.QuerySelector(
                        "pre, code, img, svg, table, h1, h2, h3, h4, h5, h6, p, blockquote, ul, ol, hr"
                    ) == null
                )
                {
                    sib.Remove();
                }
            }

            ancestor = container;
        }

        // Create new pre element
        var newPre = doc.CreateElement("pre");
        if (el.Matches("code.hl.block, pre.hl.lean.lean-output"))
        {
            newPre.SetAttribute("data-verso-code", "true");
        }

        // Create code element
        var code = doc.CreateElement("code");
        if (language.Length > 0)
        {
            code.SetAttribute("data-lang", language);
            code.SetAttribute("class", $"language-{language}");
        }

        code.TextContent = codeContent;
        newPre.AppendChild(code);
        return newPre;
    }

    private static string GetCodeLanguage(IElement element)
    {
        // Check data-lang attribute first
        var dataLang = NullIfEmpty(element.GetAttribute("data-lang"))
            ?? NullIfEmpty(element.GetAttribute("data-language"))
            ?? NullIfEmpty(element.GetAttribute("language"));
        if (dataLang != null)
        {
            return dataLang.ToLowerInvariant();
        }

        // Check class names for patterns and supported languages
        var classNames = element.ClassList.ToList();

        // Check for syntax highlighter specific format
        if (element.ClassList.Contains("syntaxhighlighter"))
        {
            var langClass = classNames.FirstOrDefault(c =>
                c != "syntaxhighlighter" && c != "nogutter"
            );
            if (langClass != null && s_codeLanguages.Contains(langClass.ToLowerInvariant()))
            {
                return langClass.ToLowerInvariant();
            }
        }

        // Check patterns
        foreach (var className in classNames)
        {
            foreach (var pattern in s_highlighterPatterns)
            {
                var match = pattern.Match(className.ToLowerInvariant());
                if (
                    match.Success
                    && match.Groups[1].Length > 0
                    && s_codeLanguages.Contains(match.Groups[1].Value.ToLowerInvariant())
                )
                {
                    return match.Groups[1].Value.ToLowerInvariant();
                }
            }
        }

        // If all else fails, check for bare language names
        foreach (var className in classNames)
        {
            if (s_codeLanguages.Contains(className.ToLowerInvariant()))
            {
                return className.ToLowerInvariant();
            }
        }

        return string.Empty;
    }

    // Extract content from WordPress syntax highlighter
    private static string ExtractWordPressContent(IElement element)
    {
        // Handle WordPress syntax highlighter table format
        var codeContainer = element.QuerySelector(".syntaxhighlighter table .code .container");
        if (codeContainer != null)
        {
            return string.Join(
                "\n",
                codeContainer.Children.Select(line =>
                {
                    var codeParts = string.Concat(
                        line.QuerySelectorAll("code")
                            .Select(code =>
                            {
                                var text = code.TextContent;
                                if (code.ClassList.Contains("spaces"))
                                {
                                    text = new string(' ', text.Length);
                                }

                                return text;
                            })
                    );
                    return codeParts.Length > 0 ? codeParts : line.TextContent;
                })
            );
        }

        // Handle WordPress syntax highlighter non-table format
        var codeLines = element.QuerySelectorAll(".code .line").ToList();
        if (codeLines.Count > 0)
        {
            return string.Join(
                "\n",
                codeLines.Select(line =>
                {
                    var codeParts = string.Concat(
                        line.QuerySelectorAll("code").Select(code => code.TextContent)
                    );
                    return codeParts.Length > 0 ? codeParts : line.TextContent;
                })
            );
        }

        return string.Empty;
    }

    // Recursively extract text content while preserving structure. parentHasLines caches the descendant checks so that
    // whitespace between table rows does not trigger a full parent subtree scan for every row.
    private static string ExtractStructuredText(
        INode element,
        Dictionary<IElement, bool> parentHasLines,
        IElement? previousElement = null
    )
    {
        if (element.NodeType == NodeType.Text)
        {
            // Skip whitespace-only text nodes between line spans (e.g. rehype-pretty-code / Shiki), since line
            // handling already appends a newline per line.
            var parent = element.ParentElement;
            if (parent != null && element.TextContent.TrimJs().Length == 0)
            {
                if (!parentHasLines.TryGetValue(parent, out var hasLines))
                {
                    hasLines = parent.QuerySelector("[data-line], .line") != null;
                    parentHasLines[parent] = hasLines;
                }

                if (hasLines)
                {
                    return string.Empty;
                }
            }

            return element.TextContent;
        }

        if (element is not IElement el)
        {
            return string.Empty;
        }

        // Verso hover tooltips duplicate inferred types/messages; keep the visible code token stream only.
        if (el.Matches(".hover-info, .hover-container"))
        {
            return string.Empty;
        }

        // Skip UI chrome injected into <code> elements (e.g. rehype-pretty-copy buttons, injected <style> tags).
        if (el.TagName == "BUTTON" || el.TagName == "STYLE")
        {
            return string.Empty;
        }

        // Handle explicit line breaks. Skip <br> that immediately follows a line-based span (e.g. Hexo/Highlight.js
        // `<span class="line">CODE</span><br>`) — the line span already appended '\n'.
        if (el.TagName == "BR")
        {
            var prev = previousElement;
            if (prev != null && prev.Matches(LineSelector))
            {
                return string.Empty;
            }

            return "\n";
        }

        // Hugo/Chroma line-number spans (<span class="lnt">1\n</span>) live in a separate table column from the
        // code; skip them entirely.
        if (el.Matches("span.lnt"))
        {
            return string.Empty;
        }

        // Pygments inline line number spans (<span class="lineno">1</span>) are interspersed directly in the code
        // content; skip them.
        if (el.Matches("span.lineno"))
        {
            return string.Empty;
        }

        // react-syntax-highlighter inline line number spans are interspersed directly in the code content; skip
        // them.
        if (el.Matches(".react-syntax-highlighter-line-number"))
        {
            return string.Empty;
        }

        // Rouge (Jekyll) line-number gutter lives in a separate table cell; skip it so only the code column is
        // extracted.
        if (el.Matches(".rouge-gutter"))
        {
            return string.Empty;
        }

        // Two-child div/span where the first child is all-digits (line number gutter). Some code viewers render
        // each line as a row with a numeric gutter in the first child and the actual code in the second (e.g.
        // flex-row layout, or Chroma inline line numbers). Without this, ExtractStructuredText concatenates them
        // as "1AGENTS.md".
        if ((el.TagName == "DIV" || el.TagName == "SPAN") && el.Children.Length == 2)
        {
            var gutter = el.Children[0].TextContent.Trim();
            if (s_digits.IsMatch(gutter))
            {
                return s_trailingNewline.Replace(
                        ExtractStructuredText(el.Children[1], parentHasLines),
                        string.Empty
                    ) + "\n";
            }
        }

        // Handle common line-based code formats. This covers various syntax highlighter implementations that use
        // divs or spans to represent individual lines
        if (el.Matches(LineSelector))
        {
            // Try to find the actual code content in common structures:
            // 1. A dedicated code container
            var codeContainer = el.QuerySelector(
                ".code:not(.token), .content:not(.token), [class*=\"code-\"], [class*=\"content-\"]"
            );
            if (codeContainer != null)
            {
                return s_trailingNewline.Replace(codeContainer.TextContent, string.Empty) + "\n";
            }

            // 2. Line number is in a separate element
            var lineNumber = el.QuerySelector(
                ".line-number, .gutter, [class*=\"line-number\"], [class*=\"gutter\"]"
            );
            if (lineNumber != null)
            {
                var lineText = new StringBuilder();
                IElement? previousChild = null;
                foreach (var node in el.ChildNodes)
                {
                    if (!lineNumber.Contains(node))
                    {
                        lineText.Append(ExtractStructuredText(node, parentHasLines, previousChild));
                    }

                    if (node is IElement nodeElement)
                    {
                        previousChild = nodeElement;
                    }
                }

                var withoutLineNum = lineText.ToString();
                return s_trailingNewline.Replace(withoutLineNum, string.Empty) + "\n";
            }

            // 3. Fallback to the entire line content
            return s_trailingNewline.Replace(el.TextContent, string.Empty) + "\n";
        }

        var text = new StringBuilder();
        IElement? previous = null;
        foreach (var child in el.ChildNodes)
        {
            text.Append(ExtractStructuredText(child, parentHasLines, previous));
            if (child is IElement childElement)
            {
                previous = childElement;
            }
        }

        return text.ToString();
    }

    // JavaScript's String.prototype.trim whitespace set. Scans each end once.
    private static bool IsJsWhitespace(char c) =>
        c is ' ' or '\t' or '\n' or '\v' or '\f' or '\r' or '\u00a0' or '\u1680'
        || (c >= '\u2000' && c <= '\u200a')
        || c is '\u2028' or '\u2029' or '\u202f' or '\u205f' or '\u3000' or '\ufeff';

    private static string TrimJs(string value)
    {
        var start = 0;
        var end = value.Length;
        while (start < end && IsJsWhitespace(value[start]))
        {
            start++;
        }

        while (end > start && IsJsWhitespace(value[end - 1]))
        {
            end--;
        }

        return value.Substring(start, end - start);
    }

    private static string TrimSpacesAndTabs(string value) => value.Trim(' ', '\t');

    private static string? NullIfEmpty(string? value) => string.IsNullOrEmpty(value) ? null : value;
}

/// <summary>An element standardization rule. Maps to <c>ElementStandardizationRule</c> in <c>constants.ts</c>.</summary>
internal sealed record ElementStandardizationRule(
    string Selector,
    string Element,
    Func<IElement, IDocument, IElement> Transform,
    // Cheap querySelector guard: the rule is skipped when this selector matches nothing.
    string? FastCheck = null
);
