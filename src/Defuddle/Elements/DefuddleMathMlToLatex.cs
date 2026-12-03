// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using AngleSharp.Dom;
using AngleSharp.Html.Parser;
using Tables = Defuddle.DefuddleMathMlToLatexTables;

namespace Defuddle;

/// <summary>
/// Converts MathML to LaTeX. Maps to <c>MathMLToLaTeX</c> of the <c>mathml-to-latex</c> package 1.8.0 (MIT, Copyright (c)
/// Alexandre Nunes), which upstream defuddle uses in its Node.js and full builds.
/// </summary>
/// <remarks>
/// The package parses its input as XML. The port reads it with the HTML parser, as the MathML it receives is serialized by
/// an HTML DOM.
/// </remarks>
internal static class DefuddleMathMlToLatex
{
    private static readonly TimeSpan s_timeout = TimeSpan.FromSeconds(2);

    private static readonly Regex s_lineBreak = new(@"\r\n|\n|\r", RegexOptions.None, s_timeout);
    private static readonly Regex s_whitespaceRun = new(@"\s+", RegexOptions.None, s_timeout);
    private static readonly Regex s_alphanumeric = new("[a-zA-Z0-9]", RegexOptions.None, s_timeout);
    private static readonly Regex s_lineThickness = new(
        @"^(-?[0-9]*\.?[0-9]+)\s*([a-z%]*)\z",
        RegexOptions.None,
        s_timeout
    );

    private static readonly string[] s_doubleBarFenceGlyphs = ["||", "‖", "∥"];
    private static readonly string[] s_latexAccents =
    [
        "\\hat",
        "\\bar",
        "\\underbrace",
        "\\overbrace",
    ];
    private static readonly string[] s_texLengthUnits =
    [
        "pt",
        "pc",
        "in",
        "cm",
        "mm",
        "em",
        "ex",
        "bp",
        "dd",
        "cc",
    ];

    private const double DefaultRuleThicknessPt = 0.4;
    private const double PtPerPx = 0.75;

    /// <summary>Converts the <c>math</c> elements of a MathML string. Maps to <c>MathMLToLaTeX.convert</c>.</summary>
    /// <exception cref="FormatException">An element does not have the number of children its tag requires.</exception>
    public static string Convert(string mathml)
    {
        mathml = s_lineBreak.Replace(mathml, string.Empty).Replace("mml:", string.Empty);
        var document = new HtmlParser().ParseDocument("<body>" + mathml + "</body>");
        var result = new StringBuilder();
        foreach (var element in document.QuerySelectorAll("*").Where(e => e.LocalName == "math"))
        {
            result.Append(ConvertTree(BuildTree(element)));
        }

        return result.ToString().TrimJs();
    }

    // Built with an explicit stack, so deeply nested markup cannot overflow the call stack.
    private static Node BuildTree(IElement root)
    {
        var tree = CreateNode(root);
        var stack = new Stack<(IElement Element, Node Node)>();
        stack.Push((root, tree));
        while (stack.Count > 0)
        {
            var (element, node) = stack.Pop();
            foreach (var child in element.Children)
            {
                var childNode = CreateNode(child);
                node.Children.Add(childNode);
                stack.Push((child, childNode));
            }
        }

        return tree;
    }

    private static Node CreateNode(IElement element)
    {
        var attributes = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var attribute in element.Attributes)
        {
            if (!attributes.ContainsKey(attribute.Name))
            {
                attributes[attribute.Name] =
                    attribute.Value == attribute.Name ? string.Empty : attribute.Value;
            }
        }

