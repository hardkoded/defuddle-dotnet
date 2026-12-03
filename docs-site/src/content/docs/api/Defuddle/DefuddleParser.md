---
title: "DefuddleParser"
description: "Extracts the main content and the metadata of a page. Maps to the Defuddle class of defuddle.ts."
editUrl: false
prev: false
next: false
sidebar:
  label: "DefuddleParser"
  hidden: true
---

<a id="Defuddle_DefuddleParser"></a>

Namespace: [Defuddle](/api/Defuddle/)


```csharp
public sealed class DefuddleParser
```


Extracts the main content and the metadata of a page. Maps to the `Defuddle` class of `defuddle.ts`.

**Inheritance:** [object](https://learn.microsoft.com/dotnet/api/system.object)

Parsing never changes the document it was given. An instance is not thread safe.

[View source](https://github.com/hardkoded/defuddle-dotnet/blob/main/src/Defuddle/DefuddleParser.Images.cs#L12)

## Constructors

<a id="Defuddle_DefuddleParser__ctor_"></a>
<a id="Defuddle_DefuddleParser__ctor_AngleSharp_Dom_IDocument_Defuddle_DefuddleOptions_"></a>

### DefuddleParser(IDocument, DefuddleOptions?)


```csharp
public DefuddleParser(IDocument document, DefuddleOptions? options = null)
```


Creates a parser of a document.

**Parameters**

| Name | Type | Description |
| --- | --- | --- |
| `document` | `IDocument` | The document to parse. It is not modified. |
| `options` | [DefuddleOptions](/api/Defuddle/DefuddleOptions/) | Options of the parse. |

[View source](https://github.com/hardkoded/defuddle-dotnet/blob/main/src/Defuddle/DefuddleParser.cs#L52)

## Methods

<a id="Defuddle_DefuddleParser_Parse_"></a>
<a id="Defuddle_DefuddleParser_Parse"></a>

### Parse()


```csharp
public DefuddleResponse Parse()
```


Parses the document and extracts its main content. Asynchronous extractors do not run, and the content is not converted
to Markdown.

**Returns:** [DefuddleResponse](/api/Defuddle/DefuddleResponse/) — The extracted content and metadata.

[View source](https://github.com/hardkoded/defuddle-dotnet/blob/main/src/Defuddle/DefuddleParser.cs#L92)

<a id="Defuddle_DefuddleParser_ParseAsync_"></a>
<a id="Defuddle_DefuddleParser_ParseAsync_System_Threading_CancellationToken_"></a>

### ParseAsync(CancellationToken)


```csharp
public Task<DefuddleResponse> ParseAsync(CancellationToken cancellationToken = default)
```


Parses the document, running the asynchronous extractors: those that are preferred over the page content (such as
YouTube transcripts) first, and the others when the page has no content. Applies the Markdown options. Maps to the
Node entry point and `parseAsync`.

**Parameters**

| Name | Type | Description |
| --- | --- | --- |
| `cancellationToken` | [CancellationToken](https://learn.microsoft.com/dotnet/api/system.threading.cancellationtoken) | Cancels the requests of the extractors. |

**Returns:** [Task&lt;DefuddleResponse&gt;](https://learn.microsoft.com/dotnet/api/system.threading.tasks.task-1) — The extracted content and metadata.

[View source](https://github.com/hardkoded/defuddle-dotnet/blob/main/src/Defuddle/DefuddleParser.cs#L105)

<a id="Defuddle_DefuddleParser_ParseHtml_"></a>
<a id="Defuddle_DefuddleParser_ParseHtml_System_String_Defuddle_DefuddleOptions_"></a>

### ParseHtml(string, DefuddleOptions?)


```csharp
public static DefuddleResponse ParseHtml(string html, DefuddleOptions? options = null)
```


Parses an HTML string and extracts its main content, applying the Markdown options.

**Parameters**

| Name | Type | Description |
| --- | --- | --- |
| `html` | [string](https://learn.microsoft.com/dotnet/api/system.string) | The HTML of the page. |
| `options` | [DefuddleOptions](/api/Defuddle/DefuddleOptions/) | Options of the parse. |

**Returns:** [DefuddleResponse](/api/Defuddle/DefuddleResponse/) — The extracted content and metadata.

[View source](https://github.com/hardkoded/defuddle-dotnet/blob/main/src/Defuddle/DefuddleParser.cs#L63)

<a id="Defuddle_DefuddleParser_ParseHtmlAsync_"></a>
<a id="Defuddle_DefuddleParser_ParseHtmlAsync_System_String_Defuddle_DefuddleOptions_System_Threading_CancellationToken_"></a>

### ParseHtmlAsync(string, DefuddleOptions?, CancellationToken)


```csharp
public static Task<DefuddleResponse> ParseHtmlAsync(string html, DefuddleOptions? options = null, CancellationToken cancellationToken = default)
```


Parses an HTML string and extracts its main content, running the asynchronous extractors and applying the Markdown
options.

**Parameters**

| Name | Type | Description |
| --- | --- | --- |
| `html` | [string](https://learn.microsoft.com/dotnet/api/system.string) | The HTML of the page. |
| `options` | [DefuddleOptions](/api/Defuddle/DefuddleOptions/) | Options of the parse. |
| `cancellationToken` | [CancellationToken](https://learn.microsoft.com/dotnet/api/system.threading.cancellationtoken) | Cancels the requests of the extractors. |

**Returns:** [Task&lt;DefuddleResponse&gt;](https://learn.microsoft.com/dotnet/api/system.threading.tasks.task-1) — The extracted content and metadata.

[View source](https://github.com/hardkoded/defuddle-dotnet/blob/main/src/Defuddle/DefuddleParser.cs#L81)
