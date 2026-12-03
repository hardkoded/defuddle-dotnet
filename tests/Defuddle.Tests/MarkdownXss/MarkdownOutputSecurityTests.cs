// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

using System.Text.RegularExpressions;
using AngleSharp.Dom;
using Markdig;

namespace Defuddle.Tests.MarkdownXss;

/// <summary>Maps to <c>describe('Markdown output security')</c> in <c>tests/markdown-xss.test.ts</c>.</summary>
public sealed class MarkdownOutputSecurityTests
{
    private const string Url = "https://example.com/article";
    private const string Payload = "<img src=x onerror=alert(1)>";
    private const string Filler =
        "<p>This example article contains enough ordinary text to keep its contents during extraction. It explains a generic subject with several useful details for readers.</p>";

    private static readonly MarkdownPipeline s_pipeline = new MarkdownPipelineBuilder()
        .UsePipeTables()
        .UseEmphasisExtras()
        .UseAutoLinks()
        .Build();

    private static string Esc(string text) => DefuddleDom.EscapeHtml(text);

    private static string ComplexTable(string cell) =>
        $"<table><tr><td colspan=\"2\">{cell}</td></tr><tr><td>A</td><td>B</td></tr></table>";

    private static string Breakout => Esc("x)\n\n" + Payload + "\n\n![y](z");

    // Renders the Markdown as a reader would, and returns the element that holds the result.
    private static IElement ExpectSafe(string markdown)
    {
        var document = TestHelpers.ParseDocument("<html><body></body></html>");
        var rendered = document.CreateElement("div");
        rendered.AppendChild(
            DefuddleDom.ParseHtml(document, Markdig.Markdown.ToHtml(markdown, s_pipeline))
        );
        foreach (var element in rendered.QuerySelectorAll("*"))
        {
            foreach (var attribute in element.Attributes)
            {
                Assert.False(
                    attribute.Name.StartsWith("on", StringComparison.OrdinalIgnoreCase),
                    element.OuterHtml
                );
                if (attribute.Name is "href" or "src" or "xlink:href" or "action" or "formaction")
                {
                    var allowInlineImage = !(
                        attribute.Name == "src" && element.LocalName == "iframe"
                    );
                    Assert.False(
                        DefuddleDom.IsDangerousUrl(attribute.Value, allowInlineImage),
                        element.OuterHtml
                    );
                }
            }
        }

        Assert.Null(rendered.QuerySelector("script, style, iframe[srcdoc], animate, set"));
        return rendered;
    }

