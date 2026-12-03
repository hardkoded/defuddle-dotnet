// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

using Defuddle;

var url = args.Length > 0 ? args[0] : "https://stephango.com/saw";

#region fetch-url
using var http = new HttpClient();
var html = await http.GetStringAsync(url);

var result = await DefuddleParser.ParseHtmlAsync(
    html,
    new DefuddleOptions
    {
        Url = url,
        Markdown = true,
        HttpClient = http,
    }
);

Console.WriteLine(result.Title);
Console.WriteLine(result.Content);
#endregion
