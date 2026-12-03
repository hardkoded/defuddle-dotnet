// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

namespace Defuddle;

/// <summary>URL resolution as <c>new URL(url, base).href</c> does it.</summary>
internal static class DefuddleUrl
{
    public static bool TryResolve(string url, string baseUrl, out string href)
    {
        href = string.Empty;
        var resolved = new AngleSharp.Dom.Url(new AngleSharp.Dom.Url(baseUrl), url);
        if (resolved.IsInvalid || resolved.IsRelative)
        {
            return false;
        }

        href = resolved.Href;
        return true;
    }
}
