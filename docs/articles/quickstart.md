# Quickstart

Defuddle takes the HTML of a page, finds the main content, and returns cleaned HTML or Markdown together with the page's metadata. This package is an unofficial community port of [defuddle](https://github.com/kepano/defuddle).

## Install

The package targets `net10.0` and `netstandard2.0`.

```bash
dotnet add package Defuddle
```

## Parse HTML

`DefuddleParser.ParseHtml` takes an HTML string. Set `Url` to the address of the page: it is used to resolve links, to fill `Domain`, and to pick a [site extractor](extractors.md). Without it, relative links stay as written.

<!-- snippet: parse-html -->
<a id='snippet-parse-html'></a>
```cs
var result = DefuddleParser.ParseHtml(
    html,
    new DefuddleOptions { Url = "https://example.com/blog/tide-pools" }
);

Console.WriteLine(result.Content);
```
<sup><a href='/examples/Quickstart/Program.cs#L26-L33' title='Snippet source file'>snippet source</a> | <a href='#snippet-parse-html' title='Start of snippet'>anchor</a></sup>
<!-- endSnippet -->

## Read the metadata

The same response carries the metadata of the page. See [Response and metadata](response.md).

<!-- snippet: metadata -->
<a id='snippet-metadata'></a>
```cs
Console.WriteLine(result.Title);
Console.WriteLine(result.Author);
Console.WriteLine(result.Description);
Console.WriteLine(result.Domain);
Console.WriteLine(result.Language);
Console.WriteLine(result.WordCount);
```
<sup><a href='/examples/Quickstart/Program.cs#L35-L42' title='Snippet source file'>snippet source</a> | <a href='#snippet-metadata' title='Start of snippet'>anchor</a></sup>
<!-- endSnippet -->

## Get Markdown

Set `Markdown` to get Markdown in `Content`. Set `SeparateMarkdown` to keep the HTML in `Content` and get Markdown in `ContentMarkdown`. See [Markdown](markdown.md).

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

## Parse an AngleSharp document

If you already have an [AngleSharp](https://github.com/AngleSharp/AngleSharp) `IDocument`, pass it to the `DefuddleParser` constructor. Parsing does not change your document.

<!-- snippet: parse-document -->
<a id='snippet-parse-document'></a>
```cs
var context = BrowsingContext.New(Configuration.Default);
var document = await context.OpenAsync(request =>
    request.Content(html).Address("https://example.com/blog/tide-pools")
);

var parser = new DefuddleParser(
    document,
    new DefuddleOptions { Url = "https://example.com/blog/tide-pools" }
);
var result = parser.Parse();

Console.WriteLine(result.Title);
Console.WriteLine(result.Content);
```
<sup><a href='/examples/AngleSharpDocument/Program.cs#L27-L41' title='Snippet source file'>snippet source</a> | <a href='#snippet-parse-document' title='Start of snippet'>anchor</a></sup>
<!-- endSnippet -->

`Parse` returns HTML. `ParseAsync` and the static helpers also apply the `Markdown` and `SeparateMarkdown` options.

## Parse a URL

The library parses HTML, so download the page first. `ParseHtmlAsync` lets a site extractor fetch more data when it needs to, through the `HttpClient` you pass.

<!-- snippet: fetch-url -->
<a id='snippet-fetch-url'></a>
```cs
using var http = new HttpClient();
var html = await http.GetStringAsync(url);

var result = await DefuddleParser.ParseHtmlAsync(
    html,
    new DefuddleOptions
    {
        Url = url,
        Markdown = true,
        HttpClient = http,
    }
);

Console.WriteLine(result.Title);
Console.WriteLine(result.Content);
```
<sup><a href='/examples/FetchUrl/Program.cs#L9-L25' title='Snippet source file'>snippet source</a> | <a href='#snippet-fetch-url' title='Start of snippet'>anchor</a></sup>
<!-- endSnippet -->

The [CLI](cli.md) does the download for you.
