// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

using System.Text.RegularExpressions;

namespace Defuddle;

/// <summary>URL resolution as <c>new URL(url, base).href</c> does it.</summary>
internal static class DefuddleUrl
{
    private static readonly Regex s_scheme = new(
        @"^[\x00-\x20]*([a-zA-Z][a-zA-Z0-9+.\-]*):",
        RegexOptions.None,
        TimeSpan.FromSeconds(2)
    );

    public static bool TryResolve(string url, string baseUrl, out string href)
    {
        href = string.Empty;
        var parsedBase = new AngleSharp.Dom.Url(baseUrl);
        if (parsedBase.IsInvalid || parsedBase.IsRelative)
        {
            return false;
        }

        // AngleSharp resolves "/page" against "about:blank" to "about:///page". Such a base takes only a fragment.
        if (
            IsOpaque(baseUrl)
            && !s_scheme.IsMatch(url)
            && !url.StartsWith("#", StringComparison.Ordinal)
        )
        {
            return false;
        }

        var resolved = new AngleSharp.Dom.Url(parsedBase, url);
        if (resolved.IsInvalid || resolved.IsRelative)
        {
            return false;
        }

        href = resolved.Href;
        return true;
    }

    // A URL such as "about:blank", "data:..." or "mailto:..." has no path to resolve against.
    private static bool IsOpaque(string url)
    {
        var scheme = s_scheme.Match(url);
        if (!scheme.Success || (scheme.Length < url.Length && url[scheme.Length] == '/'))
        {
            return false;
        }

        return scheme.Groups[1].Value.ToLowerInvariant()
            is not ("http" or "https" or "ftp" or "ws" or "wss" or "file");
    }
}