        // Any child that is not text (a comment too) leaves the element without a value.
        var hasElementChild = element.ChildNodes.Any(child => child.NodeType != NodeType.Text);
        return new Node(element.LocalName, hasElementChild ? string.Empty : element.TextContent)
        {
            Attributes = attributes,
        };
    }

    // Converts every child before its parent, so the conversion never recurses deeply.
    private static string ConvertTree(Node root)
    {
        NormalizeFences(root);
        AnnotateTables(root);

        var stack = new Stack<(Node Node, bool Visited)>();
        stack.Push((root, false));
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

            node.Latex = ConvertNode(node);
        }

        return root.Latex!;
    }

    private static string Latex(Node node) => node.Latex ?? ConvertNode(node);

    private static IEnumerable<string> LatexOfChildren(Node node) => node.Children.Select(Latex);

    private static string JoinChildren(Node node, string separator = " ") =>
        string.Join(separator, LatexOfChildren(node));

    private static string ConvertNode(Node node) =>
        node.Name switch
        {
            "math" => NormalizeWhiteSpaces(JoinChildren(node)),
            "mi" => ConvertIdentifier(node.Value, node.Attribute("mathvariant")),
            "mo" => ConvertOperator(NormalizeWhiteSpaces(node.Value).TrimJs()),
            "mn" => ConvertNumber(node),
            "msqrt" => "\\sqrt{" + JoinChildren(node) + "}",
            "mfenced" => ConvertFenced(node),
            "mfrac" => ConvertFraction(node),
            "mroot" => ConvertRoot(node),
            "maction" => ConvertAction(node),
            "menclose" => ConvertEnclose(node),
            "merror" => "\\color{red}{" + JoinChildren(node) + "}",
            "mphantom" or "void" => string.Empty,
            "msup" => ConvertScripts(node, "^"),
            "msub" => ConvertScripts(node, "_"),
            "msubsup" => ConvertScripts(node, "_", "^"),
            "mmultiscripts" => ConvertMultiscripts(node),
            "mtext" => ConvertText(node),
            "munderover" => ConvertUnderOver(node),
            "mtable" => ConvertTable(node),
            "mtr" => ConvertRow(node),
            "mover" or "munder" => ConvertAccent(node),
            "mrow" => ConvertGroup(node),
            "mspace" => node.Attribute("linebreak") == "newline" ? " \\\\ " : " ",
            _ => JoinChildren(node),
        };

    private static string NormalizeWhiteSpaces(string value) => s_whitespaceRun.Replace(value, " ");

    private static void RequireChildren(Node node, int count)
    {
        if (node.Children.Count != count)
        {
            throw new FormatException(
                node.Name
                    + " tag must have exactly "
                    + count.ToString(CultureInfo.InvariantCulture)
                    + " children. It's actually "
                    + node.Children.Count.ToString(CultureInfo.InvariantCulture)
            );
        }
    }

    private static string ConvertIdentifier(string value, string? mathVariant)
    {
        var normalized = NormalizeWhiteSpaces(value);
        if (normalized == " ")
        {
            return ConvertCharacter(normalized);
        }

        var converted = ConvertCharacter(normalized.TrimJs());
        var parsed = ConvertUtf8(converted);
        if (parsed != converted)
        {
            return parsed;
        }

        return mathVariant switch
        {
            "bold" => "\\mathbf{" + converted + "}",
            "italic" => "\\mathit{" + converted + "}",
            "bold-italic" => "\\mathbf{\\mathit{" + converted + "}}",
            "double-struck" => "\\mathbb{" + converted + "}",
            "bold-fraktur" => "\\mathbf{\\mathfrak{" + converted + "}}",
            "script" => "\\mathcal{" + converted + "}",
            "bold-script" => "\\mathbf{\\mathcal{" + converted + "}}",
            "fraktur" => "\\mathfrak{" + converted + "}",
            "sans-serif" => "\\mathsf{" + converted + "}",
            "bold-sans-serif" => "\\mathbf{\\mathsf{" + converted + "}}",
            "sans-serif-italic" => "\\mathsf{\\mathit{" + converted + "}}",
            "sans-serif-bold-italic" => "\\mathbf{\\mathsf{\\mathit{" + converted + "}}}",
            "monospace" => "\\mathtt{" + converted + "}",
            _ => converted,
        };
    }

    private static string ConvertCharacter(string value) =>
        Tables.SymbolsByChar.TryGetValue(value, out var byChar) ? byChar
        : Tables.SymbolsByGlyph.TryGetValue(value, out var byGlyph) ? byGlyph
        : Tables.NumbersByGlyph.TryGetValue(value, out var byNumber) ? byNumber
        : ConvertUtf8(value);

    private static string ConvertOperator(string value) =>
        Tables.OperatorsByChar.TryGetValue(value, out var byChar) ? byChar
        : Tables.OperatorsByGlyph.TryGetValue(value, out var byGlyph) ? byGlyph
        : Tables.NumbersByGlyph.TryGetValue(value, out var byNumber) ? byNumber
        : ConvertUtf8(value);

    // Maps to HashUTF8ToLtXConverter.
    private static string ConvertUtf8(string value)
    {
        if (s_alphanumeric.IsMatch(value))
        {
            return value;
        }

        if (Tables.VowelsWithAccents.TryGetValue(value, out var accented))
        {
            return Tables.AccentCommands.TryGetValue(accented.Accent, out var command)
                ? "\\" + command + "{" + accented.Letter + "}"
                : value;
        }

        return Tables.SpecialFontChars.TryGetValue(value, out var special)
            ? "\\" + special.FontCommand + "{" + special.Letter + "}"
            : value;
    }

    private static string ConvertNumber(Node node)
    {
        var normalized = NormalizeWhiteSpaces(node.Value).TrimJs();
        return Tables.NumbersByGlyph.TryGetValue(normalized, out var converted)
            ? converted
            : normalized;
    }

    private static string ConvertFenced(Node node)
    {
        var open = node.Attribute("open") ?? string.Empty;
        var close = node.Attribute("close") ?? string.Empty;
        var children = LatexOfChildren(node).ToList();
        if (ContainsTable(node))
        {
            return ConvertMatrix(open, close, children);
        }

        var separatorsAttribute = node.Attribute("separators");
        var separators = CodePoints(separatorsAttribute ?? string.Empty).ToList();
        if (separators.Count == 0)
        {
            // The comma is the default only without a separators attribute.
            separators.Add(separatorsAttribute == null ? "," : string.Empty);
        }

        var content = new StringBuilder();
        for (var i = 0; i < children.Count; i++)
        {
            content.Append(children[i]);
            if (i < children.Count - 1)
            {
                content.Append(separators[Math.Min(i, separators.Count - 1)]);
            }
        }

        return Fence(
            open.Length > 0 ? open : "(",
            close.Length > 0 ? close : ")",
            content.ToString()
        );
    }

    private static bool ContainsTable(Node node)
    {
        var stack = new Stack<Node>(node.Children);
        while (stack.Count > 0)
        {
            var current = stack.Pop();
            if (current.Name == "mtable")
            {
                return true;
            }

            foreach (var child in current.Children)
            {
                stack.Push(child);
            }
        }

        return false;
    }

    // Maps to GenericWrapper.
    private static string Fence(string open, string close, string content) =>
        "\\left" + Delimiter(open) + content + "\\right" + Delimiter(close);

    private static string Delimiter(string delimiter) =>
        delimiter switch
        {
            "{" => "\\{",
            "}" => "\\}",
            _ => IsDoubleBar(delimiter) ? "\\|" : delimiter,
        };

    private static bool IsDoubleBar(string value) =>
        Array.IndexOf(s_doubleBarFenceGlyphs, value) >= 0;

    private static string ConvertMatrix(string open, string close, List<string> contents)
    {
        var command =
            open == "(" && close == ")" ? "pmatrix"
            : open == "[" && close == "]" ? "bmatrix"
            : open == "{" && close == "}" ? "Bmatrix"
            : open == "|" && close == "|" ? "vmatrix"
            : open == close && IsDoubleBar(open) ? "Vmatrix"
            : open != close ? "matrix"
            : "bmatrix";
        var matrix =
            "\\begin{" + command + "}\n" + string.Concat(contents) + "\n\\end{" + command + "}";
        return command == "matrix" ? Fence(open, close, matrix) : matrix;
    }

    private static string ConvertFraction(Node node)
    {
        RequireChildren(node, 2);
        var numerator = Latex(node.Children[0]);
        var denominator = Latex(node.Children[1]);
        if (!string.IsNullOrEmpty(node.Attribute("bevelled")))
        {
            return WrapIfMoreThanOneChar(numerator) + "/" + WrapIfMoreThanOneChar(denominator);
        }

        var thickness = LineThickness(node.Attribute("linethickness"));
        return thickness != null
            ? "\\genfrac{}{}{" + thickness + "}{}{" + numerator + "}{" + denominator + "}"
            : "\\frac{" + numerator + "}{" + denominator + "}";
    }

    private static string WrapIfMoreThanOneChar(string value) =>
        value.Length <= 1 ? value : "\\left(" + value + "\\right)";

    private static string? LineThickness(string? raw)
    {
        if (string.IsNullOrEmpty(raw))
        {
            return null;
        }

        var value = raw!.TrimJs().ToLowerInvariant();
        switch (value)
        {
            case "medium":
                return null;
            case "thin":
                return FormatPoints(DefaultRuleThicknessPt * 0.5);
            case "thick":
                return FormatPoints(DefaultRuleThicknessPt * 2);
        }

        var match = s_lineThickness.Match(value);
        if (!match.Success)
        {
            return null;
        }

        var amount = double.Parse(match.Groups[1].Value, CultureInfo.InvariantCulture);
        var unit = match.Groups[2].Value;
        if (amount == 0)
        {
            return "0pt";
        }

        return unit switch
        {
            // A unitless number multiplies the default rule thickness.
            "" => amount == 1 ? null : FormatPoints(amount * DefaultRuleThicknessPt),
            "px" => FormatPoints(amount * PtPerPx),
            "%" => FormatPoints(amount / 100 * DefaultRuleThicknessPt),
            _ => Array.IndexOf(s_texLengthUnits, unit) >= 0
                ? amount.ToString(CultureInfo.InvariantCulture) + unit
                : null,
        };
    }

    private static string FormatPoints(double points) =>
        (Math.Floor((points * 10000) + 0.5) / 10000).ToString(CultureInfo.InvariantCulture) + "pt";

    private static string ConvertRoot(Node node)
    {
        RequireChildren(node, 2);
        return "\\sqrt[" + Latex(node.Children[1]) + "]{" + Latex(node.Children[0]) + "}";
    }

    private static string ConvertAction(Node node)
    {
        var actionType = node.Attribute("actiontype");
        if (actionType == "toggle" || string.IsNullOrEmpty(actionType))
        {
            return JoinChildren(node, " \\Longrightarrow ");
        }

        return node.Children.Count > 0 ? Latex(node.Children[0]) : string.Empty;
    }

    private static string ConvertEnclose(Node node)
    {
        var content = JoinChildren(node);
        var notation = node.Attribute("notation");
        return (string.IsNullOrEmpty(notation) ? "longdiv" : notation) switch
        {
            "actuarial" => "\\overline{\\left." + content + "\\right|}",
            "radical" => "\\sqrt{" + content + "}",
            "box" or "roundedbox" or "circle" => "\\boxed{" + content + "}",
            "left" => "\\left|" + content,
            "right" => content + "\\right|",
            "top" => "\\overline{" + content + "}",
            "bottom" => "\\underline{" + content + "}",
            "updiagonalstrike" => "\\cancel{" + content + "}",
            "downdiagonalstrike" => "\\bcancel{" + content + "}",
            "updiagonalarrow" => "\\cancelto{}{" + content + "}",
            "verticalstrike" or "horizontalstrike" => "\\hcancel{" + content + "}",
            "madruwb" => "\\underline{" + content + "\\right|}",
            "phasorangle" => "{\\angle \\underline{" + content + "}}",
            _ => "\\overline{\\left.\\right)" + content + "}",
        };
    }

    // msup, msub and msubsup: the base followed by one braced argument per operator.
    private static string ConvertScripts(Node node, params string[] operators)
    {
        RequireChildren(node, operators.Length + 1);
        var baseNode = node.Children[0];
        var latex = Latex(baseNode);
        if (baseNode.Children.Count > 1)
        {
            latex = WrapIfMoreThanOneChar(latex);
        }

        for (var i = 0; i < operators.Length; i++)
        {
            latex += operators[i] + "{" + Latex(node.Children[i + 1]) + "}";
        }

        return latex;
    }

    private static string ConvertMultiscripts(Node node)
    {
        if (node.Children.Count == 0)
        {
            throw new FormatException(
                node.Name + " tag must have at least 1 children. It's actually 0"
            );
        }

        var baseLatex = Latex(node.Children[0]);
        if (baseLatex.Length != 1)
        {
            baseLatex = "{" + baseLatex + "}";
        }

        var scripts = node.Children.Skip(1).ToList();
        var marker = scripts.FindIndex(child => child.Name == "mprescripts");
        var postscripts = marker < 0 ? scripts : scripts.GetRange(0, marker);
        var prescripts = marker < 0 ? [] : scripts.GetRange(marker + 1, scripts.Count - marker - 1);
        return ScriptPairs(prescripts, true) + baseLatex + ScriptPairs(postscripts, false);
    }

    private static string ScriptPairs(List<Node> scripts, bool isPrescript)
    {
        var latex = string.Empty;
        var attachesToBase = !isPrescript;
        for (var i = 0; i < scripts.Count; i += 2)
        {
            var sub = Script(scripts[i]);
            var sup = i + 1 < scripts.Count ? Script(scripts[i + 1]) : string.Empty;
            var pair =
                (sub.Length > 0 ? "_{" + sub + "}" : string.Empty)
                + (sup.Length > 0 ? "^{" + sup + "}" : string.Empty);
            if (pair.Length == 0)
            {
                continue;
            }

            latex += (attachesToBase ? string.Empty : "{}") + pair;
            attachesToBase = false;
        }

        return latex;

        static string Script(Node node) => node.Name == "none" ? string.Empty : Latex(node);
    }

    private static string ConvertText(Node node)
    {
        var latex = new StringBuilder();
        var run = new StringBuilder();

        // Consecutive letters, digits and spaces share one text command; every other character converts as an identifier.
        void Flush()
        {
            if (run.Length == 0)
            {
                return;
            }

            latex.Append(ApplyTextCommand(node.Attribute("mathvariant"), run.ToString()));
            run.Clear();
        }

        foreach (var character in CodePoints(node.Value))
        {
            if (character == " " || s_alphanumeric.IsMatch(character))
            {
                run.Append(character);
            }
            else
            {
                Flush();
                latex.Append(ConvertIdentifier(character, null));
            }
        }

        Flush();
        return latex.ToString();
    }

    private static string ApplyTextCommand(string? mathVariant, string value) =>
        mathVariant switch
        {
            "bold" => "\\textbf{" + value + "}",
            "italic" => "\\textit{" + value + "}",
            "bold-italic" => "\\textbf{\\textit{" + value + "}}",
            "double-struck" => "\\mathbb{" + value + "}",
            "monospace" => "\\mathtt{" + value + "}",
            "bold-fraktur" or "fraktur" => "\\mathfrak{" + value + "}",
            _ => "\\text{" + value + "}",
        };

    private static IEnumerable<string> CodePoints(string value)
    {
        for (var i = 0; i < value.Length; i++)
        {
            var length = char.IsSurrogatePair(value, i) ? 2 : 1;
            yield return value.Substring(i, length);
            i += length - 1;
        }
    }

    private static string ConvertUnderOver(Node node)
    {
        RequireChildren(node, 3);
        return Latex(node.Children[0])
            + "_{"
            + Latex(node.Children[1])
            + "}^{"
            + Latex(node.Children[2])
            + "}";
    }

    private static string ConvertTable(Node node)
    {
        var content = JoinChildren(node, " \\\\\n");

        // Both flags are set by AnnotateTables.
        if (node.InnerTable)
        {
            return "\\begin{matrix}" + content + "\\end{matrix}";
        }

        if (node.BareTable)
        {
            var environment = IsEquationAlignment(node) ? "aligned" : "matrix";
            return "\\begin{" + environment + "}" + content + "\\end{" + environment + "}";
        }

        return content;
    }

    private static bool IsEquationAlignment(Node table)
    {
        var rows = table.Children.Where(child => child.Name == "mtr").ToList();
        var cells = rows.SelectMany(row => row.Children.Where(child => child.Name == "mtd"));
        var tokens = new HashSet<string>(StringComparer.Ordinal);
        foreach (var element in new[] { table }.Concat(rows).Concat(cells))
        {
            if (element.Attribute("columnalign") is { Length: > 0 } alignment)
            {
                tokens.UnionWith(s_whitespaceRun.Split(alignment.TrimJs()));
            }
        }

        return tokens.Contains("right") && tokens.Contains("left");
    }

    private static string ConvertRow(Node node)
    {
        var row = JoinChildren(node, " & ");
        return node.BareRow ? "\\begin{matrix}" + row + "\\end{matrix}" : row;
    }

    private static string ConvertAccent(Node node)
    {
        RequireChildren(node, 2);
        var content = Latex(node.Children[0]);
        var accent = Latex(node.Children[1]);
        if (Array.IndexOf(s_latexAccents, accent) >= 0)
        {
            return accent + "{" + content + "}";
        }

        var command = node.Name == "munder" ? "\\underset" : "\\overset";
        return command + "{" + accent + "}{" + content + "}";
    }

    private static string ConvertGroup(Node node) =>
        IsLinearSystem(node)
            ? "\\begin{cases} " + JoinChildren(node.Children[1], " \\\\ ") + " \\end{cases}"
            : JoinChildren(node);

    // A { followed by a table, optionally closed by an empty operator.
    private static bool IsLinearSystem(Node node) =>
        node.Name == "mrow"
        && node.Children.Count is 2 or 3
        && IsOperator(node.Children[0], "{")
        && node.Children[1].Name == "mtable"
        && (node.Children.Count == 2 || IsOperator(node.Children[2], string.Empty));

    private static bool IsOperator(Node node, string value) =>
        node.Name == "mo" && node.Value.TrimJs() == value;

    // Maps to FenceNormalizer.
    private static void NormalizeFences(Node root)
    {
        var stack = new Stack<Node>();
        stack.Push(root);
        while (stack.Count > 0)
        {
            var node = stack.Pop();
            if (node.Children.Count == 0)
            {
                continue;
            }

            var paired = PairFences(node.Children);
            if (paired != null)
            {
                node.Children.Clear();
                node.Children.AddRange(paired);
            }

            foreach (var child in node.Children)
            {
                stack.Push(child);
            }
        }
    }

    // Maps to FencePairing. Returns null when nothing was paired.
    private static List<Node>? PairFences(List<Node> children)
    {
        var root = new List<Node>();
        var openFrames = new List<(Node Opener, List<Node> Content)>();
        var current = root;
        var paired = false;

        (Node Opener, List<Node> Content) CloseFrame()
        {
            var frame = openFrames[openFrames.Count - 1];
            openFrames.RemoveAt(openFrames.Count - 1);
            current = openFrames.Count > 0 ? openFrames[openFrames.Count - 1].Content : root;
            paired = true;
            return frame;
        }

        foreach (var child in children)
        {
            var top = openFrames.Count > 0 ? openFrames[openFrames.Count - 1].Opener : null;
            if (IsOpener(child) || (IsBar(child) && !ClosesBar(child, top)))
            {
                var content = new List<Node>();
                openFrames.Add((child, content));
                current = content;
                continue;
            }

            if (top != null && ((IsCloser(child) && IsOpener(top)) || ClosesBar(child, top)))
            {
                var frame = CloseFrame();
                current.Add(MakeFence(frame.Opener, child, frame.Content));
                continue;
            }

            if (ScriptBaseCloser(child, top) is { } scriptCloser)
            {
                var frame = CloseFrame();
                var fence = MakeFence(frame.Opener, scriptCloser, frame.Content);
                var script = new Node(child.Name, child.Value) { Attributes = child.Attributes };
                script.Children.Add(fence);
                script.Children.AddRange(child.Children.Skip(1));
                current.Add(script);
                continue;
            }

            current.Add(child);
        }

        if (!paired)
        {
            return null;
        }

        foreach (var (opener, content) in openFrames)
        {
            root.Add(opener);
            root.AddRange(content);
        }

        return root;
    }

    private static Node MakeFence(Node opener, Node closer, List<Node> content)
    {
        var child = content.Count == 1 ? content[0] : new Node("mrow", string.Empty);
        if (content.Count != 1)
        {
            child.Children.AddRange(content);
        }

        var fence = new Node("mfenced", string.Empty);
        fence.Attributes["open"] = opener.Value.TrimJs();
        fence.Attributes["close"] = closer.Value.TrimJs();
        fence.Children.Add(child);
        return fence;
    }

    // A closing bar that carries a script, as in |x|^2, is the base of that script.
    private static Node? ScriptBaseCloser(Node child, Node? top)
    {
        if (
            top == null
            || !IsBar(top)
            || child.Name is not ("msub" or "msup" or "msubsup")
            || child.Children.Count == 0
        )
        {
            return null;
        }

        var baseNode = child.Children[0];
        var bar =
            baseNode.Name == "mrow" && baseNode.Children.Count == 1
                ? baseNode.Children[0]
                : baseNode;
        return IsOperator(bar, top.Value.TrimJs()) ? bar : null;
    }

    private static bool ClosesBar(Node child, Node? top) =>
        top != null && IsBar(child) && IsBar(top) && top.Value.TrimJs() == child.Value.TrimJs();

    private static bool IsOpener(Node node) =>
        node.Name == "mo" && node.Value.TrimJs() is "(" or "[" or "{";

    private static bool IsCloser(Node node) =>
        node.Name == "mo" && node.Value.TrimJs() is ")" or "]" or "}";

    private static bool IsBar(Node node) =>
        node.Name == "mo" && (node.Value.TrimJs() == "|" || IsDoubleBar(node.Value.TrimJs()));

    // Maps to TableAnnotator.
    private static void AnnotateTables(Node root)
    {
        var stack = new Stack<(Node Node, bool InsideTable, bool Wrapped)>();
        stack.Push((root, false, false));
        while (stack.Count > 0)
        {
            var (node, insideTable, wrapped) = stack.Pop();
            if (node.Name == "mtable")
            {
                if (insideTable)
                {
                    node.InnerTable = true;
                }
                else if (!wrapped)
                {
                    node.BareTable = true;
                }
            }

            if (node.Name == "mtr" && !insideTable)
            {
                node.BareRow = true;
            }

            var linearSystemTable = IsLinearSystem(node) ? node.Children[1] : null;
            foreach (var child in node.Children)
            {
                stack.Push(
                    (
                        child,
                        insideTable || node.Name == "mtable",
                        wrapped || node.Name == "mfenced" || child == linearSystemTable
                    )
                );
            }
        }
    }

    private sealed class Node(string name, string value)
    {
        public string Name { get; } = name;

        public string Value { get; } = value;

        public Dictionary<string, string> Attributes { get; set; } = new(StringComparer.Ordinal);

        public List<Node> Children { get; } = [];

        public bool InnerTable { get; set; }

        public bool BareTable { get; set; }

        public bool BareRow { get; set; }

        public string? Latex { get; set; }

        public string? Attribute(string key) =>
            Attributes.TryGetValue(key, out var result) ? result : null;
    }
}
