// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

using Defuddle;

var html = """
    <html lang="en">
    <head>
        <title>Reading tide pools</title>
        <meta name="author" content="Ada Example">
        <meta name="description" content="What to look for when the water goes out.">
    </head>
    <body>
        <nav><a href="/">Home</a> <a href="/about">About</a></nav>
        <article>
            <h1>Reading tide pools</h1>
            <p>A tide pool is a small stretch of sea that stays behind when the water goes out.</p>
            <p>Look at the shaded side first. <a href="/anemones">Anemones</a> close up in direct sun.</p>
        </article>
        <footer>Copyright Example</footer>
    </body>
    </html>
    """;

#region debug-mode
var result = DefuddleParser.ParseHtml(html, new DefuddleOptions { Debug = true });

if (result.Debug is { } debug)
{
    Console.WriteLine(debug.ContentSelector);
    foreach (var removal in debug.Removals)
    {
        Console.WriteLine($"{removal.Step}: {removal.Reason} {removal.Selector}");
    }
}
#endregion

#region pipeline-toggles
var unfiltered = DefuddleParser.ParseHtml(
    html,
    new DefuddleOptions
    {
        RemoveLowScoring = false, // keep blocks that scoring would remove
        RemoveHiddenElements = false, // keep hidden elements, such as CSS sidenotes
        RemoveSmallImages = false,
    }
);
#endregion

#region content-selector
var selected = DefuddleParser.ParseHtml(html, new DefuddleOptions { ContentSelector = "article" });
#endregion

Console.WriteLine(unfiltered.WordCount);
Console.WriteLine(selected.Content);
