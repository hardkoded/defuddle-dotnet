---
title: "MarkdownConverter"
description: "Converts HTML to Markdown. Maps to createMarkdownContent in markdown.ts."
editUrl: false
prev: false
next: false
sidebar:
  label: "MarkdownConverter"
  hidden: true
---

<a id="Defuddle_MarkdownConverter"></a>

Namespace: [Defuddle](/api/Defuddle/)


```csharp
public static class MarkdownConverter
```


Converts HTML to Markdown. Maps to `createMarkdownContent` in `markdown.ts`.

**Inheritance:** [object](https://learn.microsoft.com/dotnet/api/system.object)

[View source](https://github.com/hardkoded/defuddle-dotnet/blob/main/src/Defuddle/MarkdownConverter.cs#L8)

## Methods

<a id="Defuddle_MarkdownConverter_CreateMarkdownContent_"></a>
<a id="Defuddle_MarkdownConverter_CreateMarkdownContent_System_String_System_String_"></a>

### CreateMarkdownContent(string, string)


```csharp
public static string CreateMarkdownContent(string html, string url = "")
```


Converts the HTML of extracted content to Markdown.

**Parameters**

| Name | Type | Description |
| --- | --- | --- |
| `html` | [string](https://learn.microsoft.com/dotnet/api/system.string) | The HTML to convert. |
| `url` | [string](https://learn.microsoft.com/dotnet/api/system.string) | URL of the page. Not used by the conversion, as upstream. |

**Returns:** [string](https://learn.microsoft.com/dotnet/api/system.string)

[View source](https://github.com/hardkoded/defuddle-dotnet/blob/main/src/Defuddle/MarkdownConverter.cs#L13)
