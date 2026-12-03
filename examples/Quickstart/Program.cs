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

#region parse-html
var result = DefuddleParser.ParseHtml(
    html,
    new DefuddleOptions { Url = "https://example.com/blog/tide-pools" }
);

Console.WriteLine(result.Content);
#endregion

#region metadata
Console.WriteLine(result.Title);
Console.WriteLine(result.Author);
Console.WriteLine(result.Description);
Console.WriteLine(result.Domain);
Console.WriteLine(result.Language);
Console.WriteLine(result.WordCount);
#endregion
