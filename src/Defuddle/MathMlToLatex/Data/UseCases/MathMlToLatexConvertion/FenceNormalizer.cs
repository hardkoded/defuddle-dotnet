// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

namespace Defuddle.MathMlToLatex;

/// <summary>
/// Normalizes bare fence operators into <c>&lt;mfenced&gt;</c> elements, in place. Maps to <c>FenceNormalizer</c> of
/// <c>fence-normalizer.ts</c>.
/// </summary>
/// <remarks>
/// <para>
/// MathML often delimits content with standalone <c>&lt;mo&gt;</c> operators (<c>&lt;mo&gt;(&lt;/mo&gt; ...
/// &lt;mo&gt;)&lt;/mo&gt;</c>). Converted in isolation, each becomes a self-balanced <c>\left(\right.</c> /
/// <c>\left.\right)</c> (a lone <c>\left(</c> is invalid LaTeX), which leaves dangling <c>\right.</c>/<c>\left.</c>
/// fillers in the output. This pass pairs the fence operators that are real siblings and rewrites each pair into an
/// <c>&lt;mfenced&gt;</c>, so the existing converter produces a single stretchy <c>\left( ... \right)</c> pair, and a
/// parenthesized <c>&lt;mtable&gt;</c> naturally becomes a <c>pmatrix</c>.
/// </para>
/// <para>
/// Pairing is positional (a closer matches the nearest open fence) and may mix types (<c>(</c> with <c>]</c>), which
/// <c>&lt;mfenced&gt;</c> renders as valid asymmetric delimiters. Parentheses, square brackets and braces are directional.
/// Vertical bars (<c>|</c>) and double bars (<c>||</c>) share one glyph for both sides, so they toggle: a bar opens a pair
/// unless a same-glyph bar is already open at the current level, in which case it closes it (so <c>|x|</c> becomes
/// <c>\left|x\right|</c> and <c>||x||</c> becomes the norm <c>\left\|x\right\|</c>). Any fence that does not find a match
/// is left untouched as a valid self-balanced delimiter.
/// </para>
/// </remarks>
internal sealed class FenceNormalizer : ITreeNormalizer
{
    private readonly MathMlElement _root;

    /// <summary>Creates a normalizer for the tree under <paramref name="root"/>.</summary>
    public FenceNormalizer(MathMlElement root) => _root = root;

    /// <summary>Rewrites the subtree in place, pairing sibling fence operators into <c>&lt;mfenced&gt;</c>.</summary>
    public void Normalize()
    {
        var stack = new Stack<MathMlElement>();
        stack.Push(_root);

        while (stack.Count > 0)
        {
            var node = stack.Pop();
            var children = node.Children;
            if (children.Count == 0)
            {
                continue;
            }

            var paired = new FencePairing(children).Pair();
            if (!ReferenceEquals(paired, children))
            {
                children.Clear();
                children.AddRange(paired);
            }

            foreach (var child in children)
            {
                stack.Push(child);
            }
        }
    }
}

/// <summary>Pairs the fence operators within a single list of sibling nodes. Maps to <c>FencePairing</c>.</summary>
internal sealed class FencePairing
{
    private static readonly HashSet<string> s_openers = new(
        ["(", "[", "{"],
        StringComparer.Ordinal
    );

    private static readonly HashSet<string> s_closers = new(
        [")", "]", "}"],
        StringComparer.Ordinal
    );

    // Single bar plus the double-bar family: bars toggle, so a sibling pair is read as an absolute value or norm
    // (issue #43), while an odd leftover spills back and keeps its standalone meaning (`\mid`, `\parallel`).
    private static readonly HashSet<string> s_bars = new(
        ["|", .. FenceGlyphs.DoubleBarFenceGlyphs],
        StringComparer.Ordinal
    );

    // Script elements whose base can hide the closing bar of a norm.
    private static readonly HashSet<string> s_scriptElements = new(
        ["msub", "msup", "msubsup"],
        StringComparer.Ordinal
    );

    private readonly List<MathMlElement> _children;

    /// <summary>Creates a pairing over the given sibling list.</summary>
    public FencePairing(List<MathMlElement> children) => _children = children;

    /// <summary>
    /// Returns a rewritten list with each matched pair nested into an <c>&lt;mfenced&gt;</c>, or the original list (same
    /// reference) when nothing pairs.
    /// </summary>
    /// <remarks>
    /// Single left-to-right pass: an opener starts a frame that collects its content, a closer turns the innermost open
    /// frame into an <c>&lt;mfenced&gt;</c>, and any frame still open at the end (an unmatched opener) is spilled back so it
    /// stays a plain self-balanced delimiter. No recursion and no per-pop copying, so it stays <c>O(n)</c> even for deeply
    /// nested or unbalanced input.
    /// </remarks>
    public List<MathMlElement> Pair()
    {
        var root = new List<MathMlElement>();
        var openFrames = new List<Frame>();
        var current = root;
        var paired = false;

        foreach (var child in _children)
        {
            var top = openFrames.Count > 0 ? openFrames[openFrames.Count - 1] : null;

            if (OpensFrame(child, top))
            {
                var frame = new Frame(child, []);
                openFrames.Add(frame);
                current = frame.Content;
                continue;
            }

            if (ClosesFrame(child, top))
            {
                var frame = Pop(openFrames);
                current = openFrames.Count > 0 ? openFrames[openFrames.Count - 1].Content : root;
                current.Add(MakeFence(frame.Opener, child, frame.Content));
                paired = true;
                continue;
            }

            var scriptCloser = ScriptBaseCloser(child, top);
            if (scriptCloser is not null)
            {
                var frame = Pop(openFrames);
                current = openFrames.Count > 0 ? openFrames[openFrames.Count - 1].Content : root;
                var fence = MakeFence(frame.Opener, scriptCloser, frame.Content);
                current.Add(
                    new MathMlElement(
                        child.Name,
                        child.Value,
                        [fence, .. child.Children.Skip(1)],
                        child.Attributes
                    )
                );
                paired = true;
                continue;
            }

            current.Add(child);
        }

        if (!paired)
        {
            return _children;
        }

        foreach (var frame in openFrames)
        {
            Spill(frame, root);
        }

        return root;
    }

