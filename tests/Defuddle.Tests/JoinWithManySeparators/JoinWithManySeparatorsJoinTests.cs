// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

using Sut = Defuddle.MathMlToLatex.JoinWithManySeparators;

namespace Defuddle.Tests.JoinWithManySeparators;

/// <summary>
/// Maps to <c>data/helpers/join-with-many-separators.test.ts</c>, <c>describe('JoinWithManySeparators.join')</c> in <c>mathml-to-latex@1.8.0</c>.
/// </summary>
public sealed class JoinWithManySeparatorsJoinTests
{
    [Fact]
    public void UsesOneSeparatorPerGapInOrder()
    {
        Assert.Equal("3;2.1.7", Sut.Join(["3", "2", "1", "7"], [";", "."], ""));
    }

    [Fact]
    public void ReusesTheLastSeparatorOnceTheyRunOut()
    {
        Assert.Equal("a;b;c", Sut.Join(["a", "b", "c"], [";"], ""));
    }

    [Fact]
    public void FallsBackToTheDefaultSeparatorWhenNoneAreGiven()
    {
        Assert.Equal("a,b,c", Sut.Join(["a", "b", "c"], [], ","));
    }

    [Fact]
    public void AddsNoTrailingSeparator()
    {
        Assert.Equal("a", Sut.Join(["a"], [";"], ","));
    }
}
