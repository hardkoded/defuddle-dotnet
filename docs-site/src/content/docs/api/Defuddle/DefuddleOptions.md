---
title: "DefuddleOptions"
description: "Options of DefuddleParser. Maps to DefuddleOptions."
editUrl: false
prev: false
next: false
sidebar:
  label: "DefuddleOptions"
  hidden: true
---

<a id="Defuddle_DefuddleOptions"></a>

Namespace: [Defuddle](/api/Defuddle/)


```csharp
public sealed class DefuddleOptions
```


Options of [DefuddleParser](/api/Defuddle/DefuddleParser/). Maps to `DefuddleOptions`.

**Inheritance:** [object](https://learn.microsoft.com/dotnet/api/system.object)

[View source](https://github.com/hardkoded/defuddle-dotnet/blob/main/src/Defuddle/DefuddleOptions.cs#L23)

## Properties

<a id="Defuddle_DefuddleOptions_ContentSelector_"></a>
<a id="Defuddle_DefuddleOptions_ContentSelector"></a>

### ContentSelector


```csharp
public string? ContentSelector { get; set; }
```


CSS selector of the element that holds the main content, bypassing the auto-detection.

**Value:** [string](https://learn.microsoft.com/dotnet/api/system.string)

[View source](https://github.com/hardkoded/defuddle-dotnet/blob/main/src/Defuddle/DefuddleOptions.cs#L68)

<a id="Defuddle_DefuddleOptions_Debug_"></a>
<a id="Defuddle_DefuddleOptions_Debug"></a>

### Debug


```csharp
public bool Debug { get; set; }
```


Return debug information in the response and skip some cleanup that would hide the page structure. Defaults to `false`.

**Value:** [bool](https://learn.microsoft.com/dotnet/api/system.boolean)

[View source](https://github.com/hardkoded/defuddle-dotnet/blob/main/src/Defuddle/DefuddleOptions.cs#L26)

<a id="Defuddle_DefuddleOptions_HttpClient_"></a>
<a id="Defuddle_DefuddleOptions_HttpClient"></a>

### HttpClient


```csharp
public HttpClient? HttpClient { get; set; }
```


The client used for every request extractors make (for example YouTube transcripts or Reddit comments). Stands for the
`fetch` option. A shared client is used by default.

**Value:** [HttpClient](https://learn.microsoft.com/dotnet/api/system.net.http.httpclient)

[View source](https://github.com/hardkoded/defuddle-dotnet/blob/main/src/Defuddle/DefuddleOptions.cs#L86)

<a id="Defuddle_DefuddleOptions_IncludeReplies_"></a>
<a id="Defuddle_DefuddleOptions_IncludeReplies"></a>

### IncludeReplies


```csharp
public IncludeReplies IncludeReplies { get; set; }
```


Which replies to include in the extracted content. Defaults to [Extractors](/api/Defuddle/IncludeReplies/#Defuddle_IncludeReplies_Extractors).

**Value:** [IncludeReplies](/api/Defuddle/IncludeReplies/)

[View source](https://github.com/hardkoded/defuddle-dotnet/blob/main/src/Defuddle/DefuddleOptions.cs#L77)

<a id="Defuddle_DefuddleOptions_Language_"></a>
<a id="Defuddle_DefuddleOptions_Language"></a>

### Language


```csharp
public string? Language { get; set; }
```


Preferred language of the content (a BCP 47 tag such as `en`, `fr` or `ja`). Sent as the
`Accept-Language` header and used to select transcript tracks in extractors such as YouTube.

**Value:** [string](https://learn.microsoft.com/dotnet/api/system.string)

[View source](https://github.com/hardkoded/defuddle-dotnet/blob/main/src/Defuddle/DefuddleOptions.cs#L74)

<a id="Defuddle_DefuddleOptions_Markdown_"></a>
<a id="Defuddle_DefuddleOptions_Markdown"></a>

### Markdown


```csharp
public bool Markdown { get; set; }
```


Convert [Content](/api/Defuddle/DefuddleResponse/#Defuddle_DefuddleResponse_Content) to Markdown. Defaults to `false`.

**Value:** [bool](https://learn.microsoft.com/dotnet/api/system.boolean)

[View source](https://github.com/hardkoded/defuddle-dotnet/blob/main/src/Defuddle/DefuddleOptions.cs#L32)

<a id="Defuddle_DefuddleOptions_Profile_"></a>
<a id="Defuddle_DefuddleOptions_Profile"></a>

### Profile


```csharp
public bool Profile { get; set; }
```


Collect per-step timings in [Profile](/api/Defuddle/DefuddleResponse/#Defuddle_DefuddleResponse_Profile). Defaults to `false`.

**Value:** [bool](https://learn.microsoft.com/dotnet/api/system.boolean)

[View source](https://github.com/hardkoded/defuddle-dotnet/blob/main/src/Defuddle/DefuddleOptions.cs#L80)

<a id="Defuddle_DefuddleOptions_RemoveContentPatterns_"></a>
<a id="Defuddle_DefuddleOptions_RemoveContentPatterns"></a>

### RemoveContentPatterns


```csharp
public bool RemoveContentPatterns { get; set; }
```


Remove elements by content patterns (read time, boilerplate, article cards). Defaults to `true`.

**Value:** [bool](https://learn.microsoft.com/dotnet/api/system.boolean)

[View source](https://github.com/hardkoded/defuddle-dotnet/blob/main/src/Defuddle/DefuddleOptions.cs#L65)

<a id="Defuddle_DefuddleOptions_RemoveExactSelectors_"></a>
<a id="Defuddle_DefuddleOptions_RemoveExactSelectors"></a>

### RemoveExactSelectors


```csharp
public bool RemoveExactSelectors { get; set; }
```


Remove elements that match the exact clutter selectors (ads, social widgets, ...). Defaults to `true`.

**Value:** [bool](https://learn.microsoft.com/dotnet/api/system.boolean)

[View source](https://github.com/hardkoded/defuddle-dotnet/blob/main/src/Defuddle/DefuddleOptions.cs#L38)

<a id="Defuddle_DefuddleOptions_RemoveHiddenElements_"></a>
<a id="Defuddle_DefuddleOptions_RemoveHiddenElements"></a>

### RemoveHiddenElements


```csharp
public bool RemoveHiddenElements { get; set; }
```


Remove elements that are hidden from view. Defaults to `true`.

**Value:** [bool](https://learn.microsoft.com/dotnet/api/system.boolean)

[View source](https://github.com/hardkoded/defuddle-dotnet/blob/main/src/Defuddle/DefuddleOptions.cs#L53)

<a id="Defuddle_DefuddleOptions_RemoveImages_"></a>
<a id="Defuddle_DefuddleOptions_RemoveImages"></a>

### RemoveImages


```csharp
public bool RemoveImages { get; set; }
```


Remove images from the result. Defaults to `false`.

**Value:** [bool](https://learn.microsoft.com/dotnet/api/system.boolean)

[View source](https://github.com/hardkoded/defuddle-dotnet/blob/main/src/Defuddle/DefuddleOptions.cs#L44)

<a id="Defuddle_DefuddleOptions_RemoveLowScoring_"></a>
<a id="Defuddle_DefuddleOptions_RemoveLowScoring"></a>

### RemoveLowScoring


```csharp
public bool RemoveLowScoring { get; set; }
```


Remove non-content blocks by scoring (link density, text ratios, navigation indicators). Defaults to `true`.

**Value:** [bool](https://learn.microsoft.com/dotnet/api/system.boolean)

[View source](https://github.com/hardkoded/defuddle-dotnet/blob/main/src/Defuddle/DefuddleOptions.cs#L56)

<a id="Defuddle_DefuddleOptions_RemovePartialSelectors_"></a>
<a id="Defuddle_DefuddleOptions_RemovePartialSelectors"></a>

### RemovePartialSelectors


```csharp
public bool RemovePartialSelectors { get; set; }
```


Remove elements whose class, id or test attributes contain a clutter pattern. Defaults to `true`.

**Value:** [bool](https://learn.microsoft.com/dotnet/api/system.boolean)

[View source](https://github.com/hardkoded/defuddle-dotnet/blob/main/src/Defuddle/DefuddleOptions.cs#L41)

<a id="Defuddle_DefuddleOptions_RemoveSmallImages_"></a>
<a id="Defuddle_DefuddleOptions_RemoveSmallImages"></a>

### RemoveSmallImages


```csharp
public bool RemoveSmallImages { get; set; }
```


Remove small images (icons, tracking pixels) and images without a usable source. Defaults to `true`.

**Value:** [bool](https://learn.microsoft.com/dotnet/api/system.boolean)

[View source](https://github.com/hardkoded/defuddle-dotnet/blob/main/src/Defuddle/DefuddleOptions.cs#L59)

<a id="Defuddle_DefuddleOptions_SeparateMarkdown_"></a>
<a id="Defuddle_DefuddleOptions_SeparateMarkdown"></a>

### SeparateMarkdown


```csharp
public bool SeparateMarkdown { get; set; }
```


Include Markdown in [ContentMarkdown](/api/Defuddle/DefuddleResponse/#Defuddle_DefuddleResponse_ContentMarkdown). Defaults to `false`.

**Value:** [bool](https://learn.microsoft.com/dotnet/api/system.boolean)

[View source](https://github.com/hardkoded/defuddle-dotnet/blob/main/src/Defuddle/DefuddleOptions.cs#L35)

<a id="Defuddle_DefuddleOptions_Standardize_"></a>
<a id="Defuddle_DefuddleOptions_Standardize"></a>

### Standardize


```csharp
public bool Standardize { get; set; }
```


Standardize the extracted content (footnotes, headings, code blocks, etc.). Defaults to `true`.

**Value:** [bool](https://learn.microsoft.com/dotnet/api/system.boolean)

[View source](https://github.com/hardkoded/defuddle-dotnet/blob/main/src/Defuddle/DefuddleOptions.cs#L62)

<a id="Defuddle_DefuddleOptions_Url_"></a>
<a id="Defuddle_DefuddleOptions_Url"></a>

### Url


```csharp
public string? Url { get; set; }
```


URL of the page being parsed. Defaults to the URL of the document.

**Value:** [string](https://learn.microsoft.com/dotnet/api/system.string)

[View source](https://github.com/hardkoded/defuddle-dotnet/blob/main/src/Defuddle/DefuddleOptions.cs#L29)

<a id="Defuddle_DefuddleOptions_UseAsync_"></a>
<a id="Defuddle_DefuddleOptions_UseAsync"></a>

### UseAsync


```csharp
public bool UseAsync { get; set; }
```


Allow async extractors to fetch content from third-party APIs when no content can be extracted from the local HTML.
Only the asynchronous methods fetch. Defaults to `true`.

**Value:** [bool](https://learn.microsoft.com/dotnet/api/system.boolean)

[View source](https://github.com/hardkoded/defuddle-dotnet/blob/main/src/Defuddle/DefuddleOptions.cs#L50)