    private static Frame Pop(List<Frame> openFrames)
    {
        var frame = openFrames[openFrames.Count - 1];
        openFrames.RemoveAt(openFrames.Count - 1);
        return frame;
    }

    /// <summary>Spills an unmatched opener and its collected content back into the result, keeping source order.</summary>
    private static void Spill(Frame frame, List<MathMlElement> target)
    {
        target.Add(frame.Opener);
        foreach (var node in frame.Content)
        {
            target.Add(node);
        }
    }

    /// <summary>
    /// Builds an <c>&lt;mfenced&gt;</c> around the paired content, passing a lone child directly to preserve matrix mode.
    /// </summary>
    private static MathMlElement MakeFence(
        MathMlElement opener,
        MathMlElement closer,
        List<MathMlElement> content
    ) =>
        new(
            "mfenced",
            string.Empty,
            [content.Count == 1 ? content[0] : WrapInRow(content)],
            new Dictionary<string, string>(StringComparer.Ordinal)
            {
                ["open"] = opener.Value.TrimJs(),
                ["close"] = closer.Value.TrimJs(),
            }
        );

    /// <summary>
    /// Wraps several nodes in a single <c>&lt;mrow&gt;</c> so <c>&lt;mfenced&gt;</c> does not insert separators between
    /// them.
    /// </summary>
    private static MathMlElement WrapInRow(List<MathMlElement> children) =>
        new("mrow", string.Empty, children);

    /// <summary>
    /// Detects the closing bar of a scripted norm, the shape editors emit for <c>‖P‖_F^2</c>: a script element whose base
    /// holds only the bar that matches the open bar frame (<c>&lt;mo&gt;∥&lt;/mo&gt;&lt;mi&gt;P&lt;/mi&gt;&lt;msubsup&gt;
    /// &lt;mrow&gt;&lt;mo&gt;∥&lt;/mo&gt;&lt;/mrow&gt;F 2</c>, issue #43). Without this, the nested closer is invisible to
    /// the sibling pass and the opener would pair with the <em>next</em> norm's opener, fencing the wrong span. The frame
    /// content becomes the fence and the script attaches to it: <c>msubsup(mfenced(P), F, 2)</c>. Returns the matching bar,
    /// or <see langword="null"/> when the child is not this shape.
    /// </summary>
    private static MathMlElement? ScriptBaseCloser(MathMlElement child, Frame? top)
    {
        if (top is null || !IsBar(top.Opener))
        {
            return null;
        }

        if (!s_scriptElements.Contains(child.Name) || child.Children.Count == 0)
        {
            return null;
        }

        var baseElement = child.Children[0];
        var bar =
            baseElement.Name == "mrow" && baseElement.Children.Count == 1
                ? baseElement.Children[0]
                : baseElement;
        if (bar.Name != "mo" || bar.Value.TrimJs() != top.Opener.Value.TrimJs())
        {
            return null;
        }

        return bar;
    }

    /// <summary>A directional opener, or a vertical bar that does not close the current frame.</summary>
    private static bool OpensFrame(MathMlElement child, Frame? top)
    {
        if (IsOpener(child))
        {
            return true;
        }

        return IsBar(child) && !ClosesBar(child, top);
    }

    /// <summary>A directional closer matching a directional frame, or a bar closing a same-glyph bar frame.</summary>
    private static bool ClosesFrame(MathMlElement child, Frame? top)
    {
        if (top is null)
        {
            return false;
        }

        if (IsCloser(child) && IsOpener(top.Opener))
        {
            return true;
        }

        return ClosesBar(child, top);
    }

    /// <summary>
    /// Whether <paramref name="child"/> is a bar that closes <paramref name="top"/>, i.e. a bar frame opened by the same
    /// glyph.
    /// </summary>
    private static bool ClosesBar(MathMlElement child, Frame? top)
    {
        if (top is null || !IsBar(child) || !IsBar(top.Opener))
        {
            return false;
        }

        return top.Opener.Value.TrimJs() == child.Value.TrimJs();
    }

    private static bool IsOpener(MathMlElement element) =>
        element.Name == "mo" && s_openers.Contains(element.Value.TrimJs());

    private static bool IsCloser(MathMlElement element) =>
        element.Name == "mo" && s_closers.Contains(element.Value.TrimJs());

    private static bool IsBar(MathMlElement element) =>
        element.Name == "mo" && s_bars.Contains(element.Value.TrimJs());

    /// <summary>An open fence and the sibling content collected since, awaiting a closer. Maps to <c>Frame</c>.</summary>
    private sealed record Frame(MathMlElement Opener, List<MathMlElement> Content);
}
