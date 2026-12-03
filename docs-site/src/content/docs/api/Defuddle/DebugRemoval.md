---
title: "DebugRemoval"
description: "One element the pipeline removed. Maps to DebugRemoval."
editUrl: false
prev: false
next: false
sidebar:
  label: "DebugRemoval"
  hidden: true
---

<a id="Defuddle_DebugRemoval"></a>

Namespace: [Defuddle](/api/Defuddle/)


```csharp
public sealed class DebugRemoval
```


One element the pipeline removed. Maps to `DebugRemoval`.

**Inheritance:** [object](https://learn.microsoft.com/dotnet/api/system.object)

[View source](https://github.com/hardkoded/defuddle-dotnet/blob/main/src/Defuddle/DefuddleResponse.cs#L16)

## Properties

<a id="Defuddle_DebugRemoval_Reason_"></a>
<a id="Defuddle_DebugRemoval_Reason"></a>

### Reason


```csharp
public string? Reason { get; set; }
```


Why the element was removed.

**Value:** [string](https://learn.microsoft.com/dotnet/api/system.string)

[View source](https://github.com/hardkoded/defuddle-dotnet/blob/main/src/Defuddle/DefuddleResponse.cs#L25)

<a id="Defuddle_DebugRemoval_Selector_"></a>
<a id="Defuddle_DebugRemoval_Selector"></a>

### Selector


```csharp
public string? Selector { get; set; }
```


The selector that matched, if the element was removed by a selector.

**Value:** [string](https://learn.microsoft.com/dotnet/api/system.string)

[View source](https://github.com/hardkoded/defuddle-dotnet/blob/main/src/Defuddle/DefuddleResponse.cs#L22)

<a id="Defuddle_DebugRemoval_Step_"></a>
<a id="Defuddle_DebugRemoval_Step"></a>

### Step


```csharp
public string Step { get; set; }
```


The pipeline step that removed the element.

**Value:** [string](https://learn.microsoft.com/dotnet/api/system.string)

[View source](https://github.com/hardkoded/defuddle-dotnet/blob/main/src/Defuddle/DefuddleResponse.cs#L19)

<a id="Defuddle_DebugRemoval_Text_"></a>
<a id="Defuddle_DebugRemoval_Text"></a>

### Text


```csharp
public string Text { get; set; }
```


The start of the text of the element (at most 200 characters).

**Value:** [string](https://learn.microsoft.com/dotnet/api/system.string)

[View source](https://github.com/hardkoded/defuddle-dotnet/blob/main/src/Defuddle/DefuddleResponse.cs#L28)
