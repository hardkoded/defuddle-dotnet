---
title: "DefuddleOptions"
description: "Options for the HTML content extractor. Options that control the output format, logging, or network access are set by the tool. Maps to DefuddleOptions."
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


Options for the HTML content extractor. Options that control the output format, logging, or network access are set by the tool.
Maps to `DefuddleOptions`.

**Inheritance:** [object](https://learn.microsoft.com/dotnet/api/system.object)

[View source](https://github.com/hardkoded/defuddle-dotnet/blob/main/src/Defuddle/DefuddleOptions.cs#L26)

## Properties

<a id="Defuddle_DefuddleOptions_ContentSelector_"></a>
<a id="Defuddle_DefuddleOptions_ContentSelector"></a>

### ContentSelector


```csharp
public string? ContentSelector { get; set; }
```


CSS selector of the element that holds the main content. By default the extractor picks it.

**Value:** [string](https://learn.microsoft.com/dotnet/api/system.string)

[View source](https://github.com/hardkoded/defuddle-dotnet/blob/main/src/Defuddle/DefuddleOptions.cs#L29)

<a id="Defuddle_DefuddleOptions_IncludeReplies_"></a>
<a id="Defuddle_DefuddleOptions_IncludeReplies"></a>

### IncludeReplies


```csharp
public IncludeReplies? IncludeReplies { get; set; }
```


Which replies to include in the extracted content. Defaults to [Extractors](/api/Defuddle/IncludeReplies/#Defuddle_IncludeReplies_Extractors). Replies come from
site-specific extractors, which are not ported, so it has no effect on the extracted content yet.

**Value:** `IncludeReplies?`

[View source](https://github.com/hardkoded/defuddle-dotnet/blob/main/src/Defuddle/DefuddleOptions.cs#L41)

<a id="Defuddle_DefuddleOptions_Language_"></a>
<a id="Defuddle_DefuddleOptions_Language"></a>

### Language


```csharp
public string? Language { get; set; }
```


Preferred language of the content (a BCP 47 tag such as `en`, `fr` or `ja`). Defuddle uses it to pick the
language of site-specific extractors, which are not ported, so it has no effect on the extracted content yet.

**Value:** [string](https://learn.microsoft.com/dotnet/api/system.string)

[View source](https://github.com/hardkoded/defuddle-dotnet/blob/main/src/Defuddle/DefuddleOptions.cs#L35)

<a id="Defuddle_DefuddleOptions_RemoveContentPatterns_"></a>
<a id="Defuddle_DefuddleOptions_RemoveContentPatterns"></a>

### RemoveContentPatterns


```csharp
public bool RemoveContentPatterns { get; set; }
```


Remove elements by content patterns (read time, boilerplate, article cards, metadata). Defaults to `true`.

**Value:** [bool](https://learn.microsoft.com/dotnet/api/system.boolean)

[View source](https://github.com/hardkoded/defuddle-dotnet/blob/main/src/Defuddle/DefuddleOptions.cs#L59)

<a id="Defuddle_DefuddleOptions_RemoveExactSelectors_"></a>
<a id="Defuddle_DefuddleOptions_RemoveExactSelectors"></a>

### RemoveExactSelectors


```csharp
public bool RemoveExactSelectors { get; set; }
```


Remove elements that match the exact clutter selectors (ads, social widgets, ...). Defaults to `true`.

**Value:** [bool](https://learn.microsoft.com/dotnet/api/system.boolean)

[View source](https://github.com/hardkoded/defuddle-dotnet/blob/main/src/Defuddle/DefuddleOptions.cs#L65)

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

[View source](https://github.com/hardkoded/defuddle-dotnet/blob/main/src/Defuddle/DefuddleOptions.cs#L50)

<a id="Defuddle_DefuddleOptions_RemoveLowScoring_"></a>
<a id="Defuddle_DefuddleOptions_RemoveLowScoring"></a>

### RemoveLowScoring


```csharp
public bool RemoveLowScoring { get; set; }
```


Remove non-content blocks by scoring (link density, text ratios, navigation indicators). Defaults to `true`.

**Value:** [bool](https://learn.microsoft.com/dotnet/api/system.boolean)

[View source](https://github.com/hardkoded/defuddle-dotnet/blob/main/src/Defuddle/DefuddleOptions.cs#L62)

<a id="Defuddle_DefuddleOptions_RemovePartialSelectors_"></a>
<a id="Defuddle_DefuddleOptions_RemovePartialSelectors"></a>

### RemovePartialSelectors


```csharp
public bool RemovePartialSelectors { get; set; }
```


Remove elements whose class, id or test attributes contain a clutter pattern. Defaults to `true`.

**Value:** [bool](https://learn.microsoft.com/dotnet/api/system.boolean)

[View source](https://github.com/hardkoded/defuddle-dotnet/blob/main/src/Defuddle/DefuddleOptions.cs#L68)

<a id="Defuddle_DefuddleOptions_RemoveSmallImages_"></a>
<a id="Defuddle_DefuddleOptions_RemoveSmallImages"></a>

### RemoveSmallImages


```csharp
public bool RemoveSmallImages { get; set; }
```


Remove small images (icons, tracking pixels) and images without a usable source. Defaults to `true`.

**Value:** [bool](https://learn.microsoft.com/dotnet/api/system.boolean)

[View source](https://github.com/hardkoded/defuddle-dotnet/blob/main/src/Defuddle/DefuddleOptions.cs#L56)

<a id="Defuddle_DefuddleOptions_Standardize_"></a>
<a id="Defuddle_DefuddleOptions_Standardize"></a>

### Standardize


```csharp
public bool Standardize { get; set; }
```


Standardize the extracted content: heading, link, list, table and attribute normalization before the markdown conversion.
Defaults to `true`.

**Value:** [bool](https://learn.microsoft.com/dotnet/api/system.boolean)

[View source](https://github.com/hardkoded/defuddle-dotnet/blob/main/src/Defuddle/DefuddleOptions.cs#L47)
