---
title: "Defuddle"
description: "Parser, options, response, and Markdown conversion."
editUrl: false
sidebar:
  label: "Defuddle"
---

[API reference](/api/)

Parser, options, response, and Markdown conversion.

## Classes

| Type | Summary |
| --- | --- |
| [DebugInfo](/api/Defuddle/DebugInfo/) | Debug information of a parse. Maps to DebugInfo. |
| [DebugRemoval](/api/Defuddle/DebugRemoval/) | One element the pipeline removed. Maps to DebugRemoval. |
| [DefuddleOptions](/api/Defuddle/DefuddleOptions/) | Options of DefuddleParser. Maps to DefuddleOptions. |
| [DefuddleParser](/api/Defuddle/DefuddleParser/) | Extracts the main content and the metadata of a page. Maps to the Defuddle class of defuddle.ts. |
| [DefuddleResponse](/api/Defuddle/DefuddleResponse/) | The result of a parse. Maps to DefuddleResponse. |
| [MarkdownConverter](/api/Defuddle/MarkdownConverter/) | Converts HTML to Markdown. Maps to createMarkdownContent in markdown.ts. |
| [MetaTagItem](/api/Defuddle/MetaTagItem/) | A meta tag of the page. Maps to MetaTagItem. |

## Enums

| Type | Summary |
| --- | --- |
| [IncludeReplies](/api/Defuddle/IncludeReplies/) | Which replies the extractor includes. Maps to the includeReplies option of defuddle (boolean \| 'extractors'). |
