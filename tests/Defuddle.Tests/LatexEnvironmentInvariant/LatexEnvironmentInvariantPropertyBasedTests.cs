// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

using System.Text;
using System.Text.RegularExpressions;
using Defuddle.MathMlToLatex;

namespace Defuddle.Tests.LatexEnvironmentInvariant;

/// <summary>
/// Maps to <c>latex-environment-invariant.test.ts</c>, <c>describe('LaTeX environment invariant (property-based)')</c> in <c>mathml-to-latex@1.8.0</c>.
/// </summary>
/// <remarks>
/// Whatever the input tree looks like, the converted LaTeX must never carry the alignment markers <c>&amp;</c> or <c>\</c>
/// outside a <c>\begin{...}...\end{...}</c> environment, since those do not compile. Trees come from a seeded generator, so
/// every run exercises the same cases and a failure reproduces by its seed. <c>&lt;mspace linebreak="newline"&gt;</c> is the
/// one deliberate exception and is not in the vocabulary.
/// </remarks>
public sealed class LatexEnvironmentInvariantPropertyBasedTests
{
    private const int TreeCount = 500;

    private static readonly string[] s_miValues = ["x", "y", "sin", "α"];
    private static readonly string[] s_mnValues = ["1", "42", "3.14"];
    private static readonly string[] s_moValues =
    [
        "+",
        "=",
        "−",
        "(",
        ")",
        "[",
        "]",
        "{",
        "}",
        "|",
        "∥",
        "‖",
        "≤",
        "→",
        "∑",
        "",
    ];
    private static readonly string[] s_mtextValues = ["if", "caf", "a b"];
    private static readonly (string Open, string Close)[] s_fencePairs =
    [
        ("(", ")"),
        ("[", "]"),
        ("{", "}"),
        ("|", "|"),
        ("", ""),
    ];

    private static readonly Regex s_innermostEnvironment = new(
        @"\\begin\{[a-zA-Z*]+\}(?:(?!\\begin\{|\\end\{)[\s\S])*\\end\{[a-zA-Z*]+\}",
        RegexOptions.None,
        TimeSpan.FromSeconds(5)
    );

    [Fact]
    public void NeverEmitsAmpersandOrDoubleBackslashOutsideAnEnvironmentForAnyGeneratedTree()
    {
        var failures = new List<(int Seed, string Mathml, string Latex)>();

        for (var seed = 1; seed <= TreeCount; seed++)
        {
            var random = Lcg(seed);
            var mathml = "<math>" + GenerateChildren(random, 4, 3) + "</math>";

            string latex;
            try
            {
                latex = DefuddleMathMlToLatex.Convert(mathml);
            }
            catch (InvalidNumberOfChildrenException)
            {
                continue; // converter arity errors are a separate, asserted behavior
            }

            if (ViolatesInvariant(latex))
            {
                failures.Add((seed, mathml, latex));
            }
        }

        var report = string.Join(
            "\n",
            failures
                .Take(3)
                .Select(failure =>
                    "seed "
                    + failure.Seed
                    + "\n  in : "
                    + failure.Mathml
                    + "\n  out: "
                    + failure.Latex
                )
        );
        Assert.Equal(
            string.Empty,
            failures.Count == 0 ? string.Empty : failures.Count + " violations\n" + report
        );
    }

    // Deterministic linear congruential generator, so failures reproduce by seed.
    private static Func<double> Lcg(int seed)
    {
        var state = (uint)seed;
        return () =>
        {
            state = unchecked((state * 1664525) + 1013904223);
            return state / 4294967296.0;
        };
    }

    private static string Pick(Func<double> random, string[] options) =>
        options[(int)Math.Floor(random() * options.Length)];

    private static string GenerateToken(Func<double> random)
    {
        var kind = random();
        if (kind < 0.3)
        {
            return "<mi>" + Pick(random, s_miValues) + "</mi>";
        }

        if (kind < 0.6)
        {
            return "<mn>" + Pick(random, s_mnValues) + "</mn>";
        }

        if (kind < 0.9)
        {
            return "<mo>" + Pick(random, s_moValues) + "</mo>";
        }

        if (kind < 0.95)
        {
            return "<mtext>" + Pick(random, s_mtextValues) + "</mtext>";
        }

        return "<mspace width=\"1em\"/>";
    }

    private static string GenerateChildren(Func<double> random, int depth, int maxBreadth)
    {
        var count = 1 + (int)Math.Floor(random() * maxBreadth);
        var output = new StringBuilder();
        for (var i = 0; i < count; i++)
        {
            output.Append(GenerateNode(random, depth));
        }

        return output.ToString();
    }

