# Markdown

## Options

`Markdown` replaces the HTML in `Content` with Markdown.

<!-- snippet: markdown-option -->
<a id='snippet-markdown-option'></a>
```cs
var result = DefuddleParser.ParseHtml(
    html,
    new DefuddleOptions { Url = "https://example.com/blog/tide-pools", Markdown = true }
);

Console.WriteLine(result.Content); // Markdown
```
<sup><a href='/examples/Markdown/Program.cs#L26-L33' title='Snippet source file'>snippet source</a> | <a href='#snippet-markdown-option' title='Start of snippet'>anchor</a></sup>
<!-- endSnippet -->

`SeparateMarkdown` keeps the HTML in `Content` and adds `ContentMarkdown`.

<!-- snippet: separate-markdown -->
<a id='snippet-separate-markdown'></a>
```cs
var both = DefuddleParser.ParseHtml(
    html,
    new DefuddleOptions { Url = "https://example.com/blog/tide-pools", SeparateMarkdown = true }
);

Console.WriteLine(both.Content); // HTML
Console.WriteLine(both.ContentMarkdown); // Markdown
```
<sup><a href='/examples/Markdown/Program.cs#L35-L43' title='Snippet source file'>snippet source</a> | <a href='#snippet-separate-markdown' title='Start of snippet'>anchor</a></sup>
<!-- endSnippet -->

Both options apply to `ParseAsync`, `ParseHtml`, and `ParseHtmlAsync`. The synchronous `Parse` method returns HTML.

## Convert HTML you already have

`MarkdownConverter.CreateMarkdownContent` runs the conversion on its own. As upstream, it takes the URL of the page but does not use it, so relative links stay as written. When the conversion fails, for example on HTML nested more than 1024 levels deep, the result starts with "Partial conversion completed with errors" and holds the original HTML.

<!-- snippet: markdown-converter -->
<a id='snippet-markdown-converter'></a>
```cs
var markdown = MarkdownConverter.CreateMarkdownContent(
    "<h2>Tide pools</h2><p>Look at the <em>shaded</em> side first.</p>",
    "https://example.com/blog/tide-pools"
);

Console.WriteLine(markdown);
```
<sup><a href='/examples/Markdown/Program.cs#L45-L52' title='Snippet source file'>snippet source</a> | <a href='#snippet-markdown-converter' title='Start of snippet'>anchor</a></sup>
<!-- endSnippet -->

## HTML standardization

Before the conversion, Defuddle standardizes elements so that different sites produce consistent output. Set `Standardize` to `false` to skip it.

### Headings

- The first H1 or H2 heading is removed if it matches the title.
- H1s are converted to H2s.
- Anchor links in headings are removed, and the headings become plain headings.

### Code blocks

Line numbers and syntax highlighting are removed. The language is kept as a data attribute and a class, and becomes the language of the fenced block in Markdown.

### Footnotes

Inline references and footnotes are converted to one format, which becomes `[^1]` references and definitions in Markdown.

### Math

Math elements, including MathJax and KaTeX, are converted to a standard `math` element, and become `$...$` and `$$...$$` in Markdown. When a page has MathML without a LaTeX source, the LaTeX is derived from the MathML, with a port of `mathml-to-latex`. The other direction uses the [`Temml`](https://www.nuget.org/packages/Temml) package, a port of `temml`, as upstream's full bundle does. When a formula cannot be converted, it stays LaTeX text.

### Callouts

Callouts and alerts become blockquotes with a `data-callout` attribute. In Markdown they are [Obsidian-style callouts](https://help.obsidian.md/Editing+and+formatting/Callouts):

```markdown
> [!info] Info
> This is an informational callout.
```

Supported sources are GitHub Markdown alerts, Obsidian callouts, callout asides, and Bootstrap alerts.
