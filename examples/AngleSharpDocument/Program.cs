// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

using AngleSharp;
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

#region parse-document
var context = BrowsingContext.New(Configuration.Default);
var document = await context.OpenAsync(request =>
    request.Content(html).Address("https://example.com/blog/tide-pools")
);

var parser = new DefuddleParser(
    document,
    new DefuddleOptions { Url = "https://example.com/blog/tide-pools" }
);
var result = parser.Parse();

Console.WriteLine(result.Title);
Console.WriteLine(result.Content);
#endregion
