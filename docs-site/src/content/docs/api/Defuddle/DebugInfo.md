---
title: "DebugInfo"
description: "Debug information of a parse. Maps to DebugInfo."
editUrl: false
prev: false
next: false
sidebar:
  label: "DebugInfo"
  hidden: true
---

<a id="Defuddle_DebugInfo"></a>

Namespace: [Defuddle](/api/Defuddle/)


```csharp
public sealed class DebugInfo
```


Debug information of a parse. Maps to `DebugInfo`.

**Inheritance:** [object](https://learn.microsoft.com/dotnet/api/system.object)

[View source](https://github.com/hardkoded/defuddle-dotnet/blob/main/src/Defuddle/DefuddleResponse.cs#L32)

## Properties

<a id="Defuddle_DebugInfo_ContentSelector_"></a>
<a id="Defuddle_DebugInfo_ContentSelector"></a>

### ContentSelector


```csharp
public string ContentSelector { get; set; }
```


CSS selector of the element chosen as the main content.

**Value:** [string](https://learn.microsoft.com/dotnet/api/system.string)

[View source](https://github.com/hardkoded/defuddle-dotnet/blob/main/src/Defuddle/DefuddleResponse.cs#L35)

<a id="Defuddle_DebugInfo_Errors_"></a>
<a id="Defuddle_DebugInfo_Errors"></a>

### Errors


```csharp
public IReadOnlyList<string>? Errors { get; set; }
```


Errors that were caught during the parse.

**Value:** [IReadOnlyList&lt;string&gt;](https://learn.microsoft.com/dotnet/api/system.collections.generic.ireadonlylist-1)

[View source](https://github.com/hardkoded/defuddle-dotnet/blob/main/src/Defuddle/DefuddleResponse.cs#L41)

<a id="Defuddle_DebugInfo_Removals_"></a>
<a id="Defuddle_DebugInfo_Removals"></a>

### Removals


```csharp
public IReadOnlyList<DebugRemoval> Removals { get; set; }
```


The elements the pipeline removed.

**Value:** [IReadOnlyList&lt;DebugRemoval&gt;](https://learn.microsoft.com/dotnet/api/system.collections.generic.ireadonlylist-1)

[View source](https://github.com/hardkoded/defuddle-dotnet/blob/main/src/Defuddle/DefuddleResponse.cs#L38)