    private static string GenerateNode(Func<double> random, int depth)
    {
        if (depth <= 0)
        {
            return GenerateToken(random);
        }

        var kind = random();
        var next = depth - 1;

        if (kind < 0.3)
        {
            return GenerateToken(random);
        }

        if (kind < 0.42)
        {
            return "<mrow>" + GenerateChildren(random, next, 3) + "</mrow>";
        }

        if (kind < 0.5)
        {
            return GenerateTable(random, next);
        }

        if (kind < 0.54)
        {
            return "<mtr>" + GenerateCells(random, next) + "</mtr>"; // orphan row on purpose
        }

        if (kind < 0.58)
        {
            return "<mtd>" + GenerateChildren(random, next, 2) + "</mtd>"; // orphan cell on purpose
        }

        if (kind < 0.64)
        {
            return "<mfrac>" + GenerateNode(random, next) + GenerateNode(random, next) + "</mfrac>";
        }

        if (kind < 0.68)
        {
            return "<msqrt>" + GenerateChildren(random, next, 2) + "</msqrt>";
        }

        if (kind < 0.72)
        {
            return "<msup>" + GenerateNode(random, next) + GenerateNode(random, next) + "</msup>";
        }

        if (kind < 0.76)
        {
            return "<msub>" + GenerateNode(random, next) + GenerateNode(random, next) + "</msub>";
        }

        if (kind < 0.79)
        {
            return "<munder>"
                + GenerateNode(random, next)
                + GenerateNode(random, next)
                + "</munder>";
        }

        if (kind < 0.82)
        {
            var (open, close) = s_fencePairs[(int)Math.Floor(random() * s_fencePairs.Length)];
            return "<mfenced open=\""
                + open
                + "\" close=\""
                + close
                + "\">"
                + GenerateChildren(random, next, 2)
                + "</mfenced>";
        }

        if (kind < 0.85)
        {
            return "<mstyle>" + GenerateChildren(random, next, 2) + "</mstyle>";
        }

        if (kind < 0.88)
        {
            return "<mpadded>" + GenerateChildren(random, next, 2) + "</mpadded>";
        }

        if (kind < 0.91)
        {
            return "<menclose notation=\"box\">"
                + GenerateChildren(random, next, 2)
                + "</menclose>";
        }

        if (kind < 0.94)
        {
            return "<mphantom>" + GenerateChildren(random, next, 2) + "</mphantom>";
        }

        if (kind < 0.97)
        {
            return "<semantics>" + GenerateChildren(random, next, 2) + "</semantics>";
        }

        return "<unknowntag>" + GenerateChildren(random, next, 2) + "</unknowntag>";
    }

    private static string GenerateCells(Func<double> random, int depth)
    {
        var count = 1 + (int)Math.Floor(random() * 3);
        var output = new StringBuilder();
        for (var i = 0; i < count; i++)
        {
            output.Append("<mtd>").Append(GenerateChildren(random, depth, 2)).Append("</mtd>");
        }

        return output.ToString();
    }

    private static string GenerateTable(Func<double> random, int depth)
    {
        var attributes = random() < 0.3 ? " columnalign=\"right left\"" : string.Empty;
        var rowCount = 1 + (int)Math.Floor(random() * 3);

        var output = new StringBuilder("<mtable" + attributes + ">");
        for (var i = 0; i < rowCount; i++)
        {
            var kind = random();
            if (kind < 0.7)
            {
                output.Append("<mtr>").Append(GenerateCells(random, depth)).Append("</mtr>");
            }
            else if (kind < 0.85)
            {
                output
                    .Append("<mlabeledtr>")
                    .Append(GenerateCells(random, depth))
                    .Append("</mlabeledtr>");
            }
            else
            {
                output.Append(GenerateNode(random, depth)); // non-row child on purpose
            }
        }

        return output.Append("</mtable>").ToString();
    }

    // Strips every environment block (innermost first) and every escaped \&, then reports whether any raw & or \ survives.
    private static bool ViolatesInvariant(string latex)
    {
        var stripped = latex;
        while (s_innermostEnvironment.IsMatch(stripped))
        {
            stripped = s_innermostEnvironment.Replace(stripped, string.Empty, 1);
        }

        stripped = stripped.Replace("\\&", string.Empty);
        return stripped.Contains('&') || stripped.Contains("\\\\");
    }
}
