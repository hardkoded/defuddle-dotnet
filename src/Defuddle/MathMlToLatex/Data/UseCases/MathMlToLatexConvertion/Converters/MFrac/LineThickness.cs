// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

using System.Globalization;
using System.Text.RegularExpressions;

namespace Defuddle.MathMlToLatex;

/// <summary>
/// Value object that interprets a MathML <c>&lt;mfrac&gt;</c> <c>linethickness</c> attribute and resolves it to a
/// LaTeX bar thickness usable in <c>\genfrac</c>.
/// </summary>
/// <remarks>
/// Mappings that LaTeX cannot reproduce exactly are approximated in points: unitless multipliers of the
/// (renderer-defined) default rule thickness, the <c>thin</c>/<c>thick</c> keywords, percentages and pixels.
/// <c>new LineThickness(null).ToLatex()</c> is <see langword="null"/> (default <c>\frac</c> bar), <c>"0"</c> gives
/// <c>0pt</c> (bar-less), <c>"2pt"</c> gives <c>2pt</c> (absolute, passed through) and <c>"2"</c> gives <c>0.8pt</c>
/// (2x the default thickness). Maps to <c>LineThickness</c> in <c>mfrac/line-thickness.ts</c>.
/// </remarks>
internal sealed class LineThickness
{
    /// <summary>Approximation of the default fraction rule thickness, which MathML leaves unspecified.</summary>
    private const double DefaultRuleThicknessPt = 0.4;

    /// <summary>Points per CSS pixel at 96dpi (1px = 1/96in, 1pt = 1/72in).</summary>
    private const double PtPerPx = 0.75;

    /// <summary>Length units LaTeX can consume directly inside a <c>\genfrac</c> thickness slot.</summary>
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

    private static readonly Regex s_amountAndUnit = new(
        @"^(-?[0-9]*\.?[0-9]+)\s*([a-z%]*)\z",
        RegexOptions.None,
        TimeSpan.FromSeconds(2)
    );

    private readonly string? _raw;

    /// <summary>Creates a thickness from the raw attribute value, if any.</summary>
    public LineThickness(string? raw = null) => _raw = raw;

    /// <summary>
    /// Returns the LaTeX dimension to use as the fraction bar thickness, or <see langword="null"/> to keep the
    /// default-thickness <c>\frac</c> bar.
    /// </summary>
    public string? ToLatex()
    {
        if (string.IsNullOrEmpty(_raw))
        {
            return null;
        }

        var value = _raw!.TrimJs().ToLowerInvariant();

        // Keywords. `medium` equals the default bar; `thin`/`thick` are renderer-defined.
        if (value == "medium")
        {
            return null;
        }

        if (value == "thin")
        {
            return FormatPoints(DefaultRuleThicknessPt * 0.5);
        }

        if (value == "thick")
        {
            return FormatPoints(DefaultRuleThicknessPt * 2);
        }

        var match = s_amountAndUnit.Match(value);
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

        // Unitless number: a multiplier of the (renderer-defined) default rule thickness.
        if (unit.Length == 0)
        {
            return amount == 1 ? null : FormatPoints(amount * DefaultRuleThicknessPt);
        }

        // Pixels: not a TeX unit, approximated with points (1px = 0.75pt at 96dpi).
        if (unit == "px")
        {
            return FormatPoints(amount * PtPerPx);
        }

        // Percentage: relative to the default rule thickness.
        if (unit == "%")
        {
            return FormatPoints(amount / 100 * DefaultRuleThicknessPt);
        }

        // Absolute lengths LaTeX understands: pass through unchanged.
        if (Array.IndexOf(s_texLengthUnits, unit) >= 0)
        {
            return amount.ToString("R", CultureInfo.InvariantCulture) + unit;
        }

        // Unknown unit: fall back to the default bar.
        return null;
    }

    /// <summary>Formats a point value, trimming floating-point noise (e.g. <c>0.8pt</c>).</summary>
    private static string FormatPoints(double valuePt) =>
        (Math.Floor((valuePt * 10000) + 0.5) / 10000).ToString("R", CultureInfo.InvariantCulture)
        + "pt";
}
