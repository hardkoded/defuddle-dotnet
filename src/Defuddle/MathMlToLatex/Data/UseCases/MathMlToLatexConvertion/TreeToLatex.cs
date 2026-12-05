// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

namespace Defuddle.MathMlToLatex;

/// <summary>Maps to <c>tree-to-latex.ts</c>.</summary>
internal static class TreeToLatex
{
    /// <summary>
    /// Converts a MathML element tree to LaTeX iteratively, with an explicit stack instead of recursion, so deep nesting
    /// cannot overflow the call stack. Maps to <c>convertTreeToLatex</c>.
    /// </summary>
    public static string ConvertTreeToLatex(MathMlElement root)
    {
        foreach (var normalizer in MakeTreeNormalizers(root))
        {
            normalizer.Normalize();
        }

        var memo = new Dictionary<MathMlElement, string>();
        var stack = new Stack<(MathMlElement Node, bool Visited)>();
        stack.Push((root, false));
        var previousMemo = MathMlElementToLatexConverter.SetConversionMemo(memo);
        try
        {
            while (stack.Count > 0)
            {
                var (node, visited) = stack.Pop();
                if (!visited)
                {
                    stack.Push((node, true));
                    for (var i = node.Children.Count - 1; i >= 0; i--)
                    {
                        stack.Push((node.Children[i], false));
                    }

                    continue;
                }

                memo[node] = new MathMlElementToLatexConverterAdapter(node)
                    .ToLatexConverter()
                    .Convert();
            }
        }
        finally
        {
            MathMlElementToLatexConverter.SetConversionMemo(previousMemo);
        }

        return memo.TryGetValue(root, out var latex) ? latex : string.Empty;
    }

    private static ITreeNormalizer[] MakeTreeNormalizers(MathMlElement root) =>
        [new FenceNormalizer(root), new TableAnnotator(root)];
}
