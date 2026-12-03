# Defuddle for .NET

[![NuGet](https://img.shields.io/nuget/v/Defuddle.svg)](https://www.nuget.org/packages/Defuddle)

Get the main content of any page as clean HTML or Markdown, in C#.

It is an unofficial community port of [defuddle](https://github.com/kepano/defuddle) by Steph Ango (@kepano). It ports upstream 0.19.13. Defuddle finds the main content of a web page and removes clutter such as comments, sidebars, headers, and footers.

To learn more, read the [documentation](https://www.hardkoded.com/defuddle-dotnet/).

Preview the docs site locally:

```shell
cd docs-site && npm ci && npm run api && npm run dev
```

Open http://localhost:4321/defuddle-dotnet/ . That URL is the marketing page. Documentation starts at http://localhost:4321/defuddle-dotnet/docs/ . Article sources stay in `docs/articles/`. See [docs-site/README.md](docs-site/README.md).

## Installation

You need a project that targets `net10.0` or `netstandard2.0`. Run `dotnet add package Defuddle`.

## Usage

### Parsing HTML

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

### Reading metadata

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

See [Response and metadata](docs/articles/response.md) for every property.

### Getting Markdown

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

### Parsing an AngleSharp document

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

### Parsing a URL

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

### Debugging

<!-- snippet: debug-mode -->
<a id='snippet-debug-mode'></a>
```cs
var result = DefuddleParser.ParseHtml(html, new DefuddleOptions { Debug = true });

if (result.Debug is { } debug)
{
    Console.WriteLine(debug.ContentSelector);
    foreach (var removal in debug.Removals)
    {
        Console.WriteLine($"{removal.Step}: {removal.Reason} {removal.Selector}");
    }
}
```
<sup><a href='/examples/Debugging/Program.cs#L26-L37' title='Snippet source file'>snippet source</a> | <a href='#snippet-debug-mode' title='Start of snippet'>anchor</a></sup>
<!-- endSnippet -->

See [Debugging](docs/articles/debugging.md) and [Options](docs/articles/options.md).

## Site extractors

Pages from sites such as GitHub, Reddit, Hacker News, YouTube, Wikipedia, and X have their own extractors, picked from the URL. See [Site extractors](docs/articles/extractors.md).

## CLI

```shell
dotnet tool install -g Defuddle.Cli
defuddle parse https://example.com/article --markdown
curl -L https://stephango.com/saw | defuddle parse --json
```

The tool needs the .NET 10 runtime. It parses a file, a URL, or HTML on standard input. See [CLI](docs/articles/cli.md) for every option.

## Coming from JavaScript

[Migrating from upstream](docs/articles/migrating.md) maps the JavaScript names to the C# ones.

## Contributing

See [CONTRIBUTING.md](CONTRIBUTING.md).

## License

MIT. Defuddle is Copyright (c) 2025 Steph Ango (@kepano). The .NET port is Copyright (c) 2026 Darío Kondratiuk. See [LICENSE](LICENSE) and [NOTICE](NOTICE).
