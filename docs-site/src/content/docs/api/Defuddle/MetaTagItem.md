---
title: "MetaTagItem"
description: "A meta tag of the page. Maps to MetaTagItem."
editUrl: false
prev: false
next: false
sidebar:
  label: "MetaTagItem"
  hidden: true
---

<a id="Defuddle_MetaTagItem"></a>

Namespace: [Defuddle](/api/Defuddle/)


```csharp
public sealed record MetaTagItem : IEquatable<MetaTagItem>
```


A `meta` tag of the page. Maps to `MetaTagItem`.

**Inheritance:** [object](https://learn.microsoft.com/dotnet/api/system.object)

**Implements:** [IEquatable&lt;MetaTagItem&gt;](https://learn.microsoft.com/dotnet/api/system.iequatable-1)

[View source](https://github.com/hardkoded/defuddle-dotnet/blob/main/src/Defuddle/DefuddleResponse.cs#L13)

## Constructors

<a id="Defuddle_MetaTagItem__ctor_"></a>
<a id="Defuddle_MetaTagItem__ctor_System_String_System_String_System_String_"></a>

### MetaTagItem(string?, string?, string?)


```csharp
public MetaTagItem(string? Name, string? Property, string? Content)
```


A `meta` tag of the page. Maps to `MetaTagItem`.

**Parameters**

| Name | Type | Description |
| --- | --- | --- |
| `Name` | [string](https://learn.microsoft.com/dotnet/api/system.string) | The `name` attribute. |
| `Property` | [string](https://learn.microsoft.com/dotnet/api/system.string) | The `property` attribute. |
| `Content` | [string](https://learn.microsoft.com/dotnet/api/system.string) | The `content` attribute. |

[View source](https://github.com/hardkoded/defuddle-dotnet/blob/main/src/Defuddle/DefuddleResponse.cs#L13)

## Properties

<a id="Defuddle_MetaTagItem_Content_"></a>
<a id="Defuddle_MetaTagItem_Content"></a>

### Content


```csharp
public string? Content { get; init; }
```


The `content` attribute.

**Value:** [string](https://learn.microsoft.com/dotnet/api/system.string)

[View source](https://github.com/hardkoded/defuddle-dotnet/blob/main/src/Defuddle/DefuddleResponse.cs#L13)

<a id="Defuddle_MetaTagItem_Name_"></a>
<a id="Defuddle_MetaTagItem_Name"></a>

### Name


```csharp
public string? Name { get; init; }
```


The `name` attribute.

**Value:** [string](https://learn.microsoft.com/dotnet/api/system.string)

[View source](https://github.com/hardkoded/defuddle-dotnet/blob/main/src/Defuddle/DefuddleResponse.cs#L13)

<a id="Defuddle_MetaTagItem_Property_"></a>
<a id="Defuddle_MetaTagItem_Property"></a>

### Property


```csharp
public string? Property { get; init; }
```


The `property` attribute.

**Value:** [string](https://learn.microsoft.com/dotnet/api/system.string)

[View source](https://github.com/hardkoded/defuddle-dotnet/blob/main/src/Defuddle/DefuddleResponse.cs#L13)
