---
title: "IncludeReplies"
description: "Which replies the extractor includes. Maps to the includeReplies option of defuddle (boolean | 'extractors')."
editUrl: false
prev: false
next: false
sidebar:
  label: "IncludeReplies"
  hidden: true
---

<a id="Defuddle_IncludeReplies"></a>

Namespace: [Defuddle](/api/Defuddle/)


```csharp
public enum IncludeReplies
```


Which replies the extractor includes. Maps to the `includeReplies` option of defuddle (`boolean | 'extractors'`).

[View source](https://github.com/hardkoded/defuddle-dotnet/blob/main/src/Defuddle/DefuddleOptions.cs#L10)

## Fields

<a id="Defuddle_IncludeReplies_All"></a>

### All


```csharp
All = 1
```


Include all replies, including page comment sections. Maps to `true`.

**Value:** [IncludeReplies](./)

[View source](https://github.com/hardkoded/defuddle-dotnet/blob/main/src/Defuddle/DefuddleOptions.cs#L16)

<a id="Defuddle_IncludeReplies_Extractors"></a>

### Extractors


```csharp
Extractors = 0
```


Include replies from site-specific extractors (such as Reddit, GitHub, Hacker News). This is the default.

**Value:** [IncludeReplies](./)

[View source](https://github.com/hardkoded/defuddle-dotnet/blob/main/src/Defuddle/DefuddleOptions.cs#L13)

<a id="Defuddle_IncludeReplies_None"></a>

### None


```csharp
None = 2
```


Exclude all replies. Maps to `false`.

**Value:** [IncludeReplies](./)

[View source](https://github.com/hardkoded/defuddle-dotnet/blob/main/src/Defuddle/DefuddleOptions.cs#L19)
