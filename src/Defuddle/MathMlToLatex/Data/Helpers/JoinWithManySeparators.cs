// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

using System.Text;

namespace Defuddle.MathMlToLatex;

/// <summary>Joins strings with a list of separators. Maps to <c>JoinWithManySeparators</c>.</summary>
internal sealed class JoinWithManySeparators
{
    private readonly IReadOnlyList<string> _separators;

    private JoinWithManySeparators(IReadOnlyList<string> separators) => _separators = separators;

    /// <summary>Joins <paramref name="arr"/>; the last separator repeats once the list runs out.</summary>
    public static string Join(
        IReadOnlyList<string> arr,
        IReadOnlyList<string> separators,
        string defaultSeparator = ""
    ) =>
        new JoinWithManySeparators(separators.Count > 0 ? separators : [defaultSeparator]).Join(
            arr
        );

    private string Join(IReadOnlyList<string> arr)
    {
        var joined = new StringBuilder();
        for (var i = 0; i < arr.Count; i++)
        {
            joined.Append(arr[i]).Append(i == arr.Count - 1 ? string.Empty : Get(i));
        }

        return joined.ToString();
    }

    private string Get(int index) =>
        index >= _separators.Count || _separators[index].Length == 0
            ? _separators[_separators.Count - 1]
            : _separators[index];
}
