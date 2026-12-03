---
title: "DefuddleResponse"
description: "The result of a parse. Maps to DefuddleResponse."
editUrl: false
prev: false
next: false
sidebar:
  label: "DefuddleResponse"
  hidden: true
---

<a id="Defuddle_DefuddleResponse"></a>

Namespace: [Defuddle](/api/Defuddle/)


```csharp
public sealed class DefuddleResponse
```


The result of a parse. Maps to `DefuddleResponse`.

**Inheritance:** [object](https://learn.microsoft.com/dotnet/api/system.object)

[View source](https://github.com/hardkoded/defuddle-dotnet/blob/main/src/Defuddle/DefuddleResponse.cs#L45)

## Properties

<a id="Defuddle_DefuddleResponse_Author_"></a>
<a id="Defuddle_DefuddleResponse_Author"></a>

### Author


```csharp
public string Author { get; set; }
```


Author of the page.

**Value:** [string](https://learn.microsoft.com/dotnet/api/system.string)

[View source](https://github.com/hardkoded/defuddle-dotnet/blob/main/src/Defuddle/DefuddleResponse.cs#L72)

<a id="Defuddle_DefuddleResponse_Content_"></a>
<a id="Defuddle_DefuddleResponse_Content"></a>

### Content


```csharp
public string Content { get; set; }
```


The cleaned HTML of the main content, or Markdown when [Markdown](/api/Defuddle/DefuddleOptions/#Defuddle_DefuddleOptions_Markdown) is set.

**Value:** [string](https://learn.microsoft.com/dotnet/api/system.string)

[View source](https://github.com/hardkoded/defuddle-dotnet/blob/main/src/Defuddle/DefuddleResponse.cs#L84)

<a id="Defuddle_DefuddleResponse_ContentMarkdown_"></a>
<a id="Defuddle_DefuddleResponse_ContentMarkdown"></a>

### ContentMarkdown


```csharp
public string? ContentMarkdown { get; set; }
```


The content as Markdown, when [SeparateMarkdown](/api/Defuddle/DefuddleOptions/#Defuddle_DefuddleOptions_SeparateMarkdown) is set.

**Value:** [string](https://learn.microsoft.com/dotnet/api/system.string)

[View source](https://github.com/hardkoded/defuddle-dotnet/blob/main/src/Defuddle/DefuddleResponse.cs#L87)

<a id="Defuddle_DefuddleResponse_Debug_"></a>
<a id="Defuddle_DefuddleResponse_Debug"></a>

### Debug


```csharp
public DebugInfo? Debug { get; set; }
```


Debug information, when [Debug](/api/Defuddle/DefuddleOptions/#Defuddle_DefuddleOptions_Debug) is set.

**Value:** [DebugInfo](/api/Defuddle/DebugInfo/)

[View source](https://github.com/hardkoded/defuddle-dotnet/blob/main/src/Defuddle/DefuddleResponse.cs#L96)

<a id="Defuddle_DefuddleResponse_Description_"></a>
<a id="Defuddle_DefuddleResponse_Description"></a>

### Description


```csharp
public string Description { get; set; }
```


Description or summary of the page.

**Value:** [string](https://learn.microsoft.com/dotnet/api/system.string)

[View source](https://github.com/hardkoded/defuddle-dotnet/blob/main/src/Defuddle/DefuddleResponse.cs#L51)

<a id="Defuddle_DefuddleResponse_Domain_"></a>
<a id="Defuddle_DefuddleResponse_Domain"></a>

### Domain


```csharp
public string Domain { get; set; }
```


Domain name of the page.

**Value:** [string](https://learn.microsoft.com/dotnet/api/system.string)

[View source](https://github.com/hardkoded/defuddle-dotnet/blob/main/src/Defuddle/DefuddleResponse.cs#L54)

<a id="Defuddle_DefuddleResponse_ExtractorType_"></a>
<a id="Defuddle_DefuddleResponse_ExtractorType"></a>

### ExtractorType


```csharp
public string? ExtractorType { get; set; }
```


Name of the site extractor that produced the content.

**Value:** [string](https://learn.microsoft.com/dotnet/api/system.string)

[View source](https://github.com/hardkoded/defuddle-dotnet/blob/main/src/Defuddle/DefuddleResponse.cs#L90)

<a id="Defuddle_DefuddleResponse_Favicon_"></a>
<a id="Defuddle_DefuddleResponse_Favicon"></a>

### Favicon


```csharp
public string Favicon { get; set; }
```


URL of the favicon.

**Value:** [string](https://learn.microsoft.com/dotnet/api/system.string)

[View source](https://github.com/hardkoded/defuddle-dotnet/blob/main/src/Defuddle/DefuddleResponse.cs#L57)

<a id="Defuddle_DefuddleResponse_Image_"></a>
<a id="Defuddle_DefuddleResponse_Image"></a>

### Image


```csharp
public string Image { get; set; }
```


URL of the main image.

**Value:** [string](https://learn.microsoft.com/dotnet/api/system.string)

[View source](https://github.com/hardkoded/defuddle-dotnet/blob/main/src/Defuddle/DefuddleResponse.cs#L60)

<a id="Defuddle_DefuddleResponse_Language_"></a>
<a id="Defuddle_DefuddleResponse_Language"></a>

### Language


```csharp
public string Language { get; set; }
```


Language of the page (BCP 47).

**Value:** [string](https://learn.microsoft.com/dotnet/api/system.string)

[View source](https://github.com/hardkoded/defuddle-dotnet/blob/main/src/Defuddle/DefuddleResponse.cs#L63)

<a id="Defuddle_DefuddleResponse_MetaTags_"></a>
<a id="Defuddle_DefuddleResponse_MetaTags"></a>

### MetaTags


```csharp
public IReadOnlyList<MetaTagItem>? MetaTags { get; set; }
```


The `meta` tags of the page.

**Value:** [IReadOnlyList&lt;MetaTagItem&gt;](https://learn.microsoft.com/dotnet/api/system.collections.generic.ireadonlylist-1)

[View source](https://github.com/hardkoded/defuddle-dotnet/blob/main/src/Defuddle/DefuddleResponse.cs#L93)

<a id="Defuddle_DefuddleResponse_ParseTime_"></a>
<a id="Defuddle_DefuddleResponse_ParseTime"></a>

### ParseTime


```csharp
public long ParseTime { get; set; }
```


Time the parse took, in milliseconds.

**Value:** [long](https://learn.microsoft.com/dotnet/api/system.int64)

[View source](https://github.com/hardkoded/defuddle-dotnet/blob/main/src/Defuddle/DefuddleResponse.cs#L66)

<a id="Defuddle_DefuddleResponse_Profile_"></a>
<a id="Defuddle_DefuddleResponse_Profile"></a>

### Profile


```csharp
public IReadOnlyDictionary<string, double>? Profile { get; set; }
```


Time of each pipeline step in milliseconds, when [Profile](/api/Defuddle/DefuddleOptions/#Defuddle_DefuddleOptions_Profile) is set.

**Value:** [IReadOnlyDictionary&lt;string, double&gt;](https://learn.microsoft.com/dotnet/api/system.collections.generic.ireadonlydictionary-2)

[View source](https://github.com/hardkoded/defuddle-dotnet/blob/main/src/Defuddle/DefuddleResponse.cs#L99)

<a id="Defuddle_DefuddleResponse_Published_"></a>
<a id="Defuddle_DefuddleResponse_Published"></a>

### Published


```csharp
public string Published { get; set; }
```


Publication date of the page.

**Value:** [string](https://learn.microsoft.com/dotnet/api/system.string)

[View source](https://github.com/hardkoded/defuddle-dotnet/blob/main/src/Defuddle/DefuddleResponse.cs#L69)

<a id="Defuddle_DefuddleResponse_SchemaOrgData_"></a>
<a id="Defuddle_DefuddleResponse_SchemaOrgData"></a>

### SchemaOrgData


```csharp
public JsonNode? SchemaOrgData { get; set; }
```


The schema.org JSON-LD data of the page.

**Value:** [JsonNode](https://learn.microsoft.com/dotnet/api/system.text.json.nodes.jsonnode)

[View source](https://github.com/hardkoded/defuddle-dotnet/blob/main/src/Defuddle/DefuddleResponse.cs#L78)

<a id="Defuddle_DefuddleResponse_Site_"></a>
<a id="Defuddle_DefuddleResponse_Site"></a>

### Site


```csharp
public string Site { get; set; }
```


Name of the site.

**Value:** [string](https://learn.microsoft.com/dotnet/api/system.string)

[View source](https://github.com/hardkoded/defuddle-dotnet/blob/main/src/Defuddle/DefuddleResponse.cs#L75)

<a id="Defuddle_DefuddleResponse_Title_"></a>
<a id="Defuddle_DefuddleResponse_Title"></a>

### Title


```csharp
public string Title { get; set; }
```


Title of the page.

**Value:** [string](https://learn.microsoft.com/dotnet/api/system.string)

[View source](https://github.com/hardkoded/defuddle-dotnet/blob/main/src/Defuddle/DefuddleResponse.cs#L48)

<a id="Defuddle_DefuddleResponse_Variables_"></a>
<a id="Defuddle_DefuddleResponse_Variables"></a>

### Variables


```csharp
public IReadOnlyDictionary<string, string>? Variables { get; set; }
```


Custom variables of the site extractor.

**Value:** [IReadOnlyDictionary&lt;string, string&gt;](https://learn.microsoft.com/dotnet/api/system.collections.generic.ireadonlydictionary-2)

[View source](https://github.com/hardkoded/defuddle-dotnet/blob/main/src/Defuddle/DefuddleResponse.cs#L102)

<a id="Defuddle_DefuddleResponse_WordCount_"></a>
<a id="Defuddle_DefuddleResponse_WordCount"></a>

### WordCount


```csharp
public int WordCount { get; set; }
```


Number of words in the extracted content.

**Value:** [int](https://learn.microsoft.com/dotnet/api/system.int32)

[View source](https://github.com/hardkoded/defuddle-dotnet/blob/main/src/Defuddle/DefuddleResponse.cs#L81)
