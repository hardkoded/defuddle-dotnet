// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

using System.Text.RegularExpressions;

namespace Defuddle.Tests.PartialSelectorsRegex;

/// <summary>
/// Maps to <c>describe('Partial selector regexes')</c> in <c>tests/partial-selectors-regex.test.ts</c>. The testers of the
/// port must match exactly what the single combined alternation matches.
/// </summary>
public sealed class PartialSelectorRegexesTests
{
    private static readonly Regex s_combined = new(
        string.Join("|", DefuddleConstants.PartialSelectors),
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant,
        TimeSpan.FromSeconds(10)
    );

    private static readonly Regex s_anchored = new(
        "^(?:" + string.Join("|", DefuddleConstants.PartialSelectors) + @")\z",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant,
        TimeSpan.FromSeconds(10)
    );

    private static IEnumerable<string> Tokens() =>
        DefuddleConstants.PartialSelectors.Where(p =>
            Regex.IsMatch(p, @"^[A-Za-z0-9_-]+\z", RegexOptions.None, TimeSpan.FromSeconds(10))
        );

    public static TheoryData<string> Samples() =>
        [
            .. new[]
            {
                "",
                "article-body",
                "main-access-wall",
                "paywall access-wall",
                "site-logo",
                "logo",
                "logos-list",
                "h2-related",
                "related-posts",
                "Related",
                "hero_image",
                "theroleofthings",
                "comments-section",
                "cookie-law-banner",
                "nocontent",
                "prose lg:prose-xl",
            },
            .. Tokens().Select(p => $"x {p.ToUpperInvariant()} y").Distinct(),
        ];

    [Theory]
    [MemberData(nameof(Samples))]
    public void SubstringMatchAgreesFor(string value) =>
        Assert.Equal(
            s_combined.IsMatch(value),
            DefuddleConstants.PartialSelectorsRegex.IsMatch(value)
        );

    [Theory]
    [MemberData(nameof(Samples))]
    public void AnchoredMatchAgreesFor(string value) =>
        Assert.Equal(
            s_anchored.IsMatch(value),
            DefuddleConstants.PartialSelectorsAnchoredRegex.IsMatch(value)
        );

    [Fact]
    public void EverySelectorTokenMatchesItselfWhenAnchored()
    {
        foreach (var token in Tokens())
        {
            Assert.Matches(
                DefuddleConstants.PartialSelectorsAnchoredRegex,
                token.ToLowerInvariant()
            );
        }
    }
}