    private static Dictionary<string, string> Cases() =>
        new()
        {
            ["image alt"] = $"<img src=\"https://example.com/p.png\" alt=\"{Breakout}\">",
            ["image title"] =
                $"<img src=\"https://example.com/p.png\" alt=\"photo\" title=\"{Esc("x\")\n\n" + Payload + "\n\n![y](z")}\">",
            ["figure alt"] =
                $"<figure><img src=\"https://example.com/p.png\" alt=\"{Breakout}\"><figcaption>Example caption</figcaption></figure>",
            ["complex table"] =
                $"<table><tr><td colspan=\"2\">{Esc(Payload)}</td><td>Example</td></tr><tr><td>A</td><td>B</td><td>C</td></tr></table>",
            ["callout title"] =
                $"<div class=\"admonition\"><p class=\"admonition-title\">{Esc(Payload)}</p><p>Example callout content.</p></div>",
            ["callout type"] =
                $"<div class=\"callout\" data-callout=\"{Esc("note]\n\n" + Payload)}\"><div class=\"callout-content\">Example callout content.</div></div>",
            ["code language"] =
                $"<pre><code data-lang=\"{Esc("js\n```\n\n" + Payload + "\n\n```")}\">const example = 1;</code></pre>",
            ["math annotation"] =
                $"<math display=\"block\"><annotation encoding=\"application/x-tex\">{Esc("x\n$$\n\n" + Payload + "\n\n$$")}</annotation></math>",
            ["math attribute"] =
                $"<math display=\"block\" data-latex=\"{Esc(Payload)}\"><mi>x</mi></math>",
            ["katex attribute"] = $"<span class=\"katex\" data-latex=\"{Esc(Payload)}\">x</span>",
            ["link syntax in kept text"] = "<p>Text<sup>[click](javascript:alert(1))</sup></p>",
            ["blank line in kept attribute"] =
                $"<p>Text<sup title=\"{Esc("a\n\n[click](javascript:alert(1))")}\">1</sup></p>",
            ["blank line in complex table"] = ComplexTable(
                $"<pre>{Esc("a\n\n[click](javascript:alert(1))")}</pre>"
            ),
            ["code span in kept text"] =
                $"<p>Text<sup>`<span title=\"`{Esc(Payload)}\">x</span></sup></p>",
            ["footnote reference"] =
                $"<p>Reference <sup id=\"{Esc("fnref:x]\n\n" + Payload + "\n\n[^y")}\">1</sup></p>",
        };

    public static TheoryData<string, bool> ExtractionCases()
    {
        var data = new TheoryData<string, bool>();
        foreach (var standardize in new[] { true, false })
        {
            foreach (var name in Cases().Keys)
            {
                if (standardize || name != "callout title")
                {
                    data.Add(name, standardize);
                }
            }
        }

        return data;
    }

    [Theory]
    [MemberData(nameof(ExtractionCases))]
    public async Task KeepsInertThroughExtractionAndRendering(string name, bool standardize)
    {
        var html = $"<html><body><article>{Filler}{Cases()[name]}{Filler}</article></body></html>";

        var result = await TestHelpers.DefuddleAsync(
            html,
            Url,
            new DefuddleOptions { SeparateMarkdown = true, Standardize = standardize }
        );

        Assert.False(string.IsNullOrEmpty(result.ContentMarkdown));
        ExpectSafe(result.ContentMarkdown!);
    }

    private static Dictionary<string, string> DirectCases() =>
        new()
        {
            ["image src"] =
                $"<img alt=\"photo\" src=\"{Esc("https://example.com/a.png) " + Payload)}\">",
            ["figure label"] =
                $"<figure><img src=\"https://example.com/p.png\"><figcaption><span class=\"ltx_tag_figure\">{Esc(Payload)}</span>Caption</figcaption></figure>",
            ["footnote definition"] =
                $"<div id=\"footnotes\"><ol><li id=\"{Esc("fn:x]\n\n" + Payload + "\n\n[^y")}\">Note</li></ol></div>",
            ["inline math link"] =
                "<p>Value <math data-latex=\"[click](javascript:alert(1))\">x</math>.</p>",
            ["nested equation"] =
                $"<table class=\"ltx_equation\"><tr><td><math><annotation encoding=\"application/x-tex\">{Esc(Payload)}</annotation></math></td></tr></table>",
            ["caption math"] =
                $"<figure><img src=\"https://example.com/p.png\"><figcaption>Caption <math data-latex=\"{Esc(Payload)}\">x</math></figcaption></figure>",
            ["math autolink"] = "<math data-latex=\"&lt;javascript:alert(1)&gt;\">x</math>",
            ["math fence breakout"] = $"<math data-latex=\"{Esc("```\n" + Payload)}\">x</math>",
            ["math reference definition"] =
                $"<math display=\"block\" data-latex=\"{Esc("[x]\n\n[x]: javascript:alert(1)")}\">x</math>",
            ["tweet embed link"] =
                $"<iframe src=\"{Esc("https://x.com/a)[x](javascript:alert(1))/status/1")}\"></iframe>",
            ["tweet embed tag"] =
                $"<iframe src=\"{Esc("https://x.com/a)" + Payload + "/status/1")}\"></iframe>",
            ["autolink split across text nodes"] =
                "<p>&lt;javascript:alert(1)<span>&gt;</span></p>",
            ["tag split after its name"] = "<p>&lt;img<span> src=x onerror=alert(1)&gt;</span></p>",
            ["tag split after its bracket"] =
                "<p>&lt;<span>img src=x onerror=alert(1)&gt;</span></p>",
            ["literal math in a table cell"] =
                $"<table><tr><th>H</th></tr><tr><td><math data-latex=\"{Esc("\\text{a} <b> ``` " + Payload + " ```")}\">x</math></td></tr></table>",
            ["code block in a table cell"] =
                $"<table><tr><th>H</th></tr><tr><td><pre><code>{Esc("a ``` " + Payload + " ```")}</code></pre></td></tr></table>",
            ["complex table link"] = ComplexTable("<a href=\"javascript:alert(1)\">x</a>"),
            ["complex table image"] = ComplexTable(
                "<img src=\"data:text/html,&lt;script&gt;alert(1)&lt;/script&gt;\">"
            ),
            ["complex table iframe"] = ComplexTable(
                "<iframe src=\"javascript:alert(1)\"></iframe><iframe srcdoc=\"&lt;script&gt;alert(1)&lt;/script&gt;\"></iframe>"
            ),
            ["complex table script"] = ComplexTable("<script>alert(1)</script>x"),
            ["kept svg"] =
                "<p>Text</p><svg onload=\"alert(1)\"><a href=\"javascript:alert(1)\"><text>x</text></a><a xlink:href=\"javascript:alert(1)\"><text>y</text></a><animate attributeName=\"href\" to=\"javascript:alert(1)\"></animate></svg>",
            ["kept iframe"] =
                "<p>Text</p><iframe src=\"javascript:alert(1)\"></iframe><iframe srcdoc=\"&lt;script&gt;alert(1)&lt;/script&gt;\"></iframe><iframe src=\"data:image/svg+xml,&lt;svg onload=alert(1)&gt;\"></iframe>",
            ["kept video"] = "<p>Text</p><video src=\"x\" onerror=\"alert(1)\"></video>",
            ["kept sup"] = "<p>Text<sup onclick=\"alert(1)\">1</sup></p>",
            ["URL spliced by empty link removal"] =
                "<p>Text</p><iframe src=\"java[](x)script:alert(1)\"></iframe>",
            ["invalid attribute name"] =
                $"<p>Text<sup x[y]=\"{Esc("[click](javascript:alert(1))")}\">1</sup></p>",
        };

    public static TheoryData<string> DirectConversionCases() => [.. DirectCases().Keys];

    [Theory]
    [MemberData(nameof(DirectConversionCases))]
    public void KeepsInertInDirectConversion(string name) =>
        ExpectSafe(Convert(DirectCases()[name]));

    [Theory]
    [InlineData("javascript:alert(1)")]
    [InlineData("blob:https://example.com/id")]
    [InlineData("data:text/html,test")]
    public async Task RejectsASelectedSrcsetUrlUsing(string src)
    {
        var snippet =
            $"<img src=\"https://example.com/safe.png\" srcset=\"{Esc(src)} 1000w\" alt=\"photo\">";

        var result = await TestHelpers.DefuddleAsync(
            $"<article>{Filler}{snippet}{Filler}</article>",
            Url,
            new DefuddleOptions { Markdown = true }
        );

        var rendered = ExpectSafe(result.Content);
        Assert.Equal(
            "https://example.com/safe.png",
            rendered.QuerySelector("img")?.GetAttribute("src")
        );
    }

    private static string Convert(string html) =>
        MarkdownConverter.CreateMarkdownContent(html, Url);

    [Fact]
    public void PreservesImageLabelsTitlesAndStructuralUrlCharactersWithoutAddingElements()
    {
        const string alt = "A [label] <tag> and \\ brackets &lt;b&gt; &copy; A & B";
        const string title = "A \"title\" with \\ and <tag>";
        const string src = "https://example.com/p(1).png?x=1&y=2";

        var rendered = ExpectSafe(
            Convert($"<img alt=\"{Esc(alt)}\" title=\"{Esc(title)}\" src=\"{Esc(src)}\">")
        );

        var img = Assert.Single(rendered.QuerySelectorAll("img"));
        Assert.Equal(alt, img.GetAttribute("alt"));
        Assert.Equal(title, img.GetAttribute("title"));
        Assert.Equal(src, img.GetAttribute("src"));
    }

    [Fact]
    public void DoesNotDecodeASecondLayerOfEntitiesInUrlDestinations()
    {
        const string src = "java&#x73;cript:alert(1)";

        var rendered = ExpectSafe(
            Convert($"<img src=\"{Esc(src)}\" alt=\"photo\"><a href=\"{Esc(src)}\">Link</a>")
        );

        Assert.Equal(src, rendered.QuerySelector("img")?.GetAttribute("src"));
        Assert.Equal(src, rendered.QuerySelector("a")?.GetAttribute("href"));
    }

    [Fact]
    public void KeepsDangerousAutolinksInTextInertWhilePreservingHttpsAndEmailAutolinks()
    {
        var rendered = ExpectSafe(
            Convert(
                "<p>&lt;javascript:alert(1)&gt; &lt;https://example.com&gt; &lt;reader@example.com&gt;</p>"
            )
        );

        Assert.Equal(
            ["https://example.com", "mailto:reader@example.com"],
            rendered.QuerySelectorAll("a").Select(a => a.GetAttribute("href")!)
        );
    }

    [Fact]
    public void KeepsSafeAttributesOnRawHtml()
    {
        var html =
            "<p>Text</p><iframe src=\"https://example.com/embed\"></iframe>"
            + ComplexTable(
                "<a href=\"https://example.com/a\">Link</a><img src=\"data:image/png;base64,AAAA\">"
            );

        var rendered = ExpectSafe(Convert(html));

        Assert.Equal(
            "https://example.com/embed",
            rendered.QuerySelector("iframe")?.GetAttribute("src")
        );
        Assert.Equal("https://example.com/a", rendered.QuerySelector("td a")?.GetAttribute("href"));
        Assert.Equal(
            "data:image/png;base64,AAAA",
            rendered.QuerySelector("td img")?.GetAttribute("src")
        );
    }

    [Fact]
    public void ShowsRawTextElementContentAsText()
    {
        var rendered = ExpectSafe(
            Convert(ComplexTable("<xmp>A & B <b>literal</b></xmp><noembed>hidden</noembed>"))
        );

        Assert.Equal("A & B <b>literal</b>", rendered.QuerySelector("td pre")?.TextContent);
        Assert.DoesNotContain("hidden", rendered.QuerySelector("td")!.TextContent);
    }

    [Fact]
    public void PreservesLiteralTextInKeptElements()
    {
        const string text = "a [b](c) `d` \\ <e> & \"f\"";

        var rendered = ExpectSafe(
            Convert($"<p>Text<sup title=\"{Esc(text)}\">{Esc(text)}</sup></p>")
        );

        Assert.Equal(text, rendered.QuerySelector("sup")?.TextContent);
        Assert.Equal(text, rendered.QuerySelector("sup")?.GetAttribute("title"));
    }

    // Upstream makes Turndown throw by mocking it, so the converter has a seam for it.
    [Fact]
    public void KeepsInputInertWhenConversionFails()
    {
        const string html = "<p>Text ``` </p><img src=x onerror=alert(1)>";

        var rendered = ExpectSafe(
            DefuddleMarkdown.CreateMarkdownContent(html, _ =>
                throw new InvalidOperationException("test")
            )
        );

        Assert.Null(rendered.QuerySelector("img"));
        Assert.Equal(html + "\n", rendered.QuerySelector("pre > code")?.TextContent);
    }

    [Fact]
    public void PreservesLiteralTextAndEntitiesInComplexTables()
    {
        const string text = "<img src=x onerror=alert(1)> &lt;literal&gt; A & B";

        var rendered = ExpectSafe(
            Convert($"<table><tr><td colspan=\"2\">{Esc(text)}</td><td>Other</td></tr></table>")
        );

        Assert.Equal(text, rendered.QuerySelector("td")?.TextContent);
    }

    [Fact]
    public void RetainsMatchingSafeFootnoteIdentifiersAndRepeatedReferences()
    {
        var markdown = Convert(
            "<p>Text<sup id=\"fnref:1-2\">1</sup></p><div id=\"footnotes\"><ol><li id=\"fn:1\">Note</li></ol></div>"
        );

        Assert.Contains("Text[^1]", markdown);
        Assert.Contains("[^1]: Note", markdown);
    }

    [Fact]
    public void PreservesValidMathAndKeepsSuspiciousMathSourceInlineAsMath()
    {
        Assert.Equal(
            "Value $x < y$.",
            Convert("<p>Value <math data-latex=\"x &lt; y\">x</math>.</p>")
        );
        Assert.Equal("Value $x<y$.", Convert("<p>Value <math data-latex=\"x&lt;y\">x</math>.</p>"));
        Assert.Equal(
            "Let $0< x \\le 1$ hold.",
            Convert("<p>Let <math data-latex=\"0&lt;x \\le 1\">x</math> hold.</p>")
        );
        Assert.Equal(
            "Let $E[X] (t)$ hold.",
            Convert("<p>Let <math data-latex=\"E[X](t)\">x</math> hold.</p>")
        );
        var rendered = ExpectSafe(
            Convert($"<p>Value <math data-latex=\"{Esc(Payload)}\">x</math>.</p>")
        );
        Assert.Equal(
            "Value $< img src=x onerror=alert(1)>$.",
            rendered.QuerySelector("p")?.TextContent
        );
    }

    [Fact]
    public void SpacesInlineMathFromAdjacentCaptionText()
    {
        var markdown = Convert(
            "<figure><img src=\"https://example.com/p.png\"><figcaption>Caption with <math data-latex=\"x^2\">x</math>only</figcaption></figure>"
        );

        Assert.Contains("Caption with $x^2$ only", markdown);
    }

    [Theory]
    [InlineData("\\text{E[X](t)}")]
    [InlineData("\\texttt{<div>}")]
    [InlineData("\\text{[x]: value}")]
    [InlineData("\\text{nested {E[X](t)}}")]
    [InlineData("\\mbox{<div>}")]
    [InlineData("\\operatorname{E[X](t)}")]
    [InlineData("\\texttt{```\n" + Payload + "}")]
    public void PreservesMathWithSignificantTextSpacingAsLiteralSource(string latex)
    {
        var markdown = Convert($"<math display=\"block\" data-latex=\"{Esc(latex)}\">x</math>");

        var rendered = ExpectSafe(markdown);

        Assert.Equal(latex, rendered.QuerySelector("code")?.TextContent.Trim());
    }

    [Fact]
    public void KeepsInlineLiteralMathSourceWithinItsSentence()
    {
        const string latex = "\\text{a} <b> `` c";

        Assert.Equal(
            $"Let ``` {latex} ``` hold.",
            Convert($"<p>Let <math data-latex=\"{Esc(latex)}\">x</math> hold.</p>")
        );
    }

    [Fact]
    public void KeepsMathContainingOrdinaryTextCommandsUnchangedWhenNoEscapingIsNeeded()
    {
        const string latex = "x + \\text{two words}";

        Assert.Equal(
            "Value $" + latex + "$.",
            Convert($"<p>Value <math data-latex=\"{Esc(latex)}\">x</math>.</p>")
        );
    }

    [Fact]
    public void UsesTheSameFootnoteIdInBodyTextAndNestedConversions()
    {
        const string html =
            "<div class=\"callout\" data-callout=\"note\"><div class=\"callout-content\"><p>Again<sup id=\"fnref:note-1\"><a href=\"#fn:note-1\">1</a></sup></p></div></div>"
            + "<p>Text<sup id=\"fnref:note-1-2\"><a href=\"#fn:note-1\">1</a></sup></p>"
            + "<div id=\"footnotes\"><ol><li id=\"fn:note-1\">Note</li></ol></div>";

        var markdown = Convert(html);

        Assert.Contains("Text[^note-1]", markdown);
        Assert.Contains("Again[^note-1]", markdown);
        Assert.Contains("[^note-1]: Note", markdown);
    }

    [Theory]
    [InlineData("note-é")]
    [InlineData("note-%C3%A9")]
    [InlineData("note [one]-2")]
    public async Task DecodesLinkedFootnoteFragmentsExactlyOnce(string id)
    {
        var reference =
            $"<sup id=\"fnref:{Esc(id)}\"><a href=\"#fn:{Uri.EscapeDataString(id)}\">1</a></sup>";
        var html =
            $"<article>{Filler}<div class=\"callout\" data-callout=\"note\"><div class=\"callout-content\"><p>Inside{reference}</p></div></div>"
            + $"<p>Outside{reference}</p><div id=\"footnotes\"><ol><li id=\"fn:{Esc(id)}\">Example footnote</li></ol></div></article>";

        var result = await TestHelpers.DefuddleAsync(
            html,
            Url,
            new DefuddleOptions { Markdown = true, Standardize = false }
        );

        var definitionId = Regex
            .Match(result.Content, @"\[\^([^\]]+)\]: Example footnote")
            .Groups[1]
            .Value;
        Assert.NotEmpty(definitionId);
        Assert.Contains($"Inside[^{definitionId}]", result.Content);
        Assert.Contains($"Outside[^{definitionId}]", result.Content);
        ExpectSafe(result.Content);
    }

    [Theory]
    [InlineData("note-%ZZ", true)]
    [InlineData("note [one]-2", false)]
    public void UsesTheSameNormalizedIdForFootnoteAndItsDefinition(string id, bool linked)
    {
        var reference = linked ? $"<a href=\"#fn:{id}\">1</a>" : "1";

        var markdown = Convert(
            $"<p>Text<sup id=\"fnref:{id}\">{reference}</sup></p><div id=\"footnotes\"><ol><li id=\"fn:{id}\">Note</li></ol></div>"
        );

        var referenceId = Regex.Match(markdown, @"Text\[\^([^\]]+)\]").Groups[1].Value;
        Assert.NotEmpty(referenceId);
        Assert.Contains($"[^{referenceId}]: Note", markdown);
    }

    [Fact]
    public void PreservesALinkDestinationContainingABackslashBeforeParentheses()
    {
        var markdown = Convert("<p><a href=\"https://example.com/a\\(b)\">Link</a></p>");

        var rendered = ExpectSafe(markdown);

        var link = Assert.Single(rendered.QuerySelectorAll("a"));
        Assert.Equal("https://example.com/a%5C(b)", link.GetAttribute("href"));
        Assert.Equal("Link", rendered.QuerySelector("p")?.TextContent);
    }

    [Theory]
    [InlineData("shell session", "shell")]
    [InlineData("c++/cli", "c++/cli")]
    public void KeepsAUsableCodeLanguageFrom(string language, string expected)
    {
        var markdown = Convert($"<pre><code data-lang=\"{language}\">echo 1</code></pre>");

        var code = ExpectSafe(markdown).QuerySelector("pre > code");

        Assert.Equal($"language-{expected}", code?.GetAttribute("class"));
        Assert.Equal("echo 1\n", code?.TextContent);
    }

    [Fact]
    public void ChoosesTheLargestSafeSrcsetCandidateAndPreservesInlineImageData()
    {
        var rendered = ExpectSafe(
            Convert(
                "<img src=\"https://example.com/small.png\" srcset=\"https://example.com/medium.png 500w, javascript:alert(1) 1000w\"><img src=\"data:image/png;base64,AAAA\">"
            )
        );

        Assert.Equal(
            ["https://example.com/medium.png", "data:image/png;base64,AAAA"],
            rendered.QuerySelectorAll("img").Select(img => img.GetAttribute("src")!)
        );
    }
}
