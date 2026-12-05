// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

namespace Defuddle.MathMlToLatex;

/// <summary>
/// Pre-pass that flags tables and rows for their converters, in a single iterative top-down walk (so it cannot overflow the
/// call stack). Maps to <c>TableAnnotator</c> of <c>table-annotator.ts</c>.
/// </summary>
/// <remarks>
/// <list type="bullet">
/// <item><description><c>innerTable</c>: every mtable nested inside another mtable;</description></item>
/// <item><description><c>bareTable</c>: every mtable that no other converter wraps in an environment (not inside an mfenced, not the table of a linear-system row);</description></item>
/// <item><description><c>bareRow</c>: every mtr with no mtable ancestor.</description></item>
/// </list>
/// The flagged converters then emit a valid environment themselves, keeping the invariant that <c>&amp;</c>/<c>\\</c>
/// alignment markers never appear outside one.
/// </remarks>
internal sealed class TableAnnotator : ITreeNormalizer
{
    private readonly MathMlElement _root;

    /// <summary>Creates an annotator for the tree under <paramref name="root"/>.</summary>
    public TableAnnotator(MathMlElement root) => _root = root;

    /// <summary>Walks the tree and stamps the wrapper flags in place.</summary>
    public void Normalize()
    {
        var stack = new Stack<Frame>();
        stack.Push(new Frame(_root, false, false));

        while (stack.Count > 0)
        {
            var frame = stack.Pop();
            Annotate(frame);
            PushChildren(frame, stack);
        }
    }

    private static void Annotate(Frame frame)
    {
        var (node, insideMtable, wrapped) = frame;
        if (node.Name == "mtable")
        {
            if (insideMtable)
            {
                node.Attributes["innerTable"] = "innerTable";
            }
            else if (!wrapped)
            {
                node.Attributes["bareTable"] = "bareTable";
            }
        }

        if (node.Name == "mtr" && !insideMtable)
        {
            node.Attributes["bareRow"] = "bareRow";
        }
    }

    private static void PushChildren(Frame frame, Stack<Frame> stack)
    {
        var (node, insideMtable, wrapped) = frame;
        var childInsideMtable = insideMtable || node.Name == "mtable";
        var childWrapped = wrapped || node.Name == "mfenced";
        var linearSystemTable = LinearSystemPattern.Matches(node) ? node.Children[1] : null;

        foreach (var child in node.Children)
        {
            stack.Push(
                new Frame(
                    child,
                    childInsideMtable,
                    childWrapped || ReferenceEquals(child, linearSystemTable)
                )
            );
        }
    }

    /// <summary>Traversal frame: the node plus the ancestry context that decides its flags. Maps to <c>Frame</c>.</summary>
    private sealed record Frame(MathMlElement Node, bool InsideMtable, bool Wrapped);
}
